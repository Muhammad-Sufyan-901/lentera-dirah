using System;
using System.Collections.Generic;
using LenteraDirah.Economy;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace LenteraDirah.Editor
{
    public static class LenteraDirahSceneBuilder
    {
        private const int MapWidth = 44;
        private const int MapHeight = 32;

        private const int FloorColumn = 11;
        private const int FloorRow = 6;
        private const int WallColumn = 1;
        private const int WallRow = 3;
        private const int AltarColumn = 7;
        private const int AltarRow = 2;

        private static readonly Color Midnight = new Color32(0x12, 0x13, 0x24, 0xFF);
        private static readonly Color Gold = new Color32(0xFF, 0xB8, 0x4D, 0xFF);
        private static readonly Color Violet = new Color32(0x6B, 0x2D, 0x5C, 0xFF);
        private static readonly Color Cyan = new Color32(0x64, 0xC8, 0xFF, 0xFF);
        private static readonly Color NightBackground = new Color32(0x06, 0x07, 0x0F, 0xFF);

        private static Font uiFont;
        private static readonly HashSet<string> savedPrefabs = new HashSet<string>();

        private sealed class EnemySpec
        {
            public string Name;
            public Vector3 Spawn;
            public Vector3[] Waypoints;
        }

        private sealed class LevelSpec
        {
            public int Number;
            public string Name;
            public string Objective;
            public bool[,] Layout;
            public Color GroundTint;
            public int Theme;
            public Vector3 Spawn;
            public Vector3 Altar;
            public Vector3[] LontarPositions;
            public string[] LontarNames;
            public string[] LontarQuotes;
            public Vector3[] OilPositions;
            public EnemySpec[] Enemies;
        }

        private sealed class HudRefs
        {
            public GameObject Panel;
            public Image EnergyFill;
            public Text EnergyText;
            public Text LontarText;
            public Text HintText;
            public Text TimerText;
            public Text LightStatusText;
            public Text LevelText;
            public Text ScoreText;
            public Image[] Hearts;
        }

        private sealed class UiRefs
        {
            public GameObject MainMenu;
            public GameObject DifficultySelect;
            public GameObject HowToPlay;
            public GameObject Dialog;
            public GameObject Hud;
            public GameObject Pause;
            public GameObject Victory;
            public GameObject GameOver;
            public GameObject Settings;
            public GameObject Credits;
            public GameObject Shop;
            public GameObject Daily;
            public Text DialogText;
            public Text VictoryHeading;
            public Text VictoryText;
            public Text VictoryRankText;
            public Text VictoryLevelScoreText;
            public Text VictoryTotalText;
            public Text VictoryBestText;
            public Text GameOverText;
            public Text GameOverScoreText;
            public Text TimerText;
            public Text LightStatusText;
            public Text LevelText;
            public Text ScoreText;
            public Button StartButton;
            public Button HowToPlayButton;
            public Button HowToPlayCloseButton;
            public Button QuitButton;
            public Button DialogButton;
            public Button VictoryButton;
            public Button VictoryMenuButton;
            public Button GameOverButton;
            public Button GameOverMenuButton;
            public Button SettingsButton;
            public Button SettingsCloseButton;
            public Button CreditsButton;
            public Button CreditsCloseButton;
            public Button ResumeButton;
            public Button PauseSettingsButton;
            public Button PauseMenuButton;
            public Button DifficultyBackButton;
            public Button[] DifficultyStartButtons;
            public Slider BgmSlider;
            public Slider SfxSlider;
            public Text BgmValueText;
            public Text SfxValueText;
            public Button FullscreenButton;
            public Text FullscreenLabel;
            public Image EnergyFill;
            public Text EnergyText;
            public Text LontarText;
            public Text HintText;
            public Image[] Hearts;
            public Text WalletText;
            public Text ShopBalanceText;
            public Text ShopNoteText;
            public Button ShopOpenButton;
            public Button VictoryShopButton;
            public Button ShopCloseButton;
            public Button[] ShopBuyButtons;
            public Text[] ShopOwnedTexts;
            public Text DailyHeadingText;
            public Text DailyRewardText;
            public Text DailyStreakText;
            public Text DailyMessageText;
            public Button DailyClaimButton;
            public Button DailyCloseButton;
            public Button GameOverTirtaButton;
        }

        [MenuItem("Tools/Lentera Dirah/1. Configure Pixel Art Assets & Tags", priority = 1)]
        public static void ConfigureAssetsMenu()
        {
            ProjectConfigurator.ConfigureAll();
        }

        [MenuItem("Tools/Lentera Dirah/2. Build Complete Prototype Scene", priority = 2)]
        public static void BuildSceneMenu()
        {
            BuildPrototypeScene();
        }

        [MenuItem("Tools/Lentera Dirah/3. Build macOS App", priority = 3)]
        public static void BuildMacMenu()
        {
            BuildMacApp();
        }

        [MenuItem("Tools/Lentera Dirah/3. Build Windows EXE", priority = 3)]
        public static void BuildWindowsMenu()
        {
            BuildWindowsApp();
        }

        [MenuItem("Tools/Lentera Dirah/Run Full Setup (1 then 2)", priority = 4)]
        public static void RunFullSetup()
        {
            ProjectConfigurator.ConfigureAll();
            BuildPrototypeScene();
        }

        public static void BuildPrototypeScene()
        {
            if (!ProjectConfigurator.IsConfigured)
            {
                Debug.Log("[LenteraDirah] Aset belum dikonfigurasi. Menjalankan konfigurasi otomatis...");
                ProjectConfigurator.ConfigureAll();
            }

            ProjectConfigurator.EnsureFolders();
            ProjectConfigurator.EnsureTagsAndLayers();
            ProjectConfigurator.EnsureUrpPipeline();

            Material litMaterial = ProjectConfigurator.EnsureLitMaterial();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject root = new GameObject("_LenteraDirah");

            CreateGlobalLight(root.transform);
            GameObject player = CreatePlayer(root.transform, litMaterial);
            CameraFollow2D cameraFollow = CreateCamera(player.transform);

            Transform levelsRoot = new GameObject("Levels").transform;
            levelsRoot.SetParent(root.transform, false);

            LevelController[] levels =
            {
                CreateLevel(levelsRoot, BuildLevelSpec(1), litMaterial, player),
                CreateLevel(levelsRoot, BuildLevelSpec(2), litMaterial, player),
                CreateLevel(levelsRoot, BuildLevelSpec(3), litMaterial, player)
            };

            CreateManagers(out GameManager gameManager, out AudioManager audioManager, out UIManager uiManager);
            LevelManager levelManager = CreateLevelManager(root.transform, player.GetComponent<PlayerController>(), cameraFollow, levels);
            UiRefs uiRefs = CreateUserInterface();

            PlayerController playerController = player.GetComponent<PlayerController>();

            Bind(gameManager, "player", playerController);
            Bind(gameManager, "uiManager", uiManager);
            Bind(gameManager, "audioManager", audioManager);
            Bind(gameManager, "levelManager", levelManager);

            BindAudio(audioManager);

            Bind(uiManager, "mainMenuPanel", uiRefs.MainMenu);
            Bind(uiManager, "difficultySelectPanel", uiRefs.DifficultySelect);
            Bind(uiManager, "howToPlayPanel", uiRefs.HowToPlay);
            Bind(uiManager, "dialogPanel", uiRefs.Dialog);
            Bind(uiManager, "hudPanel", uiRefs.Hud);
            Bind(uiManager, "pausePanel", uiRefs.Pause);
            Bind(uiManager, "victoryPanel", uiRefs.Victory);
            Bind(uiManager, "gameOverPanel", uiRefs.GameOver);
            Bind(uiManager, "settingsPanel", uiRefs.Settings);
            Bind(uiManager, "creditsPanel", uiRefs.Credits);

            Bind(uiManager, "energyFill", uiRefs.EnergyFill);
            Bind(uiManager, "energyText", uiRefs.EnergyText);
            Bind(uiManager, "lontarText", uiRefs.LontarText);
            Bind(uiManager, "hintText", uiRefs.HintText);
            Bind(uiManager, "timerText", uiRefs.TimerText);
            Bind(uiManager, "lightStatusText", uiRefs.LightStatusText);
            Bind(uiManager, "levelText", uiRefs.LevelText);
            Bind(uiManager, "scoreText", uiRefs.ScoreText);
            BindArray(uiManager, "hearts", uiRefs.Hearts);
            Bind(uiManager, "dialogText", uiRefs.DialogText);
            Bind(uiManager, "victoryHeading", uiRefs.VictoryHeading);
            Bind(uiManager, "victoryText", uiRefs.VictoryText);
            Bind(uiManager, "victoryRankText", uiRefs.VictoryRankText);
            Bind(uiManager, "victoryLevelScoreText", uiRefs.VictoryLevelScoreText);
            Bind(uiManager, "victoryTotalText", uiRefs.VictoryTotalText);
            Bind(uiManager, "victoryBestText", uiRefs.VictoryBestText);
            Bind(uiManager, "gameOverText", uiRefs.GameOverText);
            Bind(uiManager, "gameOverScoreText", uiRefs.GameOverScoreText);
            Bind(uiManager, "startButton", uiRefs.StartButton);
            Bind(uiManager, "howToPlayButton", uiRefs.HowToPlayButton);
            Bind(uiManager, "howToPlayCloseButton", uiRefs.HowToPlayCloseButton);
            Bind(uiManager, "quitButton", uiRefs.QuitButton);
            Bind(uiManager, "dialogButton", uiRefs.DialogButton);
            Bind(uiManager, "victoryButton", uiRefs.VictoryButton);
            Bind(uiManager, "victoryMenuButton", uiRefs.VictoryMenuButton);
            Bind(uiManager, "gameOverButton", uiRefs.GameOverButton);
            Bind(uiManager, "gameOverMenuButton", uiRefs.GameOverMenuButton);
            Bind(uiManager, "settingsButton", uiRefs.SettingsButton);
            Bind(uiManager, "settingsCloseButton", uiRefs.SettingsCloseButton);
            Bind(uiManager, "creditsButton", uiRefs.CreditsButton);
            Bind(uiManager, "creditsCloseButton", uiRefs.CreditsCloseButton);
            Bind(uiManager, "resumeButton", uiRefs.ResumeButton);
            Bind(uiManager, "pauseSettingsButton", uiRefs.PauseSettingsButton);
            Bind(uiManager, "pauseMenuButton", uiRefs.PauseMenuButton);
            Bind(uiManager, "difficultyBackButton", uiRefs.DifficultyBackButton);
            BindArray(uiManager, "difficultyButtons", uiRefs.DifficultyStartButtons);
            Bind(uiManager, "bgmSlider", uiRefs.BgmSlider);
            Bind(uiManager, "sfxSlider", uiRefs.SfxSlider);
            Bind(uiManager, "bgmValueText", uiRefs.BgmValueText);
            Bind(uiManager, "sfxValueText", uiRefs.SfxValueText);
            Bind(uiManager, "fullscreenButton", uiRefs.FullscreenButton);
            Bind(uiManager, "fullscreenLabel", uiRefs.FullscreenLabel);

            Bind(uiManager, "shopPanel", uiRefs.Shop);
            Bind(uiManager, "walletText", uiRefs.WalletText);
            Bind(uiManager, "shopBalanceText", uiRefs.ShopBalanceText);
            Bind(uiManager, "shopNoteText", uiRefs.ShopNoteText);
            Bind(uiManager, "shopOpenButton", uiRefs.ShopOpenButton);
            Bind(uiManager, "victoryShopButton", uiRefs.VictoryShopButton);
            Bind(uiManager, "shopCloseButton", uiRefs.ShopCloseButton);
            BindArray(uiManager, "shopBuyButtons", uiRefs.ShopBuyButtons);
            BindArray(uiManager, "shopOwnedTexts", uiRefs.ShopOwnedTexts);
            Bind(uiManager, "dailyPanel", uiRefs.Daily);
            Bind(uiManager, "dailyHeadingText", uiRefs.DailyHeadingText);
            Bind(uiManager, "dailyRewardText", uiRefs.DailyRewardText);
            Bind(uiManager, "dailyStreakText", uiRefs.DailyStreakText);
            Bind(uiManager, "dailyMessageText", uiRefs.DailyMessageText);
            Bind(uiManager, "dailyClaimButton", uiRefs.DailyClaimButton);
            Bind(uiManager, "dailyCloseButton", uiRefs.DailyCloseButton);
            Bind(uiManager, "gameOverTirtaButton", uiRefs.GameOverTirtaButton);

            ProjectConfigurator.EnsureFolder(ProjectConfigurator.ProjectRoot + "/Scenes");

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ProjectConfigurator.ScenePath);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ProjectConfigurator.ScenePath, true) };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            SceneAsset sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectConfigurator.ScenePath);
            Selection.activeObject = sceneAsset;
            EditorGUIUtility.PingObject(sceneAsset);

            Debug.Log($"[LenteraDirah] Scene prototipe dibuat ({saved}): {ProjectConfigurator.ScenePath}");
        }

        private static bool[,] BuildLayoutLevel1()
        {
            bool[,] open = new bool[MapWidth, MapHeight];

            CarveRect(open, 16, 12, 12, 10);
            CarveRect(open, 21, 21, 2, 4);
            CarveRect(open, 18, 25, 8, 5);
            CarveRect(open, 12, 16, 4, 2);
            CarveRect(open, 4, 14, 9, 7);
            CarveRect(open, 27, 16, 4, 2);
            CarveRect(open, 31, 14, 9, 7);
            CarveRect(open, 21, 10, 2, 2);
            CarveRect(open, 19, 5, 4, 6);

            return open;
        }

        /// <summary>Hutan bambu: lorong sempit berkelok dengan beberapa clearing.</summary>
        private static bool[,] BuildLayoutLevel2()
        {
            bool[,] open = new bool[MapWidth, MapHeight];

            CarveRect(open, 20, 4, 4, 7);
            CarveRect(open, 10, 9, 12, 3);
            CarveRect(open, 4, 7, 8, 8);
            CarveRect(open, 5, 14, 3, 9);
            CarveRect(open, 7, 20, 14, 3);
            CarveRect(open, 18, 14, 10, 8);
            CarveRect(open, 27, 16, 9, 3);
            CarveRect(open, 33, 9, 7, 9);
            CarveRect(open, 27, 9, 6, 3);
            CarveRect(open, 22, 10, 3, 5);
            CarveRect(open, 24, 10, 4, 2);
            CarveRect(open, 21, 21, 3, 6);
            CarveRect(open, 16, 26, 12, 4);
            CarveRect(open, 9, 24, 8, 3);

            return open;
        }

        /// <summary>Pelataran setra: plaza tengah, sayap barat/timur, dan pura utara.</summary>
        private static bool[,] BuildLayoutLevel3()
        {
            bool[,] open = new bool[MapWidth, MapHeight];

            CarveRect(open, 20, 3, 4, 9);
            CarveRect(open, 13, 11, 18, 12);
            CarveRect(open, 17, 24, 10, 5);
            CarveRect(open, 21, 22, 3, 2);
            CarveRect(open, 4, 13, 8, 8);
            CarveRect(open, 12, 16, 2, 2);
            CarveRect(open, 32, 13, 8, 8);
            CarveRect(open, 30, 16, 2, 2);
            CarveRect(open, 5, 6, 8, 5);
            CarveRect(open, 12, 9, 3, 3);
            CarveRect(open, 31, 6, 8, 5);
            CarveRect(open, 30, 9, 2, 3);
            CarveRect(open, 5, 24, 8, 4);
            CarveRect(open, 12, 25, 6, 2);
            CarveRect(open, 31, 24, 8, 4);
            CarveRect(open, 26, 25, 6, 2);

            return open;
        }

        private static LevelSpec BuildLevelSpec(int number)
        {
            switch (number)
            {
                case 2:
                    return new LevelSpec
                    {
                        Number = 2,
                        Name = "Hutan Bambu Lemah Tulis",
                        Objective = "Telusuri lorong bambu dan kumpulkan 3 Lontar Suci.",
                        Layout = BuildLayoutLevel2(),
                        GroundTint = new Color(0.76f, 0.88f, 0.78f, 1f),
                        Theme = 2,
                        Spawn = new Vector3(21f, 6f, 0f),
                        Altar = new Vector3(22f, 17f, 0f),
                        LontarPositions = new[]
                        {
                            new Vector3(22f, 28f, 0f),
                            new Vector3(6f, 10f, 0f),
                            new Vector3(37f, 12f, 0f)
                        },
                        LontarNames = new[] { "Lontar Tutur", "Lontar Wariga", "Lontar Gending" },
                        LontarQuotes = new[]
                        {
                            "Lontar Tutur: ajaran tentang tata krama dan kebijaksanaan.",
                            "Lontar Wariga: ilmu membaca tanda alam dan waktu bercocok tanam.",
                            "Lontar Gending: seni suara yang menjaga harmoni manusia dan alam."
                        },
                        OilPositions = new[]
                        {
                            new Vector3(12f, 10f, 0f),
                            new Vector3(32f, 17f, 0f),
                            new Vector3(22f, 24f, 0f)
                        },
                        Enemies = new[]
                        {
                            new EnemySpec
                            {
                                Name = "Bayangan_L2_Barat",
                                Spawn = new Vector3(6f, 10f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(6f, 13f, 0f), new Vector3(9f, 13f, 0f), new Vector3(9f, 10f, 0f)
                                }
                            },
                            new EnemySpec
                            {
                                Name = "Bayangan_L2_Tengah",
                                Spawn = new Vector3(19f, 15f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(25f, 15f, 0f), new Vector3(25f, 20f, 0f), new Vector3(19f, 20f, 0f)
                                }
                            },
                            new EnemySpec
                            {
                                Name = "Bayangan_L2_Timur",
                                Spawn = new Vector3(36f, 10f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(36f, 15f, 0f), new Vector3(34f, 15f, 0f)
                                }
                            },
                            new EnemySpec
                            {
                                Name = "Bayangan_L2_Utara",
                                Spawn = new Vector3(18f, 27f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(26f, 27f, 0f), new Vector3(26f, 29f, 0f), new Vector3(18f, 29f, 0f)
                                }
                            }
                        }
                    };

                case 3:
                    return new LevelSpec
                    {
                        Number = 3,
                        Name = "Pelataran Setra Gandamayu",
                        Objective = "Telusuri pelataran setra dan kumpulkan 3 Lontar Suci.",
                        Layout = BuildLayoutLevel3(),
                        GroundTint = new Color(0.9f, 0.84f, 0.78f, 1f),
                        Theme = 3,
                        Spawn = new Vector3(21f, 5f, 0f),
                        Altar = new Vector3(22f, 16.5f, 0f),
                        LontarPositions = new[]
                        {
                            new Vector3(22f, 27f, 0f),
                            new Vector3(9f, 17f, 0f),
                            new Vector3(34f, 17f, 0f)
                        },
                        LontarNames = new[] { "Lontar Kanda", "Lontar Calonarang", "Lontar Purwa" },
                        LontarQuotes = new[]
                        {
                            "Lontar Kanda: catatan asal-usul dan perjalanan leluhur.",
                            "Lontar Calonarang: kisah yang mengingatkan bahaya angkara murka.",
                            "Lontar Purwa: kisah awal yang menjaga keseimbangan dunia."
                        },
                        OilPositions = new[]
                        {
                            new Vector3(16f, 14f, 0f),
                            new Vector3(27f, 19f, 0f),
                            new Vector3(22f, 23f, 0f)
                        },
                        Enemies = new[]
                        {
                            new EnemySpec
                            {
                                Name = "Bayangan_L3_PlazaBarat",
                                Spawn = new Vector3(15f, 13f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(15f, 20f, 0f), new Vector3(19f, 20f, 0f)
                                }
                            },
                            new EnemySpec
                            {
                                Name = "Bayangan_L3_PlazaTimur",
                                Spawn = new Vector3(28f, 13f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(28f, 20f, 0f), new Vector3(25f, 20f, 0f)
                                }
                            },
                            new EnemySpec
                            {
                                Name = "Bayangan_L3_SayapBarat",
                                Spawn = new Vector3(6f, 15f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(10f, 15f, 0f), new Vector3(10f, 19f, 0f), new Vector3(6f, 19f, 0f)
                                }
                            },
                            new EnemySpec
                            {
                                Name = "Bayangan_L3_SayapTimur",
                                Spawn = new Vector3(36f, 15f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(33f, 15f, 0f), new Vector3(33f, 19f, 0f), new Vector3(36f, 19f, 0f)
                                }
                            },
                            new EnemySpec
                            {
                                Name = "Bayangan_L3_Pura",
                                Spawn = new Vector3(19f, 26f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(25f, 26f, 0f), new Vector3(25f, 27f, 0f), new Vector3(19f, 27f, 0f)
                                }
                            }
                        }
                    };

                default:
                    return new LevelSpec
                    {
                        Number = 1,
                        Name = "Desa Girah Bagian Luar",
                        Objective = "Kumpulkan 3 Lontar Suci di sektor utara, barat, dan timur desa.",
                        Layout = BuildLayoutLevel1(),
                        GroundTint = new Color(0.82f, 0.88f, 0.95f, 1f),
                        Theme = 1,
                        Spawn = new Vector3(21f, 7f, 0f),
                        Altar = new Vector3(22f, 17f, 0f),
                        LontarPositions = new[]
                        {
                            new Vector3(21f, 27f, 0f),
                            new Vector3(6f, 16f, 0f),
                            new Vector3(37f, 16f, 0f)
                        },
                        LontarNames = new[] { "Lontar Usada", "Lontar Dharma", "Lontar Rwa Bhineda" },
                        LontarQuotes = new[]
                        {
                            "Lontar Usada: ilmu pengobatan suci yang menyembuhkan tanpa melukai.",
                            "Lontar Dharma: kebenaran dan kewajiban, dijaga melalui perbuatan baik.",
                            "Lontar Rwa Bhineda: terang dan gelap selalu hidup berdampingan, saling menyeimbangkan."
                        },
                        OilPositions = new[]
                        {
                            new Vector3(24f, 27f, 0f),
                            new Vector3(10f, 16f, 0f),
                            new Vector3(33f, 16f, 0f)
                        },
                        Enemies = new[]
                        {
                            new EnemySpec
                            {
                                Name = "EnemyBayangan_Utara",
                                Spawn = new Vector3(22f, 23f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(22f, 22f, 0f), new Vector3(22f, 28f, 0f), new Vector3(20f, 28f, 0f)
                                }
                            },
                            new EnemySpec
                            {
                                Name = "EnemyBayangan_Barat",
                                Spawn = new Vector3(14f, 17f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(13f, 17f, 0f), new Vector3(6f, 17f, 0f), new Vector3(6f, 20f, 0f)
                                }
                            },
                            new EnemySpec
                            {
                                Name = "EnemyBayangan_Timur",
                                Spawn = new Vector3(29f, 17f, 0f),
                                Waypoints = new[]
                                {
                                    new Vector3(30f, 17f, 0f), new Vector3(37f, 17f, 0f), new Vector3(37f, 20f, 0f)
                                }
                            }
                        }
                    };
            }
        }

        private static LevelController CreateLevel(Transform parent, LevelSpec spec, Material material, GameObject player)
        {
            GameObject levelObject = new GameObject($"Level_{spec.Number}_{Slug(spec.Name)}");
            levelObject.transform.SetParent(parent, false);

            CreateTilemaps(levelObject.transform, spec.Layout, material, spec.GroundTint);
            CreateBalineseProps(levelObject.transform, material, spec.Theme);
            CreateEnemies(levelObject.transform, material, spec.Enemies, player.GetComponent<PlayerController>());
            CreateCollectibles(levelObject.transform, material, spec);
            CreateAltar(levelObject.transform, material, spec.Altar);

            GameObject spawnObject = new GameObject("SpawnPoint");
            spawnObject.transform.SetParent(levelObject.transform, false);
            spawnObject.transform.position = spec.Spawn;

            LevelController controller = levelObject.AddComponent<LevelController>();
            BindInt(controller, "levelNumber", spec.Number);
            BindString(controller, "levelName", spec.Name);
            BindString(controller, "objective", spec.Objective);
            Bind(controller, "spawnPoint", spawnObject.transform);

            if (spec.Number > 1)
            {
                levelObject.SetActive(false);
            }

            return controller;
        }

        private static LevelManager CreateLevelManager(Transform parent, PlayerController player, CameraFollow2D cameraFollow, LevelController[] levels)
        {
            GameObject managerObject = new GameObject("_LevelManager");
            managerObject.transform.SetParent(parent, false);

            LevelManager levelManager = managerObject.AddComponent<LevelManager>();

            BindArray(levelManager, "levels", System.Array.ConvertAll(levels, level => (UnityEngine.Object)level));
            Bind(levelManager, "player", player);
            Bind(levelManager, "cameraFollow", cameraFollow);

            return levelManager;
        }

        private static string Slug(string value)
        {
            return value.Replace(" ", string.Empty);
        }

        private static void CarveRect(bool[,] open, int startX, int startY, int width, int height)
        {
            for (int y = startY; y < startY + height; y++)
            {
                for (int x = startX; x < startX + width; x++)
                {
                    if (x >= 0 && x < MapWidth && y >= 0 && y < MapHeight)
                    {
                        open[x, y] = true;
                    }
                }
            }
        }

        private static bool IsOpen(bool[,] open, int x, int y)
        {
            return x >= 0 && x < MapWidth && y >= 0 && y < MapHeight && open[x, y];
        }

        private static bool TouchesOpenTile(bool[,] open, int x, int y)
        {
            for (int offsetY = -1; offsetY <= 1; offsetY++)
            {
                for (int offsetX = -1; offsetX <= 1; offsetX++)
                {
                    if (IsOpen(open, x + offsetX, y + offsetY))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void CreateGlobalLight(Transform parent)
        {
            GameObject lightObject = new GameObject("Global Light 2D");
            lightObject.transform.SetParent(parent, false);

            Light2D light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = Midnight;
            light.intensity = 0.08f;
            light.blendStyleIndex = 0;
        }

        private static void CreateTilemaps(Transform parent, bool[,] open, Material litMaterial, Color groundTint)
        {
            int[,] floorCells = { { 11, 6 }, { 13, 6 }, { 18, 6 }, { 19, 6 } };
            Tile[] floorTiles = new Tile[floorCells.GetLength(0)];

            for (int i = 0; i < floorTiles.Length; i++)
            {
                Sprite sprite = ProjectConfigurator.GetSprite(ProjectConfigurator.ArtRoot + "/Tilesets/TilesetFloor.png", floorCells[i, 0], floorCells[i, 1]);
                floorTiles[i] = CreateTileAsset($"Tile_Floor_{i}", sprite, Tile.ColliderType.None);
            }

            Sprite wallSprite = ProjectConfigurator.GetSprite(ProjectConfigurator.ArtRoot + "/Tilesets/TilesetNature.png", WallColumn, WallRow);
            Tile wallTile = CreateTileAsset("Tile_Wall", wallSprite, Tile.ColliderType.Grid);

            GameObject gridObject = new GameObject("Grid", typeof(Grid));
            gridObject.transform.SetParent(parent, false);
            Grid grid = gridObject.GetComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            Tilemap ground = CreateTilemap(gridObject.transform, "Tilemap_Ground", 0, false, litMaterial);
            Tilemap walls = CreateTilemap(gridObject.transform, "Tilemap_Walls", 1, true, litMaterial);

            walls.gameObject.tag = "Obstacle";
            int obstacleLayer = LayerMask.NameToLayer("Obstacle");
            if (obstacleLayer >= 0)
            {
                walls.gameObject.layer = obstacleLayer;
            }

            for (int y = 0; y < MapHeight; y++)
            {
                for (int x = 0; x < MapWidth; x++)
                {
                    Vector3Int cell = new Vector3Int(x, y, 0);
                    ground.SetTile(cell, floorTiles[(x * 7 + y * 13) & 3]);

                    if (!IsOpen(open, x, y) && TouchesOpenTile(open, x, y))
                    {
                        walls.SetTile(cell, wallTile);
                    }
                }
            }

            ground.color = groundTint;
        }

        private static Tilemap CreateTilemap(Transform parent, string name, int sortingOrder, bool withCollider, Material litMaterial)
        {
            GameObject tilemapObject = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
            tilemapObject.transform.SetParent(parent, false);

            TilemapRenderer renderer = tilemapObject.GetComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;
            renderer.sharedMaterial = litMaterial;

            if (withCollider)
            {
                tilemapObject.AddComponent<TilemapCollider2D>();
            }

            Tilemap tilemap = tilemapObject.GetComponent<Tilemap>();
            tilemap.color = Color.white;
            tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);

            return tilemap;
        }

        private static Tile CreateTileAsset(string name, Sprite sprite, Tile.ColliderType colliderType)
        {
            string path = ProjectConfigurator.ArtRoot + "/Tilesets/" + name + ".asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);

            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, path);
            }

            tile.sprite = sprite;
            tile.color = Color.white;
            tile.colliderType = colliderType;
            EditorUtility.SetDirty(tile);

            return tile;
        }

        private static void CreateBalineseProps(Transform parent, Material litMaterial, int theme)
        {
            GameObject props = new GameObject("BalineseProps");
            props.transform.SetParent(parent, false);

            if (theme == 2)
            {
                CreateGapura(props.transform, litMaterial, "GapuraHutan", new Vector3(21.5f, 8f, 0f), 0.85f);

                CreateBeringin(props.transform, litMaterial, "Beringin_Hutan_BaratDaya", new Vector3(4f, 8f, 0f), true);
                CreateBeringin(props.transform, litMaterial, "Beringin_Hutan_TimurDaya", new Vector3(39f, 10f, 0f), true);
                CreateBeringin(props.transform, litMaterial, "Beringin_Hutan_BaratLaut", new Vector3(5f, 21f, 0f), true);
                CreateBeringin(props.transform, litMaterial, "Beringin_Hutan_TimurLaut", new Vector3(38f, 16f, 0f), true);
                CreateBeringin(props.transform, litMaterial, "Beringin_Hutan_Barat", new Vector3(9f, 13f, 0f), false);
                CreateBeringin(props.transform, litMaterial, "Beringin_Hutan_Timur", new Vector3(34f, 14f, 0f), false);
                CreateBeringin(props.transform, litMaterial, "Beringin_Hutan_UtaraBarat", new Vector3(16f, 27f, 0f), false);
                CreateBeringin(props.transform, litMaterial, "Beringin_Hutan_UtaraTimur", new Vector3(27f, 27f, 0f), false);

                CreatePelinggih(props.transform, litMaterial, "Pelinggih_Hutan_Barat", new Vector3(10f, 25f, 0f));
                CreatePelinggih(props.transform, litMaterial, "Pelinggih_Hutan_Timur", new Vector3(23f, 25f, 0f));

                Vector2[] forestPenjor =
                {
                    new Vector2(13f, 20f), new Vector2(28f, 20f), new Vector2(16f, 14f),
                    new Vector2(27f, 14f), new Vector2(8f, 22f), new Vector2(35f, 9f)
                };

                for (int i = 0; i < forestPenjor.Length; i++)
                {
                    CreateEnvironmentProp(props.transform, litMaterial, $"Penjor_Hutan_{i + 1}", "Penjor.png",
                        new Vector3(forestPenjor[i].x, forestPenjor[i].y, 0f), 10, 1f);
                }

                return;
            }

            if (theme == 3)
            {
                CreateGapura(props.transform, litMaterial, "GapuraSetra", new Vector3(21.5f, 8f, 0f), 0.85f);

                CreateMeru(props.transform, litMaterial, "PuraMeru_Setra_Barat", new Vector3(7f, 19f, 0f));
                CreateMeru(props.transform, litMaterial, "PuraMeru_Setra_Timur", new Vector3(37f, 19f, 0f));

                CreateBaleKulkul(props.transform, litMaterial, "BaleKulkul_Setra_Barat", new Vector3(18f, 21f, 0f));
                CreateBaleKulkul(props.transform, litMaterial, "BaleKulkul_Setra_Timur", new Vector3(26f, 12f, 0f));

                CreateBeringin(props.transform, litMaterial, "Beringin_Setra_BaratLaut", new Vector3(4f, 20f, 0f), true);
                CreateBeringin(props.transform, litMaterial, "Beringin_Setra_TimurLaut", new Vector3(39f, 20f, 0f), true);
                CreateBeringin(props.transform, litMaterial, "Beringin_Setra_BaratDaya", new Vector3(5f, 7f, 0f), false);
                CreateBeringin(props.transform, litMaterial, "Beringin_Setra_TimurDaya", new Vector3(38f, 7f, 0f), false);
                CreateBeringin(props.transform, litMaterial, "Beringin_Setra_UtaraBarat", new Vector3(17f, 27f, 0f), false);
                CreateBeringin(props.transform, litMaterial, "Beringin_Setra_UtaraTimur", new Vector3(26f, 27f, 0f), false);

                CreatePelinggih(props.transform, litMaterial, "Pelinggih_Setra_1", new Vector3(14f, 12f, 0f));
                CreatePelinggih(props.transform, litMaterial, "Pelinggih_Setra_2", new Vector3(29f, 12f, 0f));
                CreatePelinggih(props.transform, litMaterial, "Pelinggih_Setra_3", new Vector3(16f, 21f, 0f));
                CreatePelinggih(props.transform, litMaterial, "Pelinggih_Setra_4", new Vector3(27f, 21f, 0f));
                CreatePelinggih(props.transform, litMaterial, "Pelinggih_Setra_5", new Vector3(18f, 14f, 0f));
                CreatePelinggih(props.transform, litMaterial, "Pelinggih_Setra_6", new Vector3(24f, 18f, 0f));

                Vector2[] setraPenjor =
                {
                    new Vector2(13f, 22f), new Vector2(30f, 22f),
                    new Vector2(12f, 10f), new Vector2(31f, 10f)
                };

                for (int i = 0; i < setraPenjor.Length; i++)
                {
                    CreateEnvironmentProp(props.transform, litMaterial, $"Penjor_Setra_{i + 1}", "Penjor.png",
                        new Vector3(setraPenjor[i].x, setraPenjor[i].y, 0f), 10, 1f);
                }

                return;
            }

            CreateGapura(props.transform, litMaterial, "GapuraKeluar", new Vector3(21.5f, 9f, 0f), 0.85f);
            CreateGapura(props.transform, litMaterial, "GapuraUtara", new Vector3(21.5f, 24.2f, 0f), 0.85f);

            CreateBeringin(props.transform, litMaterial, "Beringin_Plaza_BaratDaya", new Vector3(17.5f, 14.5f, 0f), true);
            CreateBeringin(props.transform, litMaterial, "Beringin_Plaza_TimurDaya", new Vector3(26.5f, 14.5f, 0f), true);
            CreateBeringin(props.transform, litMaterial, "Beringin_Plaza_BaratLaut", new Vector3(17.5f, 20.5f, 0f), true);
            CreateBeringin(props.transform, litMaterial, "Beringin_Plaza_TimurLaut", new Vector3(26.5f, 20.5f, 0f), true);
            CreateBeringin(props.transform, litMaterial, "Beringin_SektorBarat", new Vector3(4.8f, 19.5f, 0f), true);
            CreateBeringin(props.transform, litMaterial, "Beringin_SektorTimur", new Vector3(38.2f, 19.5f, 0f), true);
            CreateBeringin(props.transform, litMaterial, "Beringin_SektorUtara", new Vector3(19.2f, 28.5f, 0f), false);

            CreateMeru(props.transform, litMaterial, "PuraMeru_SektorBarat", new Vector3(7.5f, 18f, 0f));
            CreateMeru(props.transform, litMaterial, "PuraMeru_SektorTimur", new Vector3(35.5f, 18f, 0f));

            CreateBaleKulkul(props.transform, litMaterial, "BaleKulkul_AlunAlun", new Vector3(25.5f, 18.5f, 0f));
            CreateBaleKulkul(props.transform, litMaterial, "BaleKulkul_SektorUtara", new Vector3(23f, 28.7f, 0f));

            CreatePelinggih(props.transform, litMaterial, "Pelinggih_BaratDaya", new Vector3(16.9f, 13.6f, 0f));
            CreatePelinggih(props.transform, litMaterial, "Pelinggih_TimurDaya", new Vector3(27.1f, 13.6f, 0f));
            CreatePelinggih(props.transform, litMaterial, "Pelinggih_BaratLaut", new Vector3(16.9f, 20.4f, 0f));
            CreatePelinggih(props.transform, litMaterial, "Pelinggih_TimurLaut", new Vector3(27.1f, 20.4f, 0f));

            Vector2[] penjorPositions =
            {
                new Vector2(16.7f, 16.5f), new Vector2(27.3f, 16.5f),
                new Vector2(20f, 13.2f), new Vector2(23.5f, 13.2f),
                new Vector2(20f, 21.3f), new Vector2(23.5f, 21.3f)
            };

            for (int i = 0; i < penjorPositions.Length; i++)
            {
                CreateEnvironmentProp(props.transform, litMaterial, $"Penjor_{i + 1}", "Penjor.png",
                    new Vector3(penjorPositions[i].x, penjorPositions[i].y, 0f), 10, 1f);
            }
        }

        private static void CreateGapura(Transform parent, Material material, string name, Vector3 position, float scale)
        {
            GameObject gate = CreateEnvironmentProp(parent, material, name, "Gapura_CandiBentar.png", position, 9, scale);

            AddBoxCollider(gate, new Vector2(-1.9f, -1.3f), new Vector2(1.7f, 2.4f));
            AddBoxCollider(gate, new Vector2(1.9f, -1.3f), new Vector2(1.7f, 2.4f));

            GameObject lightObject = new GameObject("GapuraLight");
            lightObject.transform.SetParent(gate.transform, false);
            lightObject.transform.localPosition = new Vector3(0f, 2.1f, 0f);

            Light2D light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = Gold;
            light.intensity = 0.8f;
            light.pointLightOuterRadius = 3.2f;
            light.pointLightInnerRadius = 0.3f;
        }

        private static void CreateBeringin(Transform parent, Material material, string name, Vector3 position, bool large)
        {
            string spriteFile = large ? "PohonBeringin_Besar.png" : "PohonBeringin_Kecil.png";
            GameObject tree = CreateEnvironmentProp(parent, material, name, spriteFile, position, 11, 1f);

            AddCircleCollider(tree, new Vector2(0f, large ? -2.1f : -1.6f), large ? 0.45f : 0.35f);
        }

        private static void CreateMeru(Transform parent, Material material, string name, Vector3 position)
        {
            GameObject meru = CreateEnvironmentProp(parent, material, name, "PuraMeru.png", position, 11, 1f);
            AddBoxCollider(meru, new Vector2(0f, -2.1f), new Vector2(1.4f, 1.8f));
        }

        private static void CreateBaleKulkul(Transform parent, Material material, string name, Vector3 position)
        {
            GameObject bale = CreateEnvironmentProp(parent, material, name, "BaleKulkul.png", position, 11, 1f);
            AddBoxCollider(bale, new Vector2(0f, -1f), new Vector2(1.6f, 1f));
        }

        private static void CreatePelinggih(Transform parent, Material material, string name, Vector3 position)
        {
            GameObject shrine = CreateEnvironmentProp(parent, material, name, "Pelinggih.png", position, 10, 1f);
            AddBoxCollider(shrine, new Vector2(0f, -0.7f), new Vector2(0.8f, 0.6f));
        }

        private static GameObject CreateEnvironmentProp(Transform parent, Material material, string name, string spriteFile,
            Vector3 position, int sortingOrder, float scale)
        {
            GameObject prop = new GameObject(name);
            prop.transform.SetParent(parent, false);
            prop.transform.position = position;
            prop.transform.localScale = Vector3.one * scale;

            SpriteRenderer renderer = prop.AddComponent<SpriteRenderer>();
            renderer.sprite = ProjectConfigurator.GetSpriteByIndex(ProjectConfigurator.ArtRoot + "/Environment/" + spriteFile, 0);
            renderer.sortingOrder = sortingOrder;
            renderer.sharedMaterial = material;

            return prop;
        }

        private static void AddBoxCollider(GameObject target, Vector2 offset, Vector2 size)
        {
            BoxCollider2D collider = target.AddComponent<BoxCollider2D>();
            collider.offset = offset;
            collider.size = size;
        }

        private static void AddCircleCollider(GameObject target, Vector2 offset, float radius)
        {
            CircleCollider2D collider = target.AddComponent<CircleCollider2D>();
            collider.offset = offset;
            collider.radius = radius;
        }

        private static GameObject CreatePlayer(Transform parent, Material litMaterial)
        {
            GameObject player = new GameObject("Player (Bahula)");
            player.transform.SetParent(parent, false);
            player.transform.position = new Vector3(21f, 7f, 0f);
            player.tag = "Player";

            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0)
            {
                player.layer = playerLayer;
            }

            SpriteRenderer renderer = player.AddComponent<SpriteRenderer>();
            renderer.sprite = ProjectConfigurator.GetSprite(ProjectConfigurator.BahulaSheet, 0, 0);
            renderer.sortingOrder = 10;
            renderer.sharedMaterial = litMaterial;

            Rigidbody2D body = player.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D collider = player.AddComponent<CircleCollider2D>();
            collider.radius = 0.32f;
            collider.offset = new Vector2(0f, -0.08f);

            Animator animator = player.AddComponent<Animator>();
            animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorController>(ProjectConfigurator.BahulaControllerPath);

            GameObject lanternObject = new GameObject("LanternLight");
            lanternObject.transform.SetParent(player.transform, false);
            lanternObject.transform.localPosition = Vector3.zero;

            Light2D lantern = lanternObject.AddComponent<Light2D>();
            lantern.lightType = Light2D.LightType.Point;
            lantern.color = Gold;
            lantern.intensity = 1.4f;
            lantern.pointLightOuterRadius = 6f;
            lantern.pointLightInnerRadius = 0.8f;
            lantern.pointLightInnerAngle = 360f;
            lantern.pointLightOuterAngle = 360f;

            PlayerController controller = player.AddComponent<PlayerController>();

            Bind(controller, "lanternLight", lantern);
            Bind(controller, "spriteRenderer", renderer);
            Bind(controller, "animator", animator);
            BindLayerMask(controller, "enemyMask", LayerMask.GetMask("Enemy"));

            return player;
        }

        private static void CreateEnemies(Transform parent, Material litMaterial, EnemySpec[] specs, PlayerController player)
        {
            AnimatorController spiritController = AssetDatabase.LoadAssetAtPath<AnimatorController>(ProjectConfigurator.SpiritControllerPath);

            foreach (EnemySpec spec in specs)
            {
                CreateEnemy(parent, litMaterial, spiritController, player, spec.Name, spec.Spawn, spec.Waypoints);
            }
        }

        private static void CreateEnemy(Transform parent, Material litMaterial, AnimatorController controller, PlayerController player,
            string name, Vector3 position, Vector3[] waypointPositions)
        {
            GameObject enemy = new GameObject(name);
            enemy.transform.SetParent(parent, false);
            enemy.transform.position = position;
            enemy.tag = "Enemy";

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0)
            {
                enemy.layer = enemyLayer;
            }

            SpriteRenderer renderer = enemy.AddComponent<SpriteRenderer>();
            renderer.sprite = ProjectConfigurator.GetSprite(ProjectConfigurator.SpiritSheet, 0, 0);
            renderer.sortingOrder = 9;
            renderer.sharedMaterial = litMaterial;
            renderer.color = Violet;

            Rigidbody2D body = enemy.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D solid = enemy.AddComponent<CircleCollider2D>();
            solid.radius = 0.28f;

            CircleCollider2D hitZone = enemy.AddComponent<CircleCollider2D>();
            hitZone.radius = 0.45f;
            hitZone.isTrigger = true;

            if (controller != null)
            {
                Animator animator = enemy.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
            }

            GameObject auraObject = new GameObject("AuraWabah");
            auraObject.transform.SetParent(enemy.transform, false);
            auraObject.transform.localPosition = Vector3.zero;

            Light2D aura = auraObject.AddComponent<Light2D>();
            aura.lightType = Light2D.LightType.Point;
            aura.color = Violet;
            aura.intensity = 0.55f;
            aura.pointLightOuterRadius = 2.2f;
            aura.pointLightInnerRadius = 0.2f;

            GameObject waypointRoot = new GameObject(name + "_Waypoints");
            waypointRoot.transform.SetParent(parent, false);

            List<Transform> waypoints = new List<Transform>();

            for (int i = 0; i < waypointPositions.Length; i++)
            {
                GameObject waypoint = new GameObject($"Waypoint_{i}");
                waypoint.transform.SetParent(waypointRoot.transform, false);
                waypoint.transform.position = waypointPositions[i];
                waypoints.Add(waypoint.transform);
            }

            EnemyShadowAI ai = enemy.AddComponent<EnemyShadowAI>();

            Bind(ai, "spriteRenderer", renderer);
            Bind(ai, "auraLight", aura);
            Bind(ai, "player", player);
            BindArray(ai, "waypoints", waypoints.ToArray());
        }

        private static void CreateCollectibles(Transform parent, Material litMaterial, LevelSpec spec)
        {
            for (int i = 0; i < spec.LontarPositions.Length; i++)
            {
                CreateCollectible(parent, litMaterial, $"Lontar_{spec.Number}_{i + 1}", CollectibleType.Lontar,
                    spec.LontarPositions[i], spec.LontarNames[i], spec.LontarQuotes[i]);
            }

            for (int i = 0; i < spec.OilPositions.Length; i++)
            {
                CreateCollectible(parent, litMaterial, $"Minyak_{spec.Number}_{i + 1}", CollectibleType.Oil,
                    spec.OilPositions[i], null, null);
            }
        }

        private static void CreateCollectible(Transform parent, Material litMaterial, string name, CollectibleType type,
            Vector3 position, string lontarName, string wisdomQuote)
        {
            GameObject item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.transform.position = position;

            SpriteRenderer renderer = item.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 8;
            renderer.sharedMaterial = litMaterial;

            if (type == CollectibleType.Lontar)
            {
                renderer.sprite = ProjectConfigurator.GetSpriteByIndex(ProjectConfigurator.ArtRoot + "/Items/Lontar.png", 0);
            }
            else
            {
                renderer.sprite = ProjectConfigurator.GetSpriteByIndex(ProjectConfigurator.ArtRoot + "/Items/OilJar.png", 0);
                item.transform.localScale = Vector3.one * 1.6f;
            }

            CircleCollider2D collider = item.AddComponent<CircleCollider2D>();
            collider.radius = 0.45f;
            collider.isTrigger = true;

            GameObject glowObject = new GameObject("Glow");
            glowObject.transform.SetParent(item.transform, false);
            glowObject.transform.localPosition = Vector3.zero;

            Light2D glow = glowObject.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = Gold;
            glow.intensity = 0.9f;
            glow.pointLightOuterRadius = 2.4f;
            glow.pointLightInnerRadius = 0.1f;

            CollectibleItem collectible = item.AddComponent<CollectibleItem>();

            BindEnum(collectible, "itemType", (int)type);

            if (!string.IsNullOrEmpty(lontarName))
            {
                BindString(collectible, "lontarName", lontarName);
            }

            if (!string.IsNullOrEmpty(wisdomQuote))
            {
                BindString(collectible, "wisdomQuote", wisdomQuote);
            }

            Bind(collectible, "glowLight", glow);

            if (type == CollectibleType.Lontar)
            {
                SavePrefabCopy(item, "LontarSuci");
            }
            else
            {
                SavePrefabCopy(item, "MinyakObor");
            }
        }

        private static void CreateAltar(Transform parent, Material litMaterial, Vector3 position)
        {
            GameObject altar = new GameObject("AltarPenyucian");
            altar.transform.SetParent(parent, false);
            altar.transform.position = position;
            altar.transform.localScale = Vector3.one * 2.2f;

            SpriteRenderer renderer = altar.AddComponent<SpriteRenderer>();
            renderer.sprite = ProjectConfigurator.GetSprite(ProjectConfigurator.ArtRoot + "/Tilesets/TilesetElement.png", AltarColumn, AltarRow);
            renderer.sortingOrder = 5;
            renderer.sharedMaterial = litMaterial;

            BoxCollider2D trigger = altar.AddComponent<BoxCollider2D>();
            trigger.size = new Vector2(0.7f, 0.7f);
            trigger.offset = new Vector2(0f, -0.2f);
            trigger.isTrigger = true;

            GameObject lightObject = new GameObject("AltarLight");
            lightObject.transform.SetParent(altar.transform, false);
            lightObject.transform.localPosition = Vector3.zero;

            Light2D altarLight = lightObject.AddComponent<Light2D>();
            altarLight.lightType = Light2D.LightType.Point;
            altarLight.color = Gold;
            altarLight.intensity = 0.25f;
            altarLight.pointLightOuterRadius = 3.6f;
            altarLight.pointLightInnerRadius = 0.4f;

            AltarPurification altarPurification = altar.AddComponent<AltarPurification>();

            Bind(altarPurification, "altarLight", altarLight);
            Bind(altarPurification, "spriteRenderer", renderer);

            SavePrefabCopy(altar, "AltarPenyucian");
        }

        private static CameraFollow2D CreateCamera(Transform target)
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(21f, 8f, -10f);

            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 8f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = NightBackground;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;

            cameraObject.AddComponent<AudioListener>();

            if (cameraObject.GetComponent<UniversalAdditionalCameraData>() == null)
            {
                cameraObject.AddComponent<UniversalAdditionalCameraData>();
            }

            CameraFollow2D follow = cameraObject.AddComponent<CameraFollow2D>();
            Bind(follow, "target", target);

            float halfHeight = camera.orthographicSize;
            float halfWidth = halfHeight * (16f / 9f);

            follow.SetBounds(
                new Vector2(halfWidth, halfHeight),
                new Vector2(MapWidth - halfWidth, MapHeight - halfHeight));

            return follow;
        }

        private static void CreateManagers(out GameManager gameManager, out AudioManager audioManager, out UIManager uiManager)
        {
            GameObject managers = new GameObject("_Managers");

            gameManager = managers.AddComponent<GameManager>();
            audioManager = managers.AddComponent<AudioManager>();
            uiManager = managers.AddComponent<UIManager>();
        }

        private static void BindAudio(AudioManager audioManager)
        {
            Bind(audioManager, "bgmClip", AssetDatabase.LoadAssetAtPath<AudioClip>(ProjectConfigurator.ProjectRoot + "/Audio/BGM/bgm_gamelan_girah.ogg"));
            Bind(audioManager, "sfxLontar", AssetDatabase.LoadAssetAtPath<AudioClip>(ProjectConfigurator.ProjectRoot + "/Audio/SFX/pickup_lontar.wav"));
            Bind(audioManager, "sfxBurst", AssetDatabase.LoadAssetAtPath<AudioClip>(ProjectConfigurator.ProjectRoot + "/Audio/SFX/light_burst.wav"));
            Bind(audioManager, "sfxOil", AssetDatabase.LoadAssetAtPath<AudioClip>(ProjectConfigurator.ProjectRoot + "/Audio/SFX/pickup_oil.wav"));
            Bind(audioManager, "sfxHurt", AssetDatabase.LoadAssetAtPath<AudioClip>(ProjectConfigurator.ProjectRoot + "/Audio/SFX/hurt.wav"));
            Bind(audioManager, "sfxVictory", AssetDatabase.LoadAssetAtPath<AudioClip>(ProjectConfigurator.ProjectRoot + "/Audio/SFX/victory.wav"));
        }

        private static UiRefs CreateUserInterface()
        {
            uiFont = LoadFont();

            UiRefs refs = new UiRefs();

            GameObject canvasObject = new GameObject("Canvas UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            Sprite panelSprite = ProjectConfigurator.GetSpriteByIndex(ProjectConfigurator.ArtRoot + "/UI/PanelBox.png", 0);
            Sprite dialogSprite = ProjectConfigurator.GetSpriteByIndex(ProjectConfigurator.ArtRoot + "/UI/DialogBox.png", 0);
            Sprite heartSprite = ProjectConfigurator.GetSprite(ProjectConfigurator.ArtRoot + "/UI/Heart.png", 0, 0);
            Sprite mpuPortrait = ProjectConfigurator.GetSpriteByIndex(ProjectConfigurator.ArtRoot + "/Characters/MpuBharada_Faceset.png", 0);

            HudRefs hud = CreateHud(canvas.transform, panelSprite, heartSprite);

            refs.Hud = hud.Panel;
            refs.EnergyFill = hud.EnergyFill;
            refs.EnergyText = hud.EnergyText;
            refs.LontarText = hud.LontarText;
            refs.HintText = hud.HintText;
            refs.TimerText = hud.TimerText;
            refs.LightStatusText = hud.LightStatusText;
            refs.LevelText = hud.LevelText;
            refs.ScoreText = hud.ScoreText;
            refs.Hearts = hud.Hearts;

            refs.MainMenu = CreateMainMenu(canvas.transform, panelSprite, dialogSprite,
                out Button startButton, out Button howToPlayButton, out Button settingsButton,
                out Button creditsButton, out Button quitButton, out Button shopOpenButton,
                out Text walletText);
            refs.StartButton = startButton;
            refs.ShopOpenButton = shopOpenButton;
            refs.WalletText = walletText;
            refs.HowToPlayButton = howToPlayButton;
            refs.SettingsButton = settingsButton;
            refs.CreditsButton = creditsButton;
            refs.QuitButton = quitButton;

            refs.DifficultySelect = CreateDifficultySelect(canvas.transform, panelSprite, dialogSprite,
                out Button[] difficultyStartButtons, out Button difficultyBackButton);
            refs.DifficultyStartButtons = difficultyStartButtons;
            refs.DifficultyBackButton = difficultyBackButton;

            refs.HowToPlay = CreateHowToPlay(canvas.transform, panelSprite, dialogSprite, out Button howToPlayCloseButton);
            refs.HowToPlayCloseButton = howToPlayCloseButton;

            refs.Dialog = CreateDialog(canvas.transform, panelSprite, dialogSprite, mpuPortrait, out Text dialogText, out Button dialogButton);
            refs.DialogText = dialogText;
            refs.DialogButton = dialogButton;

            refs.Victory = CreateVictoryScreen(canvas.transform, panelSprite, dialogSprite,
                out Text victoryHeading, out Text victoryText, out Text victoryRank,
                out Text victoryLevelScore, out Text victoryTotal, out Text victoryBest,
                out Button victoryButton, out Button victoryMenuButton, out Button victoryShopButton);
            refs.VictoryHeading = victoryHeading;
            refs.VictoryText = victoryText;
            refs.VictoryRankText = victoryRank;
            refs.VictoryLevelScoreText = victoryLevelScore;
            refs.VictoryTotalText = victoryTotal;
            refs.VictoryBestText = victoryBest;
            refs.VictoryButton = victoryButton;
            refs.VictoryMenuButton = victoryMenuButton;
            refs.VictoryShopButton = victoryShopButton;

            refs.GameOver = CreateGameOverScreen(canvas.transform, panelSprite, dialogSprite,
                out Text gameOverText, out Text gameOverScore, out Button gameOverButton, out Button gameOverMenuButton,
                out Button gameOverTirtaButton);
            refs.GameOverText = gameOverText;
            refs.GameOverScoreText = gameOverScore;
            refs.GameOverButton = gameOverButton;
            refs.GameOverMenuButton = gameOverMenuButton;
            refs.GameOverTirtaButton = gameOverTirtaButton;

            refs.Pause = CreatePause(canvas.transform, panelSprite, dialogSprite,
                out Button resumeButton, out Button pauseSettingsButton, out Button pauseMenuButton);
            refs.ResumeButton = resumeButton;
            refs.PauseSettingsButton = pauseSettingsButton;
            refs.PauseMenuButton = pauseMenuButton;

            refs.Settings = CreateSettings(canvas.transform, panelSprite, dialogSprite,
                out Button settingsCloseButton, out Slider bgmSlider, out Slider sfxSlider,
                out Text bgmValueText, out Text sfxValueText,
                out Button fullscreenButton, out Text fullscreenLabel);
            refs.SettingsCloseButton = settingsCloseButton;
            refs.BgmSlider = bgmSlider;
            refs.SfxSlider = sfxSlider;
            refs.BgmValueText = bgmValueText;
            refs.SfxValueText = sfxValueText;
            refs.FullscreenButton = fullscreenButton;
            refs.FullscreenLabel = fullscreenLabel;

            refs.Credits = CreateCredits(canvas.transform, panelSprite, dialogSprite, out Button creditsCloseButton);
            refs.CreditsCloseButton = creditsCloseButton;

            refs.Shop = CreateShop(canvas.transform, panelSprite, dialogSprite,
                out Text shopBalanceText, out Text shopNoteText, out Button shopCloseButton,
                out Button[] shopBuyButtons, out Text[] shopOwnedTexts);
            refs.ShopBalanceText = shopBalanceText;
            refs.ShopNoteText = shopNoteText;
            refs.ShopCloseButton = shopCloseButton;
            refs.ShopBuyButtons = shopBuyButtons;
            refs.ShopOwnedTexts = shopOwnedTexts;

            refs.Daily = CreateDailyReward(canvas.transform, panelSprite, dialogSprite,
                out Text dailyHeadingText, out Text dailyRewardText, out Text dailyStreakText,
                out Text dailyMessageText, out Button dailyClaimButton, out Button dailyCloseButton);
            refs.DailyHeadingText = dailyHeadingText;
            refs.DailyRewardText = dailyRewardText;
            refs.DailyStreakText = dailyStreakText;
            refs.DailyMessageText = dailyMessageText;
            refs.DailyClaimButton = dailyClaimButton;
            refs.DailyCloseButton = dailyCloseButton;

            refs.Dialog.SetActive(false);
            refs.DifficultySelect.SetActive(false);
            refs.Victory.SetActive(false);
            refs.GameOver.SetActive(false);
            refs.Hud.SetActive(false);
            refs.HowToPlay.SetActive(false);
            refs.Pause.SetActive(false);
            refs.Settings.SetActive(false);
            refs.Credits.SetActive(false);
            refs.Shop.SetActive(false);
            refs.Daily.SetActive(false);

            return refs;
        }

        private static HudRefs CreateHud(Transform canvas, Sprite panelSprite, Sprite heartSprite)
        {
            HudRefs refs = new HudRefs();
            RectTransform hud = Stretch(NewRect("HUD_Panel", canvas));
            refs.Panel = hud.gameObject;

            RectTransform title = Place(NewRect("TitleHUD", hud), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(800f, 44f));
            AddText(title, "LENTERA DIRAH", 30, Gold, TextAnchor.MiddleCenter);

            RectTransform levelLabel = Place(NewRect("LevelText", hud), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -64f), new Vector2(900f, 32f));
            refs.LevelText = AddText(levelLabel, "LEVEL 1/3 — DESA GIRAH BAGIAN LUAR", 20,
                new Color(0.88f, 0.86f, 0.82f), TextAnchor.MiddleCenter);
            AddOutline(refs.LevelText, new Color(0f, 0f, 0f, 0.9f));

            refs.Hearts = new Image[3];

            for (int i = 0; i < 3; i++)
            {
                RectTransform heart = Place(NewRect($"Heart_{i + 1}", hud), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(26f + i * 46f, -30f), new Vector2(40f, 40f));
                refs.Hearts[i] = AddImage(heart, heartSprite, Color.white, false);
                refs.Hearts[i].preserveAspect = true;
            }

            RectTransform energyBar = Place(NewRect("EnergyBar", hud), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -96f), new Vector2(430f, 36f));
            AddImage(energyBar, panelSprite, new Color(0.06f, 0.06f, 0.12f, 0.92f), true);

            RectTransform fill = Stretch(NewRect("EnergyFill", energyBar));
            fill.offsetMin = new Vector2(3f, 3f);
            fill.offsetMax = new Vector2(-3f, -3f);
            refs.EnergyFill = AddImage(fill, panelSprite, Gold, false);
            refs.EnergyFill.type = Image.Type.Filled;
            refs.EnergyFill.fillMethod = Image.FillMethod.Horizontal;
            refs.EnergyFill.fillOrigin = 0;
            refs.EnergyFill.fillAmount = 1f;

            RectTransform energyLabel = Stretch(NewRect("EnergyText", energyBar));
            refs.EnergyText = AddText(energyLabel, "ENERGI LENTERA: 100%", 20, Color.white, TextAnchor.MiddleCenter);
            AddOutline(refs.EnergyText, new Color(0f, 0f, 0f, 0.9f));

            RectTransform lontar = Place(NewRect("LontarCounter", hud), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-26f, -30f), new Vector2(460f, 44f));
            refs.LontarText = AddText(lontar, "LONTAR SUCI: 0 / 3", 28, Gold, TextAnchor.MiddleRight);
            AddOutline(refs.LontarText, new Color(0f, 0f, 0f, 0.9f));

            RectTransform timer = Place(NewRect("TimerText", hud), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-26f, -84f), new Vector2(460f, 36f));
            refs.TimerText = AddText(timer, "WAKTU  00:00", 24, new Color(0.392f, 0.784f, 1f), TextAnchor.MiddleRight);
            AddOutline(refs.TimerText, new Color(0f, 0f, 0f, 0.9f));

            RectTransform score = Place(NewRect("ScoreText", hud), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-26f, -120f), new Vector2(460f, 32f));
            refs.ScoreText = AddText(score, "SKOR: 0", 22, Gold, TextAnchor.MiddleRight);
            AddOutline(refs.ScoreText, new Color(0f, 0f, 0f, 0.9f));

            RectTransform lightStatus = Place(NewRect("LightStatusText", hud), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -142f), new Vector2(760f, 32f));
            refs.LightStatusText = AddText(lightStatus, "CAHAYA: TERANG  ·  deteksi musuh +30%", 18,
                new Color(0.88f, 0.88f, 0.92f), TextAnchor.MiddleLeft);
            AddOutline(refs.LightStatusText, new Color(0f, 0f, 0f, 0.9f));

            RectTransform hint = Place(NewRect("HintText", hud), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 150f), new Vector2(1500f, 110f));
            refs.HintText = AddText(hint, string.Empty, 26, Gold, TextAnchor.MiddleCenter);
            AddOutline(refs.HintText, new Color(0f, 0f, 0f, 0.95f));

            RectTransform controls = Place(NewRect("Controls", hud), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(26f, 24f), new Vector2(1100f, 60f));
            AddText(controls, "[WASD / Panah] Bergerak    [SPACE] Pancaran Cahaya Suci    [E] Lanjut Dialog    [ESC] Jeda", 20,
                new Color(Gold.r, Gold.g, Gold.b, 0.8f), TextAnchor.LowerLeft);
            AddOutline(controls.GetComponent<Text>(), new Color(0f, 0f, 0f, 0.9f));

            return refs;
        }

        private static GameObject CreateMainMenu(Transform canvas, Sprite panelSprite, Sprite buttonSprite,
            out Button startButton, out Button howToPlayButton, out Button settingsButton,
            out Button creditsButton, out Button quitButton, out Button shopButton, out Text walletText)
        {
            GameObject panel = CreateOverlay(canvas, "MainMenu_Panel", new Color(Midnight.r, Midnight.g, Midnight.b, 0.94f));

            Sprite gapuraBackdrop = ProjectConfigurator.GetSpriteByIndex(ProjectConfigurator.ArtRoot + "/Environment/Gapura_Menu.png", 0);
            Sprite beringinBackdrop = ProjectConfigurator.GetSpriteByIndex(ProjectConfigurator.ArtRoot + "/Environment/PohonBeringin_Besar.png", 0);
            Sprite penjorBackdrop = ProjectConfigurator.GetSpriteByIndex(ProjectConfigurator.ArtRoot + "/Environment/Penjor.png", 0);

            RectTransform backdrop = Stretch(NewRect("Backdrop", panel.transform));

            Image gateBackdrop = AddImage(
                Place(NewRect("GapuraBackdrop", backdrop), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 25f), new Vector2(900f, 750f)),
                gapuraBackdrop, new Color(1f, 1f, 1f, 0.26f), false);
            gateBackdrop.preserveAspect = true;

            Image treeBackdropLeft = AddImage(
                Place(NewRect("BeringinBackdrop_Kiri", backdrop), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-700f, -40f), new Vector2(420f, 540f)),
                beringinBackdrop, new Color(0.05f, 0.055f, 0.1f, 0.96f), false);
            treeBackdropLeft.preserveAspect = true;

            Image treeBackdropRight = AddImage(
                Place(NewRect("BeringinBackdrop_Kanan", backdrop), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(700f, -40f), new Vector2(420f, 540f)),
                beringinBackdrop, new Color(0.05f, 0.055f, 0.1f, 0.96f), false);
            treeBackdropRight.preserveAspect = true;

            AddImage(Place(NewRect("PenjorBackdrop_Kiri", backdrop), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-645f, -120f), new Vector2(150f, 600f)),
                penjorBackdrop, new Color(1f, 0.72f, 0.3f, 0.38f), false);

            AddImage(Place(NewRect("PenjorBackdrop_Kanan", backdrop), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(645f, -120f), new Vector2(150f, 600f)),
                penjorBackdrop, new Color(1f, 0.72f, 0.3f, 0.38f), false);

            RectTransform box = Place(NewRect("MenuBox", panel.transform), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0f), new Vector2(1120f, 720f));
            AddImage(box, panelSprite, new Color(0.09f, 0.09f, 0.17f, 0.88f), true);

            AddImage(Place(NewRect("Ornament_Atas", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 298f), new Vector2(760f, 2f)),
                null, new Color(Gold.r, Gold.g, Gold.b, 0.55f), false);

            AddImage(Place(NewRect("Ornament_Bawah", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 104f), new Vector2(760f, 2f)),
                null, new Color(Gold.r, Gold.g, Gold.b, 0.35f), false);

            RectTransform title = Place(NewRect("Title", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 230f), new Vector2(1000f, 120f));
            AddText(title, "LENTERA DIRAH", 86, Gold, TextAnchor.MiddleCenter);

            RectTransform subtitle = Place(NewRect("Subtitle", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 140f), new Vector2(1000f, 60f));
            AddText(subtitle, "Lontar Mpu Bharada", 40, new Color(0.86f, 0.86f, 0.95f), TextAnchor.MiddleCenter);

            RectTransform body = Place(NewRect("Body", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(900f, 150f));
            AddText(body,
                "Kabut wabah menyelimuti tiga wilayah. Jelajahi Desa Girah, Hutan Bambu Lemah Tulis, dan " +
                "Pelataran Setra Gandamayu; kumpulkan 3 Lontar Suci di tiap wilayah dan sucikan Altarnya.",
                24, new Color(0.88f, 0.85f, 0.8f), TextAnchor.MiddleCenter);

            RectTransform footnote = Place(NewRect("Footnote", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -330f), new Vector2(900f, 40f));
            AddText(footnote, "Rwa Bhineda — terang dan gelap saling menyeimbangkan", 20, new Color(0.64f, 0.784f, 1f), TextAnchor.MiddleCenter);

            RectTransform wallet = Place(NewRect("WalletText", panel.transform), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -30f), new Vector2(460f, 40f));
            walletText = AddText(wallet, "KEPENG: 50", 26, Gold, TextAnchor.MiddleRight);
            AddOutline(walletText, new Color(0f, 0f, 0f, 0.9f));

            startButton = CreateButton(box, "StartButton", "MULAI BERMAIN", buttonSprite, new Vector2(0f, -95f), new Vector2(480f, 84f));
            howToPlayButton = CreateButton(box, "HowToPlayButton", "CARA BERMAIN", buttonSprite, new Vector2(-387f, -188f), new Vector2(250f, 62f), 22);
            settingsButton = CreateButton(box, "SettingsButton", "PENGATURAN", buttonSprite, new Vector2(-129f, -188f), new Vector2(250f, 62f), 22);
            shopButton = CreateButton(box, "ShopOpenButton", "WARUNG", buttonSprite, new Vector2(129f, -188f), new Vector2(250f, 62f), 22);
            creditsButton = CreateButton(box, "CreditsButton", "KREDIT", buttonSprite, new Vector2(387f, -188f), new Vector2(250f, 62f), 22);
            quitButton = CreateButton(box, "QuitButton", "KELUAR", buttonSprite, new Vector2(0f, -260f), new Vector2(200f, 56f), 24);

            return panel;
        }

        private static GameObject CreateDifficultySelect(Transform canvas, Sprite panelSprite, Sprite buttonSprite,
            out Button[] startButtons, out Button backButton)
        {
            GameObject panel = CreateOverlay(canvas, "Difficulty_Panel", new Color(0.02f, 0.02f, 0.04f, 0.96f));

            RectTransform box = Place(NewRect("DifficultyBox", panel.transform), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1120f, 780f));
            AddImage(box, panelSprite, new Color(0.09f, 0.09f, 0.17f, 0.99f), true);

            RectTransform title = Place(NewRect("DifficultyTitle", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 330f), new Vector2(950f, 80f));
            AddText(title, "PILIH KESULITAN", 52, Gold, TextAnchor.MiddleCenter);

            RectTransform subtitle = Place(NewRect("DifficultySubtitle", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 262f), new Vector2(950f, 44f));
            AddText(subtitle, "Pilihan berlaku untuk ketiga level dan menentukan pengali skor.", 22,
                new Color(0.86f, 0.86f, 0.95f), TextAnchor.MiddleCenter);

            AddImage(Place(NewRect("DifficultyOrnament", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 228f), new Vector2(860f, 2f)),
                null, new Color(Gold.r, Gold.g, Gold.b, 0.55f), false);

            startButtons = new Button[3];
            string[] labels = { "MUDAH", "NORMAL", "SULIT" };
            string[] descriptions =
            {
                "Cahaya awet, musuh lambat. Pengali skor x1.0.",
                "Pengalaman sesuai GDD. Pengali skor x1.25.",
                "Cahaya cepat habis, musuh peka. Pengali skor x1.5."
            };
            string[] names = { "StartDifficulty_Mudah", "StartDifficulty_Normal", "StartDifficulty_Sulit" };

            for (int i = 0; i < 3; i++)
            {
                float y = 135f - i * 120f;
                startButtons[i] = CreateButton(box, names[i], labels[i], buttonSprite,
                    new Vector2(-270f, y), new Vector2(320f, 70f), 26);

                RectTransform description = Place(NewRect($"{labels[i]}_Description", box),
                    new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(70f, y), new Vector2(620f, 70f));
                AddText(description, descriptions[i], 20, new Color(0.88f, 0.86f, 0.82f), TextAnchor.MiddleLeft);
            }

            RectTransform note = Place(NewRect("DifficultyNote", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -205f), new Vector2(900f, 40f));
            AddText(note, "Kesulitan tidak dapat diubah di tengah permainan.", 18,
                new Color(0.64f, 0.784f, 1f), TextAnchor.MiddleCenter);

            backButton = CreateButton(box, "DifficultyBackButton", "KEMBALI", buttonSprite,
                new Vector2(0f, -300f), new Vector2(300f, 62f));

            return panel;
        }

        private static GameObject CreateHowToPlay(Transform canvas, Sprite panelSprite, Sprite buttonSprite, out Button closeButton)
        {
            GameObject panel = CreateOverlay(canvas, "HowToPlay_Panel", new Color(0.02f, 0.02f, 0.04f, 0.93f));

            RectTransform box = Place(NewRect("HowToPlayBox", panel.transform), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1150f, 900f));
            AddImage(box, panelSprite, new Color(0.09f, 0.09f, 0.17f, 0.985f), true);

            RectTransform title = Place(NewRect("HowToPlayTitle", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 390f), new Vector2(900f, 80f));
            AddText(title, "CARA BERMAIN", 52, Gold, TextAnchor.MiddleCenter);

            AddImage(Place(NewRect("HowToPlayOrnament", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 342f), new Vector2(820f, 2f)),
                null, new Color(Gold.r, Gold.g, Gold.b, 0.55f), false);

            RectTransform body = Place(NewRect("HowToPlayBody", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 5f), new Vector2(1020f, 660f));
            Text bodyText = AddText(body,
                "<b>TUJUAN</b>\n" +
                "Selesaikan tiga level: Desa Girah, Hutan Bambu Lemah Tulis, dan Pelataran Setra Gandamayu. " +
                "Di tiap level, kumpulkan 3 Lontar Suci lalu sentuh Altar Penyucian.\n\n" +
                "<b>KONTROL</b>\n" +
                "[WASD / Panah]  Bergerak 4 arah\n" +
                "[SPACE]  Holy Light Burst — membekukan Bayangan Wabah di sekitar selama 3 detik\n" +
                "[ESC]  Jeda, pengaturan, atau kembali\n" +
                "[E] atau klik tombol  — melanjutkan dialog\n\n" +
                "<b>ENERGI LENTERA</b>\n" +
                "Energi menyusut 2% per detik dan radius cahaya ikut mengecil. Ambil Minyak Obor untuk " +
                "menambah +35% energi. Bila energi habis, level berakhir.\n\n" +
                "<b>RWA BHINEDA</b>\n" +
                "Makin terang lentera, makin jauh Bayangan Wabah mendeteksimu (hingga +30%). Lentera redup " +
                "menyamarkan langkahmu (hingga -30%), tetapi pandangan ikut menyempit.\n\n" +
                "<b>BAYANGAN WABAH</b>\n" +
                "Hindari patrolinya. Burst memakai 15% energi (cooldown 4 detik, radius 3.5 unit). Tersentuh " +
                "musuh mengurangi 1 nyawa; kamu kebal 1 detik setelahnya.\n\n" +
                "<b>KESULITAN & SKOR</b>\n" +
                "Pilih Mudah/Normal/Sulit setelah MULAI BERMAIN. Skor level berasal dari waktu, nyawa, dan " +
                "sisa energi, dikali pengali kesulitan. Menang membuka level berikutnya.\n\n" +
                "<b>TIPS</b>\n" +
                "Amati pola patroli sebelum mengambil Lontar, dan atur terang lentera agar tidak mudah terdeteksi.",
                19, new Color(0.92f, 0.9f, 0.86f), TextAnchor.UpperLeft);
            bodyText.lineSpacing = 1.12f;

            closeButton = CreateButton(box, "HowToPlayCloseButton", "KEMBALI", buttonSprite, new Vector2(0f, -395f), new Vector2(300f, 62f));

            return panel;
        }

        private static GameObject CreatePause(Transform canvas, Sprite panelSprite, Sprite buttonSprite,
            out Button resumeButton, out Button settingsButton, out Button menuButton)
        {
            GameObject panel = CreateOverlay(canvas, "Pause_Panel", new Color(0.02f, 0.02f, 0.04f, 0.72f));

            RectTransform box = Place(NewRect("PauseBox", panel.transform), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(860f, 600f));
            AddImage(box, panelSprite, new Color(0.09f, 0.09f, 0.17f, 0.98f), true);

            RectTransform title = Place(NewRect("PauseTitle", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 220f), new Vector2(700f, 90f));
            AddText(title, "JEDA", 56, Gold, TextAnchor.MiddleCenter);

            RectTransform subtitle = Place(NewRect("PauseSubtitle", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 150f), new Vector2(700f, 40f));
            AddText(subtitle, "Cahaya lentera menanti di tengah kabut.", 22, new Color(0.86f, 0.86f, 0.95f), TextAnchor.MiddleCenter);

            resumeButton = CreateButton(box, "ResumeButton", "LANJUTKAN", buttonSprite, new Vector2(0f, 55f), new Vector2(380f, 70f));
            settingsButton = CreateButton(box, "PauseSettingsButton", "PENGATURAN", buttonSprite, new Vector2(0f, -40f), new Vector2(380f, 62f), 24);
            menuButton = CreateButton(box, "PauseMenuButton", "KE MENU UTAMA", buttonSprite, new Vector2(0f, -130f), new Vector2(380f, 62f), 24);

            RectTransform hint = Place(NewRect("PauseHint", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -230f), new Vector2(700f, 36f));
            AddText(hint, "ESC untuk melanjutkan", 18, new Color(0.64f, 0.784f, 1f), TextAnchor.MiddleCenter);

            return panel;
        }

        private static GameObject CreateSettings(Transform canvas, Sprite panelSprite, Sprite buttonSprite,
            out Button closeButton, out Slider bgmSlider, out Slider sfxSlider,
            out Text bgmValueText, out Text sfxValueText,
            out Button fullscreenButton, out Text fullscreenLabel)
        {
            GameObject panel = CreateOverlay(canvas, "Settings_Panel", new Color(0.02f, 0.02f, 0.04f, 0.94f));

            RectTransform box = Place(NewRect("SettingsBox", panel.transform), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1120f, 900f));
            AddImage(box, panelSprite, new Color(0.09f, 0.09f, 0.17f, 0.99f), true);

            RectTransform title = Place(NewRect("SettingsTitle", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 380f), new Vector2(900f, 80f));
            AddText(title, "PENGATURAN", 50, Gold, TextAnchor.MiddleCenter);

            AddImage(Place(NewRect("SettingsOrnament", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 332f), new Vector2(860f, 2f)),
                null, new Color(Gold.r, Gold.g, Gold.b, 0.55f), false);

            RectTransform musicLabel = Place(NewRect("MusicLabel", box), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(-470f, 285f), new Vector2(640f, 36f));
            AddText(musicLabel, "MUSIK LATAR (GAMELAN)", 24, new Color(0.92f, 0.9f, 0.86f), TextAnchor.MiddleLeft);

            RectTransform musicValue = Place(NewRect("MusicValue", box), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(470f, 285f), new Vector2(120f, 36f));
            bgmValueText = AddText(musicValue, "35%", 24, Gold, TextAnchor.MiddleRight);

            bgmSlider = CreateVolumeSlider(box, "BgmSlider", panelSprite, new Vector2(0f, 235f), 900f);

            RectTransform sfxLabel = Place(NewRect("SfxLabel", box), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(-470f, 165f), new Vector2(640f, 36f));
            AddText(sfxLabel, "EFEK SUARA", 24, new Color(0.92f, 0.9f, 0.86f), TextAnchor.MiddleLeft);

            RectTransform sfxValue = Place(NewRect("SfxValue", box), new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(470f, 165f), new Vector2(120f, 36f));
            sfxValueText = AddText(sfxValue, "85%", 24, Gold, TextAnchor.MiddleRight);

            sfxSlider = CreateVolumeSlider(box, "SfxSlider", panelSprite, new Vector2(0f, 115f), 900f);

            fullscreenButton = CreateButton(box, "FullscreenButton", "LAYAR PENUH: NONAKTIF", buttonSprite, new Vector2(0f, -20f), new Vector2(480f, 60f), 22);
            fullscreenLabel = fullscreenButton.GetComponentInChildren<Text>();

            RectTransform note = Place(NewRect("SettingsNote", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -100f), new Vector2(940f, 40f));
            AddText(note, "Kesulitan dipilih saat memulai permainan baru.", 18,
                new Color(0.64f, 0.784f, 1f), TextAnchor.MiddleCenter);

            RectTransform saveNote = Place(NewRect("SettingsSaveNote", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -145f), new Vector2(940f, 40f));
            AddText(saveNote, "Perubahan tersimpan otomatis.", 18,
                new Color(0.64f, 0.784f, 1f), TextAnchor.MiddleCenter);

            closeButton = CreateButton(box, "SettingsCloseButton", "KEMBALI", buttonSprite, new Vector2(0f, -260f), new Vector2(300f, 62f));

            return panel;
        }

        private static GameObject CreateCredits(Transform canvas, Sprite panelSprite, Sprite buttonSprite, out Button closeButton)
        {
            GameObject panel = CreateOverlay(canvas, "Credits_Panel", new Color(0.02f, 0.02f, 0.04f, 0.95f));

            RectTransform box = Place(NewRect("CreditsBox", panel.transform), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1100f, 840f));
            AddImage(box, panelSprite, new Color(0.09f, 0.09f, 0.17f, 0.99f), true);

            RectTransform title = Place(NewRect("CreditsTitle", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 355f), new Vector2(900f, 80f));
            AddText(title, "KREDIT", 50, Gold, TextAnchor.MiddleCenter);

            AddImage(Place(NewRect("CreditsOrnament", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 307f), new Vector2(860f, 2f)),
                null, new Color(Gold.r, Gold.g, Gold.b, 0.55f), false);

            RectTransform body = Place(NewRect("CreditsBody", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -10f), new Vector2(980f, 590f));
            Text bodyText = AddText(body,
                "LENTERA DIRAH: LONTAR MPU BHARADA\n\n" +
                "<b>Desain game, pemrograman, dan perakitan aset</b>\n" +
                "Muhammad Sufyan — 230030309\n\n" +
                "Mata kuliah Pengembangan Permainan Digital\n" +
                "ITB STIKOM Bali · 2026\n\n" +
                "<b>ASET & LISENSI</b>\n" +
                "Ninja Adventure Asset Pack — Pixel-Boy & AAA (CC0 1.0)\n" +
                "Gendér Wayang (1928), Gamelan Gender Wayang Bali — Public Domain, Wikimedia Commons\n" +
                "Aset lingkungan Bali & restyle Bahula — dibuat untuk proyek ini (CC0 1.0)\n" +
                "Universal Render Pipeline 2D Lights — Unity Technologies\n\n" +
                "Terima kasih telah menjaga cahaya Desa Girah.",
                20, new Color(0.92f, 0.9f, 0.86f), TextAnchor.UpperCenter);
            bodyText.lineSpacing = 1.16f;

            closeButton = CreateButton(box, "CreditsCloseButton", "KEMBALI", buttonSprite, new Vector2(0f, -355f), new Vector2(300f, 62f));

            return panel;
        }

        private static GameObject CreateShop(Transform canvas, Sprite panelSprite, Sprite buttonSprite,
            out Text balanceText, out Text noteText, out Button closeButton,
            out Button[] buyButtons, out Text[] ownedTexts)
        {
            GameObject panel = CreateOverlay(canvas, "Shop_Panel", new Color(0.02f, 0.02f, 0.04f, 0.96f));

            RectTransform box = Place(NewRect("ShopBox", panel.transform), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1240f, 880f));
            AddImage(box, panelSprite, new Color(0.09f, 0.09f, 0.17f, 0.995f), true);

            RectTransform title = Place(NewRect("ShopTitle", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 372f), new Vector2(1000f, 70f));
            AddText(title, "WARUNG MPU BHARADA", 48, Gold, TextAnchor.MiddleCenter);

            AddImage(Place(NewRect("ShopOrnament", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 332f), new Vector2(1000f, 2f)),
                null, new Color(Gold.r, Gold.g, Gold.b, 0.55f), false);

            RectTransform balance = Place(NewRect("ShopBalanceText", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 296f), new Vector2(1000f, 40f));
            balanceText = AddText(balance, "KEPENG: 50", 26, new Color(1f, 0.86f, 0.45f), TextAnchor.MiddleCenter);

            buyButtons = new Button[ShopCatalog.Items.Length];
            ownedTexts = new Text[ShopCatalog.Items.Length];

            for (int i = 0; i < ShopCatalog.Items.Length; i++)
            {
                ShopItemDefinition item = ShopCatalog.Items[i];
                float y = 205f - i * 100f;

                RectTransform itemName = Place(NewRect($"ShopItem_{item.EventId}_Name", box), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 0.5f), new Vector2(-570f, y + 16f), new Vector2(460f, 34f));
                AddText(itemName, item.Name, 26, Gold, TextAnchor.MiddleLeft);

                RectTransform description = Place(NewRect($"ShopItem_{item.EventId}_Desc", box), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 0.5f), new Vector2(-570f, y - 18f), new Vector2(720f, 30f));
                AddText(description, item.Description, 17, new Color(0.78f, 0.76f, 0.72f), TextAnchor.MiddleLeft);

                RectTransform owned = Place(NewRect($"ShopOwned_{item.EventId}", box), new Vector2(0.5f, 0.5f),
                    new Vector2(1f, 0.5f), new Vector2(380f, y), new Vector2(250f, 34f));
                ownedTexts[i] = AddText(owned, $"{item.Price} KEPENG", 22, new Color(0.92f, 0.9f, 0.86f), TextAnchor.MiddleRight);

                buyButtons[i] = CreateButton(box, $"ShopBuy_{item.EventId}", "BELI", buttonSprite,
                    new Vector2(500f, y), new Vector2(160f, 54f), 22);
            }

            RectTransform note = Place(NewRect("ShopNoteText", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -332f), new Vector2(1100f, 30f));
            noteText = AddText(note, string.Empty, 18, new Color(0.64f, 0.784f, 1f), TextAnchor.MiddleCenter);

            closeButton = CreateButton(box, "ShopCloseButton", "KEMBALI", buttonSprite,
                new Vector2(0f, -388f), new Vector2(300f, 62f));

            return panel;
        }

        private static GameObject CreateDailyReward(Transform canvas, Sprite panelSprite, Sprite buttonSprite,
            out Text headingText, out Text rewardText, out Text streakText, out Text messageText,
            out Button claimButton, out Button closeButton)
        {
            GameObject panel = CreateOverlay(canvas, "Daily_Panel", new Color(0.02f, 0.02f, 0.04f, 0.97f));

            RectTransform box = Place(NewRect("DailyBox", panel.transform), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(980f, 720f));
            AddImage(box, panelSprite, new Color(0.09f, 0.09f, 0.17f, 0.995f), true);

            RectTransform title = Place(NewRect("DailyTitle", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 306f), new Vector2(900f, 70f));
            AddText(title, "PUJA HARIAN", 46, Gold, TextAnchor.MiddleCenter);

            AddImage(Place(NewRect("DailyOrnament", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 266f), new Vector2(860f, 2f)),
                null, new Color(Gold.r, Gold.g, Gold.b, 0.55f), false);

            RectTransform heading = Place(NewRect("DailyHeadingText", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 222f), new Vector2(900f, 40f));
            headingText = AddText(heading, "HARI KE-1 — UMANIS", 28, new Color(0.92f, 0.9f, 0.86f), TextAnchor.MiddleCenter);

            RectTransform reward = Place(NewRect("DailyRewardText", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 160f), new Vector2(900f, 56f));
            rewardText = AddText(reward, "30 KEPENG", 40, new Color(1f, 0.86f, 0.45f), TextAnchor.MiddleCenter);

            RectTransform streak = Place(NewRect("DailyStreakText", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 110f), new Vector2(900f, 30f));
            streakText = AddText(streak, "Rentetan login: 1 hari", 20, new Color(0.64f, 0.784f, 1f), TextAnchor.MiddleCenter);

            System.Text.StringBuilder schedule = new System.Text.StringBuilder();

            for (int day = 1; day <= DailyRewardService.CycleLength; day++)
            {
                schedule.Append($"Hari {day} {DailyRewardService.CycleName(day)}: {DailyRewardService.Build(day, day).Label}");

                if (day < DailyRewardService.CycleLength)
                {
                    schedule.Append('\n');
                }
            }

            RectTransform cycle = Place(NewRect("DailyCycleText", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(860f, 150f));
            Text cycleText = AddText(cycle, schedule.ToString(), 17, new Color(0.78f, 0.76f, 0.72f), TextAnchor.UpperCenter);
            cycleText.lineSpacing = 1.1f;

            RectTransform message = Place(NewRect("DailyMessageText", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -72f), new Vector2(900f, 36f));
            messageText = AddText(message, string.Empty, 22, new Color(0.392f, 0.784f, 1f), TextAnchor.MiddleCenter);

            claimButton = CreateButton(box, "DailyClaimButton", "KLAIM HADIAH", buttonSprite,
                new Vector2(0f, -140f), new Vector2(360f, 66f), 26);
            closeButton = CreateButton(box, "DailyCloseButton", "NANTI", buttonSprite,
                new Vector2(0f, -230f), new Vector2(260f, 56f), 22);

            return panel;
        }

        private static GameObject CreateVictoryScreen(Transform canvas, Sprite panelSprite, Sprite buttonSprite,
            out Text headingText, out Text bodyText, out Text rankText, out Text levelScoreText,
            out Text totalText, out Text bestText, out Button actionButton, out Button menuButton,
            out Button shopButton)
        {
            GameObject panel = CreateOverlay(canvas, "Victory_Panel", new Color(0.03f, 0.03f, 0.06f, 0.9f));

            RectTransform box = Place(NewRect("Box", panel.transform), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1100f, 880f));
            AddImage(box, panelSprite, new Color(0.09f, 0.09f, 0.17f, 0.97f), true);

            RectTransform title = Place(NewRect("Heading", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 350f), new Vector2(1000f, 80f));
            headingText = AddText(title, "LEVEL 1 SELESAI", 50, Gold, TextAnchor.MiddleCenter);

            AddImage(Place(NewRect("Ornament", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 305f), new Vector2(860f, 2f)),
                null, new Color(Gold.r, Gold.g, Gold.b, 0.55f), false);

            RectTransform body = Place(NewRect("Body", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 220f), new Vector2(960f, 140f));
            bodyText = AddText(body, string.Empty, 22, new Color(0.9f, 0.88f, 0.84f), TextAnchor.MiddleCenter);

            RectTransform rank = Place(NewRect("Rank", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 110f), new Vector2(900f, 60f));
            rankText = AddText(rank, string.Empty, 38, Gold, TextAnchor.MiddleCenter);

            RectTransform levelScore = Place(NewRect("LevelScore", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 40f), new Vector2(900f, 40f));
            levelScoreText = AddText(levelScore, string.Empty, 24, new Color(0.92f, 0.9f, 0.86f), TextAnchor.MiddleCenter);

            RectTransform total = Place(NewRect("TotalScore", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -10f), new Vector2(900f, 40f));
            totalText = AddText(total, string.Empty, 24, new Color(0.92f, 0.9f, 0.86f), TextAnchor.MiddleCenter);

            RectTransform best = Place(NewRect("Best", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -60f), new Vector2(900f, 36f));
            bestText = AddText(best, string.Empty, 20, new Color(0.392f, 0.784f, 1f), TextAnchor.MiddleCenter);

            actionButton = CreateButton(box, "ActionButton", "LEVEL BERIKUTNYA", buttonSprite,
                new Vector2(0f, -170f), new Vector2(440f, 72f), 24);
            shopButton = CreateButton(box, "VictoryShopButton", "WARUNG", buttonSprite,
                new Vector2(-175f, -265f), new Vector2(300f, 56f), 22);
            menuButton = CreateButton(box, "MenuButton", "MENU UTAMA", buttonSprite,
                new Vector2(175f, -265f), new Vector2(300f, 56f), 22);

            return panel;
        }

        private static GameObject CreateGameOverScreen(Transform canvas, Sprite panelSprite, Sprite buttonSprite,
            out Text bodyText, out Text scoreText, out Button actionButton, out Button menuButton,
            out Button tirtaButton)
        {
            GameObject panel = CreateOverlay(canvas, "GameOver_Panel", new Color(0.03f, 0.03f, 0.06f, 0.9f));

            RectTransform box = Place(NewRect("Box", panel.transform), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1000f, 720f));
            AddImage(box, panelSprite, new Color(0.09f, 0.09f, 0.17f, 0.97f), true);

            RectTransform title = Place(NewRect("Heading", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 260f), new Vector2(900f, 90f));
            AddText(title, "KEGELAPAN MENYELIMUTI", 50, new Color(0.85f, 0.35f, 0.42f), TextAnchor.MiddleCenter);

            RectTransform body = Place(NewRect("Body", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 145f), new Vector2(900f, 140f));
            bodyText = AddText(body, string.Empty, 24, new Color(0.9f, 0.88f, 0.84f), TextAnchor.MiddleCenter);

            RectTransform score = Place(NewRect("Score", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 50f), new Vector2(900f, 44f));
            scoreText = AddText(score, string.Empty, 26, Gold, TextAnchor.MiddleCenter);

            RectTransform note = Place(NewRect("Note", box), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -5f), new Vector2(900f, 36f));
            AddText(note, "Skor level ini tidak dihitung. Coba lagi untuk melanjutkan.", 18,
                new Color(0.78f, 0.76f, 0.72f), TextAnchor.MiddleCenter);

            tirtaButton = CreateButton(box, "GameOverTirtaButton", "GUNAKAN TIRTA AMERTA", buttonSprite,
                new Vector2(0f, -58f), new Vector2(460f, 58f), 22);
            actionButton = CreateButton(box, "ActionButton", "COBA LAGI", buttonSprite,
                new Vector2(0f, -138f), new Vector2(380f, 64f), 24);
            menuButton = CreateButton(box, "MenuButton", "MENU UTAMA", buttonSprite,
                new Vector2(0f, -218f), new Vector2(360f, 54f), 22);

            return panel;
        }

        private static Slider CreateVolumeSlider(Transform parent, string name, Sprite sprite, Vector2 position, float width)
        {
            DefaultControls.Resources resources = new DefaultControls.Resources
            {
                standard = sprite,
                background = sprite
            };

            GameObject sliderObject = DefaultControls.CreateSlider(resources);
            sliderObject.name = name;

            RectTransform rect = (RectTransform)sliderObject.transform;
            rect.SetParent(parent, false);
            Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(width, 28f));

            Slider slider = sliderObject.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.transition = Selectable.Transition.None;

            Transform background = sliderObject.transform.Find("Background");

            if (background != null)
            {
                Image backgroundImage = background.GetComponent<Image>();
                backgroundImage.color = new Color(0.16f, 0.16f, 0.24f, 0.95f);
            }

            Transform fill = sliderObject.transform.Find("Fill Area/Fill");

            if (fill != null)
            {
                Image fillImage = fill.GetComponent<Image>();
                fillImage.color = Gold;
            }

            Transform handle = sliderObject.transform.Find("Handle Slide Area/Handle");

            if (handle != null)
            {
                Image handleImage = handle.GetComponent<Image>();
                handleImage.sprite = null;
                handleImage.color = Gold;
                slider.targetGraphic = handleImage;
            }

            return slider;
        }

        private static GameObject CreateDialog(Transform canvas, Sprite frameSprite, Sprite buttonSprite, Sprite portrait, out Text dialogText, out Button dialogButton)
        {
            GameObject panel = CreateOverlay(canvas, "Dialog_Panel", new Color(0.03f, 0.03f, 0.06f, 0.55f));

            RectTransform frame = NewRect("DialogFrame", panel.transform);
            frame.anchorMin = new Vector2(0f, 0f);
            frame.anchorMax = new Vector2(1f, 0f);
            frame.pivot = new Vector2(0.5f, 0f);
            frame.offsetMin = new Vector2(90f, 50f);
            frame.offsetMax = new Vector2(-90f, 360f);
            AddImage(frame, frameSprite, new Color(0.1f, 0.09f, 0.16f, 0.98f), true);

            RectTransform portraitRect = Place(NewRect("MpuBharada_Portrait", frame), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(28f, 0f), new Vector2(210f, 210f));
            Image portraitImage = AddImage(portraitRect, portrait, Color.white, false);
            portraitImage.preserveAspect = true;

            RectTransform name = Place(NewRect("SpeakerName", frame), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(262f, -24f), new Vector2(700f, 46f));
            AddText(name, "MPU BHARADA", 30, Gold, TextAnchor.MiddleLeft);

            RectTransform body = Place(NewRect("DialogText", frame), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(262f, -74f), new Vector2(1420f, 190f));
            dialogText = AddText(body, string.Empty, 24, new Color(0.94f, 0.92f, 0.88f), TextAnchor.UpperLeft);

            dialogButton = CreateButton(frame, "DialogButton", "MENGERTI (E)", buttonSprite, new Vector2(-190f, 52f), new Vector2(320f, 62f));
            RectTransform buttonRect = dialogButton.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(1f, 0f);
            buttonRect.anchorMax = new Vector2(1f, 0f);
            buttonRect.pivot = new Vector2(1f, 0f);
            buttonRect.anchoredPosition = new Vector2(-30f, 22f);

            return panel;
        }

        private static Button CreateButton(Transform parent, string name, string label, Sprite sprite, Vector2 position, Vector2 size, int fontSize = 28)
        {
            RectTransform rect = Place(NewRect(name, parent), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
            Image image = AddImage(rect, sprite, Gold, true);
            image.raycastTarget = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.94f, 0.8f, 1f);
            colors.pressedColor = new Color(0.82f, 0.68f, 0.45f, 1f);
            colors.selectedColor = new Color(1f, 0.94f, 0.8f, 1f);
            button.colors = colors;

            RectTransform labelRect = Stretch(NewRect("Label", rect));
            Text labelText = AddText(labelRect, label, fontSize, new Color(0.07f, 0.07f, 0.14f), TextAnchor.MiddleCenter);
            labelText.fontStyle = FontStyle.Bold;

            return button;
        }

        private static GameObject CreateOverlay(Transform canvas, string name, Color color)
        {
            RectTransform rect = Stretch(NewRect(name, canvas));
            Image image = AddImage(rect, null, color, false);
            image.raycastTarget = true;
            return rect.gameObject;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)gameObject.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image AddImage(RectTransform rect, Sprite sprite, Color color, bool sliced)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;

            if (sliced && sprite != null && sprite.border != Vector4.zero)
            {
                image.type = Image.Type.Sliced;
            }

            return image;
        }

        private static Text AddText(RectTransform rect, string content, int size, Color color, TextAnchor anchor)
        {
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = uiFont;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void AddOutline(Text text, Color color)
        {
            Outline outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        private static Font LoadFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (font == null)
            {
                font = AssetDatabase.LoadAssetAtPath<Font>(ProjectConfigurator.ArtRoot + "/UI/NormalFont.ttf");
            }

            if (font == null)
            {
                font = Font.CreateDynamicFontFromOSFont("Arial", 24);
            }

            return font;
        }

        private static void SavePrefabCopy(GameObject source, string prefabName)
        {
            string path = ProjectConfigurator.ProjectRoot + "/Prefabs/" + prefabName + ".prefab";
            ProjectConfigurator.EnsureFolder(ProjectConfigurator.ProjectRoot + "/Prefabs");

            if (savedPrefabs.Contains(prefabName))
            {
                return;
            }

            try
            {
                PrefabUtility.SaveAsPrefabAsset(source, path);
                savedPrefabs.Add(prefabName);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[LenteraDirah] Gagal membuat prefab {prefabName}: {exception.Message}");
            }
        }

        private static void Bind(UnityEngine.Object target, string fieldName, UnityEngine.Object value, bool required = true)
        {
            if (target == null)
            {
                return;
            }

            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);

            if (property == null)
            {
                if (required)
                {
                    Debug.LogError($"[LenteraDirah] Field '{fieldName}' tidak ditemukan pada {target.GetType().Name}.");
                }

                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (required && value == null)
            {
                Debug.LogWarning($"[LenteraDirah] Referensi '{fieldName}' pada {target.GetType().Name} bernilai kosong.");
            }
        }

        private static void BindArray(UnityEngine.Object target, string fieldName, UnityEngine.Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);

            if (property == null || !property.isArray)
            {
                Debug.LogError($"[LenteraDirah] Array field '{fieldName}' tidak ditemukan pada {target.GetType().Name}.");
                return;
            }

            property.arraySize = values.Length;

            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindString(UnityEngine.Object target, string fieldName, string value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);

            if (property == null)
            {
                Debug.LogError($"[LenteraDirah] Field '{fieldName}' tidak ditemukan pada {target.GetType().Name}.");
                return;
            }

            property.stringValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindInt(UnityEngine.Object target, string fieldName, int value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);

            if (property == null)
            {
                Debug.LogError($"[LenteraDirah] Field '{fieldName}' tidak ditemukan pada {target.GetType().Name}.");
                return;
            }

            property.intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindEnum(UnityEngine.Object target, string fieldName, int enumIndex)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);

            if (property == null)
            {
                Debug.LogError($"[LenteraDirah] Field '{fieldName}' tidak ditemukan pada {target.GetType().Name}.");
                return;
            }

            property.enumValueIndex = enumIndex;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BindLayerMask(UnityEngine.Object target, string fieldName, LayerMask mask)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);

            if (property == null)
            {
                Debug.LogError($"[LenteraDirah] Field '{fieldName}' tidak ditemukan pada {target.GetType().Name}.");
                return;
            }

            property.intValue = mask.value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void BuildMacApp()
        {
            if (!File.Exists(ProjectConfigurator.ScenePath))
            {
                BuildPrototypeScene();
            }

            string buildDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/macOS"));
            Directory.CreateDirectory(buildDirectory);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectConfigurator.ScenePath },
                locationPathName = Path.Combine(buildDirectory, "LenteraDirah.app"),
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[LenteraDirah] Build macOS berhasil: {options.locationPathName} ({report.summary.totalSize / (1024 * 1024)} MB)");
            }
            else
            {
                Debug.LogError($"[LenteraDirah] Build macOS gagal: {report.summary.result}. Cek Build Settings atau lisensi Unity.");
            }
        }

        public static void BuildWindowsApp()
        {
            if (!File.Exists(ProjectConfigurator.ScenePath))
            {
                BuildPrototypeScene();
            }

            UnityEditor.WindowsStandalone.UserBuildSettings.architecture = UnityEditor.Build.OSArchitecture.x64;

            string buildDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Windows"));
            Directory.CreateDirectory(buildDirectory);

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectConfigurator.ScenePath },
                locationPathName = Path.Combine(buildDirectory, "LenteraDirah.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[LenteraDirah] Build Windows berhasil: {options.locationPathName} ({report.summary.totalSize / (1024 * 1024)} MB)");
            }
            else
            {
                Debug.LogError($"[LenteraDirah] Build Windows gagal: {report.summary.result}. Pastikan modul 'Windows Build Support (Mono)' terpasang.");
            }
        }
    }
}
