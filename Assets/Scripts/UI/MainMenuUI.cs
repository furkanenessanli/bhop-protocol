using System.Collections.Generic;
using UnityEngine;
using BhopGame.Core;
using BhopGame.Data;
using BhopGame.Shop;
using BhopGame.Player;
using BhopGame.Maps;
using BhopGame.Weapons;
using BhopGame.Utils;
using BhopGame.Online;

namespace BhopGame.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        public static MainMenuUI Instance { get; private set; }

        public enum MenuTab
        {
            MapSelect,
            Records,
            Store,
            Inventory,
            Unboxing,
            Settings
        }

        public bool IsMenuOpen { get; private set; } = true;
        public MenuTab CurrentTab { get; private set; } = MenuTab.MapSelect;

        private GUIStyle panelStyle;
        private GUIStyle buttonStyle;
        private GUIStyle activeTabStyle;
        private GUIStyle headerStyle;
        private GUIStyle labelStyle;
        private GUIStyle goldStyle;

        private Vector2 storeScrollPos = Vector2.zero;
        private Vector2 inventoryScrollPos = Vector2.zero;
        private Vector2 settingsScrollPos = Vector2.zero;
        private Vector2 mapScrollPos = Vector2.zero;
        private Vector2 recordsScrollPos = Vector2.zero;
        private ItemCategory? storeCategoryFilter;
        private ItemCategory? inventoryCategoryFilter;
        private bool showGlobalScores = true;
        private string globalSelectedMapId = "bhop_aztec_classic";
        private string globalNameInput = "";
        private bool globalNameInputInitialized;
        private string storeStatusText = "";
        private float storeStatusUntil;

        private List<CSItemInfo> currentReelItems;
        private float currentReelProgress = 0f;
        private CSItemInfo wonItem;
        private bool showWinPopup = false;
        private float settingsSavedFeedbackUntil;

        private static Texture2D texKnifeIcon;
        private static Texture2D texGloveIcon;
        private static Texture2D texWeaponIcon;

        private void Awake()
        {
            Instance = this;
            GenerateIconTextures();
        }

        private static void GenerateIconTextures()
        {
            if (texKnifeIcon != null) return;

            texKnifeIcon = CreateIconTexture(ItemCategory.Knife);
            texGloveIcon = CreateIconTexture(ItemCategory.Glove);
            texWeaponIcon = CreateIconTexture(ItemCategory.Weapon);
        }

        private static Texture2D CreateIconTexture(ItemCategory category)
        {
            int w = 64, h = 64;
            Texture2D tex = new Texture2D(w, h);
            Color darkBG = new Color(0.12f, 0.16f, 0.12f, 0.95f);
            Color iconColor = new Color(0.85f, 0.9f, 0.85f, 0.9f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    tex.SetPixel(x, y, darkBG);
                }
            }

            if (category == ItemCategory.Knife)
            {
                for (int i = 10; i < 50; i++)
                {
                    for (int t = -3; t <= 3; t++)
                    {
                        int px = i + t;
                        int py = i;
                        if (px >= 0 && px < w && py >= 0 && py < h) tex.SetPixel(px, py, iconColor);
                    }
                }
            }
            else if (category == ItemCategory.Glove)
            {
                for (int y = 18; y < 46; y++)
                {
                    for (int x = 18; x < 46; x++)
                    {
                        tex.SetPixel(x, y, iconColor);
                    }
                }
            }
            else
            {
                for (int y = 26; y < 38; y++)
                {
                    for (int x = 10; x < 54; x++)
                    {
                        tex.SetPixel(x, y, iconColor);
                    }
                }
            }

            tex.Apply(false, true);
            return tex;
        }

        private void Start()
        {
            if (CaseOpener.Instance != null)
            {
                CaseOpener.Instance.OnSpinStarted += HandleSpinStarted;
                CaseOpener.Instance.OnSpinProgress += HandleSpinProgress;
                CaseOpener.Instance.OnSpinCompleted += HandleSpinCompleted;
            }

            LoadSavedSettings();
            SetMenuState(true);
        }

        private void OnDestroy()
        {
            if (CaseOpener.Instance != null)
            {
                CaseOpener.Instance.OnSpinStarted -= HandleSpinStarted;
                CaseOpener.Instance.OnSpinProgress -= HandleSpinProgress;
                CaseOpener.Instance.OnSpinCompleted -= HandleSpinCompleted;
            }
        }

        private void OnApplicationQuit()
        {
            SaveSettings();
        }

        private void Update()
        {
            if (CaseOpener.Instance != null && CaseOpener.Instance.IsSpinning) return;

            if (BhopInput.GetEscapeDown())
            {
                SetMenuState(!IsMenuOpen);
            }
        }

        public void SetMenuState(bool isOpen)
        {
            if (!isOpen) SaveSettings();
            IsMenuOpen = isOpen;

            if (PlayerCamera.Instance != null)
            {
                PlayerCamera.Instance.SetMouseLock(!isOpen);
            }

            if (HUDController.Instance != null)
            {
                HUDController.Instance.ShowHUD = !isOpen;
            }
        }

        private void OnGUI()
        {
            if (!IsMenuOpen) return;

            InitStyles();

            GUI.Box(new Rect(0, 0, Screen.width, Screen.height), "", panelStyle);

            float width = Mathf.Min(1160f, Screen.width - 36f);
            float height = Mathf.Min(740f, Screen.height - 36f);
            Rect mainRect = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
            GUI.Box(mainRect, "", panelStyle);

            GUILayout.BeginArea(mainRect);
            GUILayout.BeginVertical();

            DrawHeaderBar();
            DrawNavigationTabs();

            GUILayout.Space(10);

            switch (CurrentTab)
            {
                case MenuTab.MapSelect:
                    DrawMapSelectTab();
                    break;
                case MenuTab.Records:
                    DrawRecordsTab();
                    break;
                case MenuTab.Store:
                    DrawStoreTab();
                    break;
                case MenuTab.Inventory:
                    DrawInventoryTab();
                    break;
                case MenuTab.Unboxing:
                    DrawUnboxingTab();
                    break;
                case MenuTab.Settings:
                    DrawSettingsTab();
                    break;
            }

            GUILayout.EndVertical();
            GUILayout.EndArea();

            if (showWinPopup)
            {
                DrawWinPopup();
            }
        }

        public void OpenRecords()
        {
            CurrentTab = MenuTab.Records;
            recordsScrollPos = Vector2.zero;
            if (GameManager.Instance != null &&
                !string.IsNullOrEmpty(GameManager.Instance.LastCompletedMapId))
            {
                globalSelectedMapId = GameManager.Instance.LastCompletedMapId;
            }
            if (showGlobalScores)
                GlobalLeaderboardManager.Instance?.RefreshScores(globalSelectedMapId);
        }

        private void InitStyles()
        {
            if (panelStyle == null)
            {
                panelStyle = new GUIStyle(GUI.skin.box);
                panelStyle.normal.background = CS16UITheme.CreateSolidTexture(CS16UITheme.ColorDarkGreenBG);
            }

            if (buttonStyle == null)
            {
                buttonStyle = CS16UITheme.GetButtonStyle();
            }

            if (activeTabStyle == null)
            {
                activeTabStyle = new GUIStyle(buttonStyle);
                activeTabStyle.normal.background = CS16UITheme.CreateSolidTexture(CS16UITheme.ColorBorderGreen);
                activeTabStyle.normal.textColor = CS16UITheme.ColorBrightNeonGreen;
            }

            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(GUI.skin.label);
                headerStyle.normal.textColor = CS16UITheme.ColorBrightNeonGreen;
                headerStyle.fontSize = 18;
                headerStyle.fontStyle = FontStyle.Bold;
            }

            if (labelStyle == null)
            {
                labelStyle = new GUIStyle(GUI.skin.label);
                labelStyle.normal.textColor = CS16UITheme.ColorTextLightGreen;
                labelStyle.fontSize = 13;
            }

            if (goldStyle == null)
            {
                goldStyle = new GUIStyle(GUI.skin.label);
                goldStyle.normal.textColor = CS16UITheme.ColorHudYellow;
                goldStyle.fontSize = 15;
                goldStyle.fontStyle = FontStyle.Bold;
            }
        }

        private void DrawHeaderBar()
        {
            GUILayout.BeginHorizontal(GUI.skin.box);
            GUILayout.Label("BHOP PROTOCOL  |  COMPETITIVE BUNNY HOP", headerStyle);
            GUILayout.FlexibleSpace();

            int coins = PlayerDataManager.Instance != null ? PlayerDataManager.Instance.SaveData.coins : 0;
            GUILayout.Label(string.Format("Coins: $ {0:N0}", coins), goldStyle);
            GUILayout.Space(15);

            if (GUILayout.Button("RESUME GAME", buttonStyle, GUILayout.Width(130), GUILayout.Height(30)))
            {
                if (CaseOpener.Instance == null || !CaseOpener.Instance.IsSpinning)
                {
                    SetMenuState(false);
                }
            }
            GUILayout.EndHorizontal();
        }

        private void DrawNavigationTabs()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("MAP SELECT", CurrentTab == MenuTab.MapSelect ? activeTabStyle : buttonStyle, GUILayout.Height(35)))
            {
                CurrentTab = MenuTab.MapSelect;
            }
            if (GUILayout.Button("HIGH SCORES", CurrentTab == MenuTab.Records ? activeTabStyle : buttonStyle, GUILayout.Height(35)))
            {
                CurrentTab = MenuTab.Records;
                if (showGlobalScores)
                    GlobalLeaderboardManager.Instance?.RefreshScores(globalSelectedMapId);
            }
            if (GUILayout.Button("STORE & CASES", CurrentTab == MenuTab.Store ? activeTabStyle : buttonStyle, GUILayout.Height(35)))
            {
                CurrentTab = MenuTab.Store;
            }
            if (GUILayout.Button("INVENTORY", CurrentTab == MenuTab.Inventory ? activeTabStyle : buttonStyle, GUILayout.Height(35)))
            {
                CurrentTab = MenuTab.Inventory;
            }
            if (GUILayout.Button("UNBOXING", CurrentTab == MenuTab.Unboxing ? activeTabStyle : buttonStyle, GUILayout.Height(35)))
            {
                CurrentTab = MenuTab.Unboxing;
            }
            if (GUILayout.Button("SETTINGS", CurrentTab == MenuTab.Settings ? activeTabStyle : buttonStyle, GUILayout.Height(35)))
            {
                CurrentTab = MenuTab.Settings;
            }
            GUILayout.EndHorizontal();
        }

        private void DrawMapSelectTab()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("SELECT MAP", headerStyle);

            var maps = PlayerDataManager.Instance != null ? PlayerDataManager.Instance.AllMaps : new List<PlayerDataManager.MapDataInfo>();
            mapScrollPos = GUILayout.BeginScrollView(mapScrollPos, GUILayout.Height(480));

            foreach (var map in maps)
            {
                float bestTime = PlayerDataManager.Instance.GetMapBestTime(map.mapId);
                string bestStr = bestTime > 0 ? string.Format("{0:F2}s", bestTime) : "No Record";
                MapRecordInfo record = PlayerDataManager.Instance.GetMapRecord(map.mapId);
                string scoreStr = record != null && record.bestScore > 0
                    ? string.Format("{0:N0}", record.bestScore)
                    : "--";

                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.BeginVertical(GUILayout.Width(520));
                GUILayout.Label(map.mapName, headerStyle);
                GUILayout.Label(map.description, labelStyle);
                GUILayout.Label(map.isFreeplay
                    ? "Mode: FREEPLAY | No timer | Unlimited movement practice"
                    : string.Format("Difficulty: {0} | Reward: ${1} | PB: {2} | Score: {3}",
                        map.difficulty, map.coinReward, bestStr, scoreStr), goldStyle);
                GUILayout.EndVertical();

                GUILayout.FlexibleSpace();

                if (GUILayout.Button(map.isFreeplay ? "ENTER FREEPLAY" : "PLAY MAP", buttonStyle,
                        GUILayout.Width(140), GUILayout.Height(45)))
                {
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.LoadMap(map.mapId);
                        SetMenuState(false);
                    }
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(5);
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawRecordsTab()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("BHOP HIGH SCORES", headerStyle);

            PlayerDataManager dataManager = PlayerDataManager.Instance;
            if (dataManager == null)
            {
                GUILayout.Label("Record data is loading...", labelStyle);
                GUILayout.EndVertical();
                return;
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("GLOBAL TOP 50", showGlobalScores ? activeTabStyle : buttonStyle,
                    GUILayout.Width(190), GUILayout.Height(34)))
            {
                if (!showGlobalScores)
                {
                    showGlobalScores = true;
                    GlobalLeaderboardManager.Instance?.RefreshScores(globalSelectedMapId);
                }
            }
            if (GUILayout.Button("LOCAL RECORDS", !showGlobalScores ? activeTabStyle : buttonStyle,
                    GUILayout.Width(190), GUILayout.Height(34)))
            {
                showGlobalScores = false;
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            if (showGlobalScores)
            {
                DrawGlobalRecords(dataManager);
                GUILayout.EndVertical();
                return;
            }

            int completedMaps = 0;
            int competitiveMaps = 0;
            int totalCompletions = 0;
            int totalBestScore = 0;
            foreach (PlayerDataManager.MapDataInfo map in dataManager.AllMaps)
            {
                if (map.isFreeplay) continue;
                competitiveMaps++;
                MapRecordInfo record = dataManager.GetMapRecord(map.mapId);
                if (record == null || record.bestTimeSeconds <= 0f) continue;
                completedMaps++;
                totalCompletions += record.completionCount;
                totalBestScore += record.bestScore;
            }

            GUILayout.BeginHorizontal(GUI.skin.box);
            GUILayout.Label(string.Format("COMPLETED  {0}/{1}", completedMaps, competitiveMaps),
                goldStyle, GUILayout.Width(210));
            GUILayout.Label(string.Format("TOTAL FINISHES  {0}", totalCompletions),
                goldStyle, GUILayout.Width(220));
            GUILayout.Label(string.Format("CAREER SCORE  {0:N0}", totalBestScore), goldStyle);
            GUILayout.EndHorizontal();

            GameManager game = GameManager.Instance;
            if (game != null && !string.IsNullOrEmpty(game.LastCompletedMapId))
            {
                GUILayout.BeginHorizontal(activeTabStyle);
                string badge = game.LastRunWasBestTime ? "NEW PERSONAL BEST" :
                    game.LastRunWasHighScore ? "NEW HIGH SCORE" : "RUN COMPLETE";
                GUILayout.Label(badge, headerStyle, GUILayout.Width(190));
                GUILayout.Label(game.LastCompletedMapId, labelStyle, GUILayout.Width(230));
                GUILayout.Label(string.Format(
                    "SCORE {0:N0}  |  TOP {1:F0} u/s  |  AVG {2:F0} u/s",
                    game.LastRunScore, game.RunTopSpeed, game.RunAverageSpeed), goldStyle);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            GUILayout.Label("#", goldStyle, GUILayout.Width(34));
            GUILayout.Label("MAP", goldStyle, GUILayout.Width(210));
            GUILayout.Label("BEST TIME", goldStyle, GUILayout.Width(105));
            GUILayout.Label("HIGH SCORE", goldStyle, GUILayout.Width(115));
            GUILayout.Label("TOP / AVG SPEED", goldStyle, GUILayout.Width(155));
            GUILayout.Label("CHAIN", goldStyle, GUILayout.Width(70));
            GUILayout.Label("RUNS", goldStyle, GUILayout.Width(60));
            GUILayout.Label("BEST RUN", goldStyle, GUILayout.Width(150));
            GUILayout.EndHorizontal();

            List<PlayerDataManager.MapDataInfo> rankedMaps =
                dataManager.AllMaps.FindAll(map => !map.isFreeplay);
            rankedMaps.Sort((left, right) =>
            {
                MapRecordInfo leftRecord = dataManager.GetMapRecord(left.mapId);
                MapRecordInfo rightRecord = dataManager.GetMapRecord(right.mapId);
                int leftScore = leftRecord != null ? leftRecord.bestScore : -1;
                int rightScore = rightRecord != null ? rightRecord.bestScore : -1;
                return rightScore.CompareTo(leftScore);
            });

            recordsScrollPos = GUILayout.BeginScrollView(recordsScrollPos, GUILayout.Height(430));
            for (int i = 0; i < rankedMaps.Count; i++)
            {
                PlayerDataManager.MapDataInfo map = rankedMaps[i];
                MapRecordInfo record = dataManager.GetMapRecord(map.mapId);
                bool completed = record != null && record.bestTimeSeconds > 0f;

                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label(completed ? (i + 1).ToString("00") : "--", goldStyle, GUILayout.Width(34));
                GUILayout.BeginVertical(GUILayout.Width(210));
                GUILayout.Label(map.mapName, headerStyle);
                GUILayout.Label(map.difficulty, labelStyle);
                GUILayout.EndVertical();

                GUILayout.Label(completed ? FormatRecordTime(record.bestTimeSeconds) : "--:--.---",
                    completed ? goldStyle : labelStyle, GUILayout.Width(105));
                GUILayout.Label(completed ? string.Format("{0:N0}", record.bestScore) : "--",
                    completed ? goldStyle : labelStyle, GUILayout.Width(115));
                GUILayout.Label(completed
                        ? string.Format("{0:F0} / {1:F0} u/s", record.bestTopSpeedUnits, record.bestAverageSpeedUnits)
                        : "--",
                    labelStyle, GUILayout.Width(155));
                GUILayout.Label(completed ? "x" + record.bestPerfectHopChain : "--",
                    labelStyle, GUILayout.Width(70));
                GUILayout.Label(completed ? record.completionCount.ToString() : "0",
                    labelStyle, GUILayout.Width(60));
                GUILayout.Label(completed
                        ? string.Format("{0} jumps | {1} falls", record.bestJumpCount, record.bestFalls)
                        : "NOT COMPLETED",
                    labelStyle, GUILayout.Width(150));

                if (GUILayout.Button(completed ? "RUN AGAIN" : "START", buttonStyle,
                        GUILayout.Width(100), GUILayout.Height(38)))
                {
                    GameManager.Instance?.LoadMap(map.mapId);
                    SetMenuState(false);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawGlobalRecords(PlayerDataManager dataManager)
        {
            GlobalLeaderboardManager global = GlobalLeaderboardManager.Instance;

            GUILayout.Space(6);
            for (int row = 0; row < 2; row++)
            {
                GUILayout.BeginHorizontal();
                for (int column = 0; column < 5; column++)
                {
                    int mapIndex = row * 5 + column;
                    if (mapIndex >= dataManager.AllMaps.Count) break;
                    PlayerDataManager.MapDataInfo map = dataManager.AllMaps[mapIndex];
                    bool selected = globalSelectedMapId == map.mapId;
                    if (GUILayout.Button(map.mapName.Replace("bhop_", ""),
                            selected ? activeTabStyle : buttonStyle,
                            GUILayout.Height(30)))
                    {
                        globalSelectedMapId = map.mapId;
                        recordsScrollPos = Vector2.zero;
                        global?.RefreshScores(globalSelectedMapId);
                    }
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6);
            GUILayout.BeginHorizontal(GUI.skin.box);
            GUILayout.Label(global != null ? global.StatusText : "GLOBAL SERVICE STARTING",
                global != null && global.IsReady ? headerStyle : goldStyle);
            GUILayout.FlexibleSpace();
            if (global != null && GUILayout.Button("REFRESH", buttonStyle, GUILayout.Width(105), GUILayout.Height(28)))
                global.RefreshScores(globalSelectedMapId);
            GUILayout.EndHorizontal();

            if (global != null && !string.IsNullOrWhiteSpace(global.ServiceNotification))
            {
                GUIStyle noticeStyle = new GUIStyle(GUI.skin.box)
                {
                    wordWrap = true,
                    alignment = TextAnchor.MiddleLeft,
                    fontSize = 12
                };
                noticeStyle.normal.textColor = CS16UITheme.ColorHudYellow;
                GUILayout.Label("PLAYER SERVICE NOTICE\n" + global.ServiceNotification, noticeStyle);
            }

            if (global != null && global.IsReady)
            {
                GUILayout.BeginHorizontal(GUI.skin.box);
                GUILayout.Label("PLAYER NAME", labelStyle, GUILayout.Width(105));
                if (!globalNameInputInitialized)
                {
                    int discriminatorIndex = global.PlayerName.IndexOf('#');
                    globalNameInput = discriminatorIndex > 0
                        ? global.PlayerName.Substring(0, discriminatorIndex)
                        : global.PlayerName;
                    globalNameInputInitialized = true;
                }
                globalNameInput = GUILayout.TextField(globalNameInput, GUILayout.Width(240), GUILayout.Height(27));
                if (GUILayout.Button("UPDATE NAME", buttonStyle, GUILayout.Width(130), GUILayout.Height(27)))
                    global.UpdatePlayerName(globalNameInput);
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label("#", goldStyle, GUILayout.Width(42));
            GUILayout.Label("PLAYER", goldStyle, GUILayout.Width(240));
            GUILayout.Label("SCORE", goldStyle, GUILayout.Width(115));
            GUILayout.Label("TIME", goldStyle, GUILayout.Width(105));
            GUILayout.Label("TOP / AVG", goldStyle, GUILayout.Width(155));
            GUILayout.Label("CHAIN", goldStyle, GUILayout.Width(75));
            GUILayout.Label("J / FALL", goldStyle, GUILayout.Width(105));
            GUILayout.EndHorizontal();

            recordsScrollPos = GUILayout.BeginScrollView(recordsScrollPos, GUILayout.Height(360));
            if (global == null || (!global.IsLoading && global.Entries.Count == 0))
            {
                GUILayout.Space(35);
                GUIStyle emptyStyle = new GUIStyle(headerStyle)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 16
                };
                GUILayout.Label(global != null ? global.StatusText : "GLOBAL SERVICE STARTING", emptyStyle);
            }
            else if (global != null)
            {
                foreach (GlobalLeaderboardManager.GlobalScoreEntry entry in global.Entries)
                {
                    GUIStyle rowStyle = entry.isCurrentPlayer ? activeTabStyle : GUI.skin.box;
                    GUILayout.BeginHorizontal(rowStyle);
                    GUILayout.Label(entry.rank.ToString("00"), goldStyle, GUILayout.Width(42));
                    GUILayout.Label(entry.isCurrentPlayer ? entry.playerName + "  (YOU)" : entry.playerName,
                        entry.isCurrentPlayer ? headerStyle : labelStyle, GUILayout.Width(240));
                    GUILayout.Label(string.Format("{0:N0}", entry.score), goldStyle, GUILayout.Width(115));
                    GUILayout.Label(entry.run.time > 0f ? FormatRecordTime(entry.run.time) : "--:--.---",
                        labelStyle, GUILayout.Width(105));
                    GUILayout.Label(string.Format("{0:F0} / {1:F0} u/s",
                            entry.run.topSpeed, entry.run.averageSpeed),
                        labelStyle, GUILayout.Width(155));
                    GUILayout.Label("x" + entry.run.chain, labelStyle, GUILayout.Width(75));
                    GUILayout.Label(string.Format("{0} / {1}", entry.run.jumps, entry.run.falls),
                        labelStyle, GUILayout.Width(105));
                    GUILayout.EndHorizontal();
                }
            }
            GUILayout.EndScrollView();
        }

        private static string FormatRecordTime(float seconds)
        {
            System.TimeSpan time = System.TimeSpan.FromSeconds(seconds);
            return string.Format("{0:D2}:{1:D2}.{2:D3}",
                time.Minutes, time.Seconds, time.Milliseconds);
        }

        private void DrawStoreTab()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("CASE & KEY STORE", headerStyle);

            PlayerDataManager dataManager = PlayerDataManager.Instance;
            ShopManager shop = ShopManager.Instance;
            if (dataManager == null || shop == null)
            {
                GUILayout.Label("STORE IS STARTING - PLEASE TRY AGAIN", goldStyle);
                GUILayout.EndVertical();
                return;
            }

            GUILayout.Label(string.Format("BALANCE ${0:N0}   |   CASES {1}   |   KEYS {2}",
                dataManager.SaveData.coins, dataManager.SaveData.ownedCratesCount,
                dataManager.SaveData.ownedKeysCount), goldStyle);

            string visibleStoreStatus = !string.IsNullOrEmpty(storeStatusText) && Time.unscaledTime < storeStatusUntil
                ? storeStatusText
                : " ";
            GUILayout.Label(visibleStoreStatus, headerStyle);

            GUILayout.BeginHorizontal();

            GUILayout.BeginVertical(GUI.skin.box, GUILayout.Width(390), GUILayout.Height(115));
            GUILayout.Label("CS 1.6 Weapon & Knife Case", headerStyle);
            GUILayout.Label("Contains Weapon Skins, Specialist Gloves & Rare Knives!", labelStyle);
            GUILayout.Label("Price: $ 150 Coins", goldStyle);
            if (GUILayout.Button("BUY CASE ($ 150)", buttonStyle, GUILayout.Height(30)))
            {
                SetStoreStatus(shop.BuyCrate()
                    ? "CASE PURCHASED - CHECK YOUR INVENTORY"
                    : "NOT ENOUGH COINS FOR A CASE");
            }
            GUILayout.EndVertical();

            GUILayout.Space(20);

            GUILayout.BeginVertical(GUI.skin.box, GUILayout.Width(390), GUILayout.Height(115));
            GUILayout.Label("Standard Case Key", headerStyle);
            GUILayout.Label("Unlocks 1 Weapon Case in your Inventory.", labelStyle);
            GUILayout.Label("Price: $ 100 Coins", goldStyle);
            if (GUILayout.Button("BUY KEY ($ 100)", buttonStyle, GUILayout.Height(30)))
            {
                SetStoreStatus(shop.BuyKey()
                    ? "KEY PURCHASED - READY TO UNBOX"
                    : "NOT ENOUGH COINS FOR A KEY");
            }
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();

            GUILayout.Space(10);
            GUILayout.Label("DIRECT STORE CATALOG", headerStyle);
            DrawCatalogFilters(ref storeCategoryFilter);

            storeScrollPos = GUILayout.BeginScrollView(storeScrollPos, GUILayout.Height(390));

            var catalog = dataManager.AllItems.FindAll(k =>
                k.priceInCoins > 0 &&
                (!storeCategoryFilter.HasValue || k.category == storeCategoryFilter.Value));
            foreach (var item in catalog)
            {
                bool owned = dataManager.SaveData.ownedItemIds.Contains(item.id);

                GUILayout.BeginHorizontal(GUI.skin.box);

                DrawItemThumbnail(item);

                GUILayout.BeginVertical(GUILayout.Width(430));
                GUILayout.Label(item.name, headerStyle);
                GUILayout.Label(string.Format("Type: {0} | Rarity: {1}", item.category, item.rarity), labelStyle);
                GUILayout.Label(item.description, labelStyle);
                GUILayout.EndVertical();

                GUILayout.Label(owned ? "OWNED" : string.Format("${0}", item.priceInCoins), goldStyle, GUILayout.Width(90));

                if (owned)
                {
                    if (item.category == ItemCategory.Knife || item.category == ItemCategory.Glove)
                    {
                        bool isEquipped = dataManager.SaveData.equippedKnifeId == item.id || dataManager.SaveData.equippedGloveId == item.id;
                        if (GUILayout.Button(isEquipped ? "EQUIPPED" : "EQUIP", isEquipped ? activeTabStyle : buttonStyle, GUILayout.Width(90)))
                        {
                            dataManager.EquipItem(item.id);
                            SetStoreStatus("ITEM EQUIPPED: " + item.name);
                        }
                    }
                    else
                    {
                        GUILayout.Label("IN INVENTORY", labelStyle, GUILayout.Width(90));
                    }
                }
                else
                {
                    if (GUILayout.Button("BUY", buttonStyle, GUILayout.Width(90)))
                    {
                        if (dataManager.SpendCoins(item.priceInCoins))
                        {
                            dataManager.AddItemToInventory(item.id);
                            if (item.category != ItemCategory.Weapon)
                            {
                                dataManager.EquipItem(item.id);
                            }
                            SetStoreStatus("PURCHASED: " + item.name);
                        }
                        else SetStoreStatus("NOT ENOUGH COINS FOR " + item.name.ToUpperInvariant());
                    }
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void SetStoreStatus(string message)
        {
            storeStatusText = message;
            storeStatusUntil = Time.unscaledTime + 3.5f;
        }

        private void DrawInventoryTab()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            var data = PlayerDataManager.Instance.SaveData;

            GUILayout.Label("YOUR INVENTORY & ITEM ECONOMY", headerStyle);
            GUILayout.Label(string.Format("Cases Owned: {0} | Keys Owned: {1}", data.ownedCratesCount, data.ownedKeysCount), goldStyle);

            if (data.ownedCratesCount > 0 && data.ownedKeysCount > 0)
            {
                if (GUILayout.Button("OPEN CS 1.6 CASE (Use 1 Case + 1 Key)", activeTabStyle, GUILayout.Height(36)))
                {
                    CurrentTab = MenuTab.Unboxing;
                    CaseOpener.Instance.OpenCase();
                }
            }

            GUILayout.Space(10);
            GUILayout.Label("OWNED ITEMS", headerStyle);
            DrawCatalogFilters(ref inventoryCategoryFilter);

            inventoryScrollPos = GUILayout.BeginScrollView(inventoryScrollPos, GUILayout.Height(455));

            List<string> itemIdsToProcess = new List<string>(data.ownedItemIds);

            foreach (string itemId in itemIdsToProcess)
            {
                var item = PlayerDataManager.Instance.GetItemById(itemId);
                if (inventoryCategoryFilter.HasValue && item.category != inventoryCategoryFilter.Value)
                {
                    continue;
                }
                bool isEquipped = data.equippedKnifeId == item.id || data.equippedGloveId == item.id;

                GUILayout.BeginHorizontal(GUI.skin.box);

                DrawItemThumbnail(item);

                GUILayout.BeginVertical(GUILayout.Width(450));
                GUILayout.Label(item.name, headerStyle);
                GUILayout.Label(string.Format("Category: {0} | Rarity: {1}", item.category, item.rarity), labelStyle);
                GUILayout.Label(item.description, labelStyle);
                GUILayout.EndVertical();

                if (item.category == ItemCategory.Knife || item.category == ItemCategory.Glove)
                {
                    if (GUILayout.Button(isEquipped ? "EQUIPPED" : "EQUIP", isEquipped ? activeTabStyle : buttonStyle, GUILayout.Width(100)))
                    {
                        PlayerDataManager.Instance.EquipItem(item.id);
                    }
                }
                else
                {
                    int sellValue = Mathf.Max(30, (int)(item.priceInCoins * 0.8f));
                    if (GUILayout.Button(string.Format("SELL (${0})", sellValue), buttonStyle, GUILayout.Width(120)))
                    {
                        data.ownedItemIds.Remove(itemId);
                        PlayerDataManager.Instance.AddCoins(sellValue);
                        Audio.ProceduralAudio.Instance?.PlaySound("unbox_win", 0.7f);
                        break;
                    }
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawCatalogFilters(ref ItemCategory? selectedFilter)
        {
            GUILayout.BeginHorizontal();
            DrawFilterButton("ALL", null, ref selectedFilter);
            DrawFilterButton("KNIVES", ItemCategory.Knife, ref selectedFilter);
            DrawFilterButton("GLOVES", ItemCategory.Glove, ref selectedFilter);
            DrawFilterButton("WEAPONS", ItemCategory.Weapon, ref selectedFilter);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.Space(4);
        }

        private void DrawFilterButton(string label, ItemCategory? filter, ref ItemCategory? selectedFilter)
        {
            bool selected = selectedFilter == filter;
            if (GUILayout.Button(label, selected ? activeTabStyle : buttonStyle, GUILayout.Width(105), GUILayout.Height(28)))
            {
                selectedFilter = filter;
            }
        }

        private void DrawItemThumbnail(CSItemInfo item)
        {
            Rect thumbRect = GUILayoutUtility.GetRect(118, 74, GUILayout.Width(118), GUILayout.Height(74));
            Color rarityColor = CSItemInfo.GetRarityColor(item.rarity);
            GUI.Box(thumbRect, "", panelStyle);

            GUI.DrawTexture(new Rect(thumbRect.x, thumbRect.y, 5, thumbRect.height), CS16UITheme.CreateSolidTexture(rarityColor));

            Texture2D iconTex = ItemPreviewRenderer.Instance?.GetPreview(item);
            if (iconTex == null)
            {
                iconTex = texWeaponIcon;
                if (item.category == ItemCategory.Knife) iconTex = texKnifeIcon;
                else if (item.category == ItemCategory.Glove) iconTex = texGloveIcon;
            }

            if (iconTex != null)
            {
                GUI.DrawTexture(new Rect(thumbRect.x + 9, thumbRect.y + 4, thumbRect.width - 14, thumbRect.height - 8),
                    iconTex, ScaleMode.ScaleToFit, true);
            }
        }

        private void DrawUnboxingTab()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("CS:GO UNBOXING ROULETTE", headerStyle);

            if (CaseOpener.Instance != null && CaseOpener.Instance.IsSpinning)
            {
                GUILayout.Label("Unboxing in progress... (Menu switching locked)", goldStyle);
            }
            else
            {
                var data = PlayerDataManager.Instance.SaveData;
                GUILayout.Label(string.Format("Available Cases: {0} | Available Keys: {1}", data.ownedCratesCount, data.ownedKeysCount), labelStyle);

                if (GUILayout.Button("OPEN CASE NOW", activeTabStyle, GUILayout.Width(250), GUILayout.Height(40)))
                {
                    CaseOpener.Instance.OpenCase();
                }
            }

            GUILayout.Space(15);

            if (currentReelItems != null && currentReelItems.Count > 0)
            {
                Rect wheelRect = GUILayoutUtility.GetRect(820, 150);
                GUI.Box(wheelRect, "", panelStyle);

                float cardWidth = 140;
                float targetOffset = (40 * cardWidth) - (wheelRect.width / 2f) + (cardWidth / 2f);
                float currentOffset = currentReelProgress * targetOffset;

                GUI.BeginGroup(wheelRect);

                for (int i = 0; i < currentReelItems.Count; i++)
                {
                    float cardX = (i * cardWidth) - currentOffset;
                    if (cardX > -cardWidth && cardX < wheelRect.width)
                    {
                        Rect cardRect = new Rect(cardX, 10, cardWidth - 10, 130);
                        var item = currentReelItems[i];

                        Color rarityColor = CSItemInfo.GetRarityColor(item.rarity);
                        GUI.Box(cardRect, "", panelStyle);

                        Texture2D iconTex = ItemPreviewRenderer.Instance?.GetPreview(item);
                        if (iconTex == null)
                        {
                            iconTex = texWeaponIcon;
                            if (item.category == ItemCategory.Knife) iconTex = texKnifeIcon;
                            else if (item.category == ItemCategory.Glove) iconTex = texGloveIcon;
                        }

                        if (iconTex != null)
                        {
                            GUI.DrawTexture(new Rect(cardRect.x + 8, cardRect.y + 6, cardRect.width - 16, 70),
                                iconTex, ScaleMode.ScaleToFit, true);
                        }

                        GUI.DrawTexture(new Rect(cardRect.x, cardRect.y + cardRect.height - 6, cardRect.width, 6), CS16UITheme.CreateSolidTexture(rarityColor));

                        GUI.Label(new Rect(cardRect.x + 7, cardRect.y + 75, cardRect.width - 14, 34), item.name, labelStyle);
                        GUI.Label(new Rect(cardRect.x + 7, cardRect.y + 105, cardRect.width - 14, 20), item.rarity.ToString(), goldStyle);
                    }
                }

                float centerX = wheelRect.width / 2f;
                GUI.DrawTexture(new Rect(centerX - 2, 0, 4, wheelRect.height), CS16UITheme.CreateSolidTexture(CS16UITheme.ColorBrightNeonGreen));

                GUI.EndGroup();
            }

            GUILayout.EndVertical();
        }

        private void DrawSettingsTab()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            settingsScrollPos = GUILayout.BeginScrollView(settingsScrollPos, GUILayout.Height(555));
            GUILayout.Label("GAME SETTINGS", headerStyle);
            GUILayout.Space(8);

            BhopPlayerController player = BhopPlayerController.Instance;
            if (player != null)
            {
                player.autoBhop = GUILayout.Toggle(player.autoBhop,
                    " Auto Bunny Hop — Hold Space", labelStyle);
                GUILayout.Space(6);
                GUILayout.Label("COMPETITIVE BHOP PRESET ACTIVE", headerStyle);
                GUILayout.Label(
                    "Source air-strafe physics is fixed for every player; all records use the same rules.",
                    labelStyle);
            }

            PlayerCamera playerCamera = PlayerCamera.Instance;
            if (playerCamera != null)
            {
                GUILayout.Space(16);
                GUILayout.Label(string.Format("Mouse sensitivity: {0:F1}", playerCamera.mouseSensitivity), labelStyle);
                playerCamera.mouseSensitivity = GUILayout.HorizontalSlider(playerCamera.mouseSensitivity, 0.5f, 8f, GUILayout.Width(430));
                GUILayout.Label(string.Format("Field of view: {0:F0}", playerCamera.baseFOV), labelStyle);
                playerCamera.baseFOV = GUILayout.HorizontalSlider(playerCamera.baseFOV, 75f, 110f, GUILayout.Width(430));
            }

            if (Audio.ProceduralAudio.Instance != null)
            {
                GUILayout.Space(16);
                GUILayout.Label(string.Format("Master volume: {0:F0}%", Audio.ProceduralAudio.Instance.masterVolume * 100f), labelStyle);
                Audio.ProceduralAudio.Instance.masterVolume = GUILayout.HorizontalSlider(
                    Audio.ProceduralAudio.Instance.masterVolume, 0f, 1f, GUILayout.Width(430));
                GUILayout.Label(string.Format("Ambience volume: {0:F0}%", Audio.ProceduralAudio.Instance.ambienceVolume * 100f), labelStyle);
                Audio.ProceduralAudio.Instance.ambienceVolume = GUILayout.HorizontalSlider(
                    Audio.ProceduralAudio.Instance.ambienceVolume, 0f, 0.6f, GUILayout.Width(430));
            }

            KnifeViewModel viewmodel = KnifeViewModel.Instance;
            if (viewmodel != null)
            {
                GUILayout.Space(20);
                GUILayout.Label("VIEWMODEL", headerStyle);
                GUILayout.Label(string.Format("Knife scale: {0:F2}x", viewmodel.customUserScale), labelStyle);
                float scale = GUILayout.HorizontalSlider(viewmodel.customUserScale, 0.7f, 1.35f, GUILayout.Width(430));
                if (Mathf.Abs(scale - viewmodel.customUserScale) > 0.001f)
                {
                    viewmodel.customUserScale = scale;
                    viewmodel.ApplyCurrentTransform();
                    viewmodel.SaveUserOffsets();
                }

                GUILayout.Space(8);
                if (GUILayout.Button("RESET VIEWMODEL SETTINGS", buttonStyle, GUILayout.Width(280), GUILayout.Height(34)))
                {
                    viewmodel.customUserPositionOffset = Vector3.zero;
                    viewmodel.customUserRotationOffset = Vector3.zero;
                    viewmodel.customUserScale = 1f;
                    viewmodel.ApplyCurrentTransform();
                    viewmodel.SaveUserOffsets();
                }
            }

            GUILayout.Space(20);
            string saveLabel = Time.unscaledTime < settingsSavedFeedbackUntil
                ? "SETTINGS SAVED"
                : "SAVE SETTINGS";
            if (GUILayout.Button(saveLabel, activeTabStyle, GUILayout.Width(280), GUILayout.Height(36)))
            {
                SaveSettings();
                settingsSavedFeedbackUntil = Time.unscaledTime + 1.8f;
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void LoadSavedSettings()
        {
            BhopPlayerController player = BhopPlayerController.Instance;
            if (player != null)
            {
                player.autoBhop = PlayerPrefs.GetInt("Settings_AutoBhop", player.autoBhop ? 1 : 0) == 1;
            }

            PlayerCamera playerCamera = PlayerCamera.Instance;
            if (playerCamera != null)
            {
                playerCamera.mouseSensitivity = PlayerPrefs.GetFloat(
                    "Settings_MouseSensitivity", playerCamera.mouseSensitivity);
                playerCamera.baseFOV = PlayerPrefs.GetFloat("Settings_FOV", playerCamera.baseFOV);
            }

            if (Audio.ProceduralAudio.Instance != null)
            {
                Audio.ProceduralAudio.Instance.masterVolume = PlayerPrefs.GetFloat(
                    "Settings_MasterVolume", Audio.ProceduralAudio.Instance.masterVolume);
                Audio.ProceduralAudio.Instance.ambienceVolume = PlayerPrefs.GetFloat(
                    "Settings_AmbienceVolume", Audio.ProceduralAudio.Instance.ambienceVolume);
            }
        }

        private void SaveSettings()
        {
            BhopPlayerController player = BhopPlayerController.Instance;
            if (player != null)
            {
                PlayerPrefs.SetInt("Settings_AutoBhop", player.autoBhop ? 1 : 0);
            }

            PlayerCamera playerCamera = PlayerCamera.Instance;
            if (playerCamera != null)
            {
                PlayerPrefs.SetFloat("Settings_MouseSensitivity", playerCamera.mouseSensitivity);
                PlayerPrefs.SetFloat("Settings_FOV", playerCamera.baseFOV);
            }

            if (Audio.ProceduralAudio.Instance != null)
            {
                PlayerPrefs.SetFloat("Settings_MasterVolume", Audio.ProceduralAudio.Instance.masterVolume);
                PlayerPrefs.SetFloat("Settings_AmbienceVolume", Audio.ProceduralAudio.Instance.ambienceVolume);
            }

            PlayerPrefs.Save();
        }

        private void HandleSpinStarted(List<CSItemInfo> reelItems, int winIndex)
        {
            currentReelItems = reelItems;
            currentReelProgress = 0f;
            showWinPopup = false;
        }

        private void HandleSpinProgress(float progress)
        {
            currentReelProgress = progress;
        }

        private void HandleSpinCompleted(CSItemInfo item)
        {
            wonItem = item;
            showWinPopup = true;
        }

        private void DrawWinPopup()
        {
            Rect winRect = new Rect((Screen.width - 540) / 2f, (Screen.height - 410) / 2f, 540, 410);
            GUI.Box(winRect, "", panelStyle);

            GUILayout.BeginArea(winRect);
            GUILayout.BeginVertical();
            GUILayout.Space(20);

            GUIStyle titleStyle = new GUIStyle(headerStyle);
            titleStyle.alignment = TextAnchor.MiddleCenter;
            titleStyle.fontSize = 24;

            GUILayout.Label("CONGRATULATIONS!", titleStyle);
            GUILayout.Space(10);

            GUIStyle itemStyle = new GUIStyle(goldStyle);
            itemStyle.alignment = TextAnchor.MiddleCenter;
            itemStyle.fontSize = 20;

            if (wonItem != null)
            {
                GUILayout.Label("You Unboxed:", titleStyle);
                GUILayout.Label(wonItem.name, itemStyle);
                GUILayout.Label(string.Format("Category: {0} | Rarity: {1}", wonItem.category, wonItem.rarity), labelStyle);

                Rect previewRect = GUILayoutUtility.GetRect(300f, 145f, GUILayout.ExpandWidth(true));
                Texture2D preview = ItemPreviewRenderer.Instance?.GetPreview(wonItem);
                if (preview == null)
                {
                    preview = wonItem.category == ItemCategory.Knife ? texKnifeIcon :
                        wonItem.category == ItemCategory.Glove ? texGloveIcon : texWeaponIcon;
                }
                if (preview != null)
                    GUI.DrawTexture(previewRect, preview, ScaleMode.ScaleToFit, true);
            }

            GUILayout.FlexibleSpace();

            GUILayout.BeginHorizontal();
            if (wonItem != null && (wonItem.category == ItemCategory.Knife || wonItem.category == ItemCategory.Glove))
            {
                if (GUILayout.Button("EQUIP ITEM NOW", activeTabStyle, GUILayout.Height(40)))
                {
                    PlayerDataManager.Instance.EquipItem(wonItem.id);
                    showWinPopup = false;
                }
            }
            else if (wonItem != null)
            {
                int sellVal = Mathf.Max(30, (int)(wonItem.priceInCoins * 0.8f));
                if (GUILayout.Button(string.Format("SELL NOW (+${0})", sellVal), activeTabStyle, GUILayout.Height(40)))
                {
                    PlayerDataManager.Instance.SaveData.ownedItemIds.Remove(wonItem.id);
                    PlayerDataManager.Instance.AddCoins(sellVal);
                    showWinPopup = false;
                }
            }

            if (GUILayout.Button("KEEP IN INVENTORY", buttonStyle, GUILayout.Height(40)))
            {
                showWinPopup = false;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(15);
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}
