using System.Collections.Generic;
using UnityEngine;

namespace LenteraDirah.Analytics
{
    /// <summary>
    /// Overlay bukti tracking: menampilkan status UGS dan event terakhir secara langsung.
    /// Toggle dengan F9. Disertakan di setiap build agar demo bisa direkam dari hasil build.
    /// </summary>
    public sealed class AnalyticsOverlay : MonoBehaviour
    {
        private const float LineHeight = 16f;
        private const float PanelWidth = 560f;
        private const float Margin = 10f;

        private readonly List<string> lines = new List<string>(16);
        private GUIStyle style;
        private Texture2D background;
        private bool visible;

        private void Awake()
        {
            background = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            background.SetPixel(0, 0, new Color(0.02f, 0.03f, 0.07f, 0.88f));
            background.Apply();
        }

        private void OnDestroy()
        {
            if (background != null)
            {
                Destroy(background);
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9))
            {
                visible = !visible;
            }
        }

        private void OnGUI()
        {
            if (!visible)
            {
                return;
            }

            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label)
                {
                    richText = true,
                    fontSize = 12,
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = false
                };
                style.normal.textColor = Color.white;
            }

            lines.Clear();
            lines.Add($"<b>ANALYTICS</b>  {AnalyticsTracker.StatusLine}  " +
                      $"events={AnalyticsTracker.RecordedCount}  queue={AnalyticsTracker.PendingCount}  (F9)");

            IReadOnlyList<AnalyticsTracker.Entry> recent = AnalyticsTracker.Recent;

            for (int i = recent.Count - 1; i >= 0; i--)
            {
                AnalyticsTracker.Entry entry = recent[i];
                string mark = entry.Synced ? "<color=#7CFC9B>OK</color>" : "<color=#FFB84D>--</color>";
                lines.Add($"{mark} {entry.Seconds,6:0.0}s  {entry.Summary}");
            }

            Rect box = new Rect(Margin, Margin, PanelWidth, lines.Count * LineHeight + 20f);
            GUI.DrawTexture(box, background);
            GUI.Label(new Rect(box.x + 10f, box.y + 8f, box.width - 20f, box.height - 12f),
                string.Join("\n", lines), style);
        }
    }
}
