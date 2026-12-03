using System;
using System.Collections.Generic;
using LenteraDirah.Economy;
using Unity.Services.Analytics;
using Unity.Services.Core;
using AnalyticsEvent = Unity.Services.Analytics.Event;
using UnityEngine;
#if ENABLE_UNITY_CONSENT
using UnityEngine.UnityConsent;
#endif

namespace LenteraDirah.Analytics
{
    /// <summary>
    /// Menyalurkan event ke Unity Analytics (UGS) dan menyimpan salinan lokal untuk overlay F9
    /// serta untuk pengujian otomatis. Tracker membuat dirinya sendiri lewat
    /// <see cref="RuntimeInitializeOnLoadMethodAttribute"/>, jadi tidak ada objek scene yang perlu dirakit.
    /// </summary>
    public sealed class AnalyticsTracker : MonoBehaviour
    {
        public readonly struct Entry
        {
            public Entry(string name, string summary, float seconds, bool synced)
            {
                Name = name;
                Summary = summary;
                Seconds = seconds;
                Synced = synced;
            }

            public string Name { get; }
            public string Summary { get; }
            public float Seconds { get; }
            public bool Synced { get; }
        }

        private const int RecentLimit = 12;
        private const int PendingLimit = 256;
        private const float FlushCooldownSeconds = 5f;

        private static readonly HashSet<string> FlushOnRecordNames = new HashSet<string>
        {
            "level_completed",
            "level_failed",
            "run_completed",
            "session_end"
        };

        private readonly List<Entry> recent = new List<Entry>(RecentLimit);
        private readonly List<AnalyticsEvent> pending = new List<AnalyticsEvent>();
        private readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        private bool synced;
        private bool initFailed;
        private bool sessionEnded;
        private int recordedCount;
        private float sessionStartedAt;
        private float lastFlushAt;
        private string sessionId = string.Empty;

        public static AnalyticsTracker Instance { get; private set; }

        public string SessionId => sessionId;
        public static int RecordedCount => Instance != null ? Instance.recordedCount : 0;
        public static int PendingCount => Instance != null ? Instance.pending.Count : 0;
        public static IReadOnlyList<Entry> Recent =>
            Instance != null ? (IReadOnlyList<Entry>)Instance.recent : Array.Empty<Entry>();

        public static string StatusLine
        {
            get
            {
                if (Instance == null)
                {
                    return "TRACKER OFF";
                }

                if (Instance.synced)
                {
                    return "UGS READY";
                }

                return Instance.initFailed ? "UGS OFFLINE (lokal saja)" : "UGS MENGHUBUNGKAN...";
            }
        }

        public static bool HasRecorded(string eventName)
        {
            return Instance != null && Instance.counts.ContainsKey(eventName);
        }

        public static int CountRecorded(string eventName)
        {
            return Instance != null && Instance.counts.TryGetValue(eventName, out int value) ? value : 0;
        }

        public static void EndSession()
        {
            Instance?.EndSessionInternal();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (Instance != null)
            {
                return;
            }

            GameObject host = new GameObject("[Analytics]");
            DontDestroyOnLoad(host);
            host.AddComponent<AnalyticsTracker>();

            host.AddComponent<AnalyticsOverlay>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            sessionStartedAt = Time.realtimeSinceStartup;
            sessionId = Guid.NewGuid().ToString("N");
            Application.quitting += EndSession;
        }

        private async void Start()
        {
            GameEvents.GameLaunch();

            if (DailyRewardService.TryGetPending(out _, out int streak, out int daysSinceLast, out bool isFirstEver))
            {
                GameEvents.DailyLogin(streak, daysSinceLast, isFirstEver);
            }

            try
            {
                await UnityServices.InitializeAsync();

#if ENABLE_UNITY_CONSENT
                EndUserConsent.SetConsentState(new ConsentState
                {
                    AnalyticsIntent = ConsentStatus.Granted,
                    AdsIntent = ConsentStatus.Denied
                });
#else
                AnalyticsService.Instance.StartDataCollection();
#endif
                synced = true;
                ReplayPending();
                Debug.Log($"[Analytics] UGS aktif. Sesi {sessionId.Substring(0, 8)}, {recordedCount} event tercatat.");
            }
            catch (Exception exception)
            {
                initFailed = true;
                Debug.LogWarning(
                    $"[Analytics] UGS tidak aktif ({exception.GetType().Name}: {exception.Message}). " +
                    "Event tetap dicatat lokal dan tampil di overlay F9; tautkan project ke Unity Cloud untuk mengirim ke dashboard.");
            }
        }

        private void OnDestroy()
        {
            Application.quitting -= EndSession;

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Record(string eventName, AnalyticsEvent payload, string summary)
        {
            recordedCount++;
            counts.TryGetValue(eventName, out int previous);
            counts[eventName] = previous + 1;

            if (recent.Count >= RecentLimit)
            {
                recent.RemoveAt(0);
            }

            recent.Add(new Entry(eventName, summary, Time.realtimeSinceStartup - sessionStartedAt, synced));

            if (synced)
            {
                SendToSdk(payload);
            }
            else
            {
                if (pending.Count >= PendingLimit)
                {
                    pending.RemoveAt(0);
                }

                pending.Add(payload);
            }

            if (FlushOnRecordNames.Contains(eventName))
            {
                Flush();
            }
        }

        public void Flush()
        {
            if (!synced || Time.realtimeSinceStartup - lastFlushAt < FlushCooldownSeconds)
            {
                return;
            }

            lastFlushAt = Time.realtimeSinceStartup;

            try
            {
                AnalyticsService.Instance.Flush();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Analytics] Flush gagal: {exception.GetType().Name}: {exception.Message}");
            }
        }

        private void SendToSdk(AnalyticsEvent payload)
        {
            try
            {
                AnalyticsService.Instance.RecordEvent(payload);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Analytics] RecordEvent gagal: {exception.GetType().Name}: {exception.Message}");
            }
        }

        private void ReplayPending()
        {
            for (int i = 0; i < pending.Count; i++)
            {
                SendToSdk(pending[i]);
            }

            pending.Clear();

            for (int i = 0; i < recent.Count; i++)
            {
                if (!recent[i].Synced)
                {
                    recent[i] = new Entry(recent[i].Name, recent[i].Summary, recent[i].Seconds, true);
                }
            }
        }

        private void EndSessionInternal()
        {
            if (sessionEnded)
            {
                return;
            }

            sessionEnded = true;
            GameEvents.SessionEnd(Time.realtimeSinceStartup - sessionStartedAt, recordedCount);
            lastFlushAt = 0f;
            Flush();
        }
    }
}
