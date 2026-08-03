using System;
using System.Collections.Generic;
using UnityEngine;
using BhopGame.Data;

namespace BhopGame.Core
{
    public class PlayerDataManager : MonoBehaviour
    {
        public static PlayerDataManager Instance { get; private set; }

        public PlayerSaveData SaveData { get; private set; }
        public List<CSItemInfo> AllItems { get; private set; } = new List<CSItemInfo>();
        public List<MapDataInfo> AllMaps { get; private set; } = new List<MapDataInfo>();

        public event Action OnDataUpdated;

        [Serializable]
        public class MapDataInfo
        {
            public string mapId;
            public string mapName;
            public string description;
            public string difficulty;
            public int coinReward;
            public float crateDropChance;
            public float keyDropChance;
            public bool isFreeplay;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeCatalog();
            LoadData();
        }

        private void InitializeCatalog()
        {
            AllItems.Clear();

            // --- 1. DEFAULT ITEMS ---
            AllItems.Add(new KnifeDataInfo { id = "knife_classic_default", name = "Classic Knife | Standard", category = ItemCategory.Knife, knifeType = KnifeType.Classic, skin = KnifeSkin.Default, rarity = ItemRarity.Common, priceInCoins = 0, primaryColor = new Color(0.6f, 0.6f, 0.65f), secondaryColor = new Color(0.2f, 0.2f, 0.25f), description = "Classic CS 1.6 tactical knife." });
            AllItems.Add(new CSItemInfo { id = "glove_default", name = "Default CT Gloves", category = ItemCategory.Glove, rarity = ItemRarity.Common, priceInCoins = 0, primaryColor = new Color(0.2f, 0.25f, 0.2f), secondaryColor = new Color(0.1f, 0.1f, 0.1f), description = "Standard issue Counter-Terrorist gloves." });

            // --- 2. IMPORTED ASSET STORE KNIFE PACKAGES ---
            AllItems.Add(new KnifeDataInfo { id = "knife_battle_knife_wood", name = "Battle Knife | Tactical Wood", category = ItemCategory.Knife, knifeType = KnifeType.Classic, skin = KnifeSkin.Default, rarity = ItemRarity.Special, priceInCoins = 1400, primaryColor = new Color(0.65f, 0.45f, 0.25f), description = "Polyland 3D Battle Knife with polished walnut handle." });
            AllItems.Add(new KnifeDataInfo { id = "knife_battle_knife_wood_used", name = "Battle Knife | Worn Wood", category = ItemCategory.Knife, knifeType = KnifeType.Classic, skin = KnifeSkin.Default, rarity = ItemRarity.Special, priceInCoins = 1350, primaryColor = new Color(0.45f, 0.28f, 0.14f), description = "Polyland 3D Battle Knife with worn walnut grip." });
            AllItems.Add(new KnifeDataInfo { id = "knife_battle_knife_polymer", name = "Battle Knife | Polymer Carbon", category = ItemCategory.Knife, knifeType = KnifeType.Classic, skin = KnifeSkin.Default, rarity = ItemRarity.Special, priceInCoins = 1500, primaryColor = new Color(0.15f, 0.15f, 0.18f), description = "Polyland 3D Battle Knife with polymer composite grip." });
            AllItems.Add(new KnifeDataInfo { id = "knife_special_dagger_11", name = "Special Dagger | Assassin Tanto", category = ItemCategory.Knife, knifeType = KnifeType.Bayonet, skin = KnifeSkin.Default, rarity = ItemRarity.Special, priceInCoins = 1650, primaryColor = new Color(0.75f, 0.75f, 0.8f), description = "Special Dagger Pack curved assassin tanto blade." });
            AllItems.Add(new KnifeDataInfo { id = "knife_special_dagger_12", name = "Special Dagger | Ranger", category = ItemCategory.Knife, knifeType = KnifeType.Classic, skin = KnifeSkin.Default, rarity = ItemRarity.Special, priceInCoins = 1700, primaryColor = Color.gray, description = "Special Dagger Pack model 12 with its original authored finish." });
            AllItems.Add(new KnifeDataInfo { id = "knife_special_dagger_13", name = "Special Dagger | Recurve", category = ItemCategory.Knife, knifeType = KnifeType.FlipKnife, skin = KnifeSkin.Default, rarity = ItemRarity.Special, priceInCoins = 1750, primaryColor = Color.gray, description = "Special Dagger Pack model 13 with its original authored finish." });
            AllItems.Add(new KnifeDataInfo { id = "knife_special_dagger_14", name = "Special Dagger | Long Fang", category = ItemCategory.Knife, knifeType = KnifeType.Bayonet, skin = KnifeSkin.Default, rarity = ItemRarity.Special, priceInCoins = 1800, primaryColor = Color.gray, description = "Special Dagger Pack model 14 with its original authored finish." });
            AllItems.Add(new KnifeDataInfo { id = "knife_special_dagger_15", name = "Special Dagger | Shadow Fang", category = ItemCategory.Knife, knifeType = KnifeType.Classic, skin = KnifeSkin.Doppler, rarity = ItemRarity.Special, priceInCoins = 1900, primaryColor = new Color(0.1f, 0.4f, 0.9f), description = "Special Dagger Pack cobalt shadow fang." });
            AllItems.Add(new KnifeDataInfo { id = "knife_special_dagger_16", name = "Special Dagger | Talon", category = ItemCategory.Knife, knifeType = KnifeType.Classic, skin = KnifeSkin.Default, rarity = ItemRarity.Special, priceInCoins = 1950, primaryColor = Color.gray, description = "Special Dagger Pack model 16 with its original authored finish." });
            AllItems.Add(new KnifeDataInfo { id = "knife_special_dagger_17", name = "Special Dagger | Vanguard", category = ItemCategory.Knife, knifeType = KnifeType.M9Bayonet, skin = KnifeSkin.Default, rarity = ItemRarity.Special, priceInCoins = 2000, primaryColor = Color.gray, description = "Special Dagger Pack model 17 with its original authored finish." });
            AllItems.Add(new KnifeDataInfo { id = "knife_special_dagger_18", name = "Special Dagger | Balisong", category = ItemCategory.Knife, knifeType = KnifeType.Classic, skin = KnifeSkin.Default, rarity = ItemRarity.Special, priceInCoins = 2050, primaryColor = Color.gray, description = "Special Dagger Pack model 18 with its original authored finish." });
            AllItems.Add(new KnifeDataInfo { id = "knife_special_dagger_19", name = "Special Dagger | Night Edge", category = ItemCategory.Knife, knifeType = KnifeType.FlipKnife, skin = KnifeSkin.Default, rarity = ItemRarity.Special, priceInCoins = 2075, primaryColor = Color.gray, description = "Special Dagger Pack model 19 with its original authored finish." });
            AllItems.Add(new KnifeDataInfo { id = "knife_special_dagger_20", name = "Special Dagger | Obsidian Edge", category = ItemCategory.Knife, knifeType = KnifeType.M9Bayonet, skin = KnifeSkin.Gold, rarity = ItemRarity.Special, priceInCoins = 2100, primaryColor = new Color(0.95f, 0.8f, 0.1f), description = "Special Dagger Pack gold engraved obsidian blade." });

            // --- 3. WEAPON SKINS (BLUE / PURPLE / PINK / RED) ---
            AllItems.Add(new CSItemInfo { id = "wpn_p250_sanddune", name = "P250 | Sand Dune", category = ItemCategory.Weapon, rarity = ItemRarity.Common, priceInCoins = 50, primaryColor = new Color(0.75f, 0.68f, 0.5f), description = "Classic desert tan finish." });
            AllItems.Add(new CSItemInfo { id = "wpn_ak47_safarimesh", name = "AK-47 | Safari Mesh", category = ItemCategory.Weapon, rarity = ItemRarity.Common, priceInCoins = 80, primaryColor = new Color(0.45f, 0.42f, 0.35f), description = "Spray-painted mesh pattern." });
            AllItems.Add(new CSItemInfo { id = "wpn_usps_cyrex", name = "USP-S | Cyrex", category = ItemCategory.Weapon, rarity = ItemRarity.Common, priceInCoins = 100, primaryColor = new Color(0.9f, 0.1f, 0.1f), secondaryColor = new Color(0.1f, 0.1f, 0.1f), description = "High-tech red and black design." });

            AllItems.Add(new CSItemInfo { id = "wpn_m4a4_evildaimyo", name = "M4A4 | Evil Daimyo", category = ItemCategory.Weapon, rarity = ItemRarity.Rare, priceInCoins = 200, primaryColor = new Color(0.8f, 0.15f, 0.15f), description = "Samurai theme finish." });
            AllItems.Add(new CSItemInfo { id = "wpn_deagle_conspiracy", name = "Desert Eagle | Conspiracy", category = ItemCategory.Weapon, rarity = ItemRarity.Rare, priceInCoins = 250, primaryColor = new Color(0.12f, 0.12f, 0.15f), secondaryColor = new Color(0.9f, 0.75f, 0.1f), description = "Matte black with gold trim." });
            AllItems.Add(new CSItemInfo { id = "wpn_awp_atheris", name = "AWP | Atheris", category = ItemCategory.Weapon, rarity = ItemRarity.Rare, priceInCoins = 300, primaryColor = new Color(0.0f, 0.8f, 0.4f), description = "Bush viper snake graphic." });

            AllItems.Add(new CSItemInfo { id = "wpn_ak47_redline", name = "AK-47 | Redline", category = ItemCategory.Weapon, rarity = ItemRarity.Classified, priceInCoins = 500, primaryColor = new Color(0.15f, 0.15f, 0.15f), secondaryColor = new Color(0.9f, 0.1f, 0.1f), description = "Carbon fiber with red pinstripes." });
            AllItems.Add(new CSItemInfo { id = "wpn_m4a4_desolate", name = "M4A4 | Desolate Space", category = ItemCategory.Weapon, rarity = ItemRarity.Classified, priceInCoins = 550, primaryColor = new Color(0.1f, 0.5f, 0.8f), description = "Cosmic astronaut skull illustration." });

            AllItems.Add(new CSItemInfo { id = "wpn_ak47_vulcan", name = "AK-47 | Vulcan", category = ItemCategory.Weapon, rarity = ItemRarity.Covert, priceInCoins = 900, primaryColor = new Color(0.9f, 0.95f, 1.0f), secondaryColor = new Color(0.1f, 0.4f, 0.9f), description = "Sporty blue and white finish." });
            AllItems.Add(new CSItemInfo { id = "wpn_awp_asiimov", name = "AWP | Asiimov", category = ItemCategory.Weapon, rarity = ItemRarity.Covert, priceInCoins = 1100, primaryColor = new Color(0.95f, 0.5f, 0.1f), secondaryColor = new Color(0.9f, 0.9f, 0.9f), description = "Sci-fi orange and white geometry." });
            AllItems.Add(new CSItemInfo { id = "wpn_m4a4_howl", name = "M4A4 | Howl", category = ItemCategory.Weapon, rarity = ItemRarity.Covert, priceInCoins = 1800, primaryColor = new Color(0.9f, 0.15f, 0.1f), description = "Iconic fiery wolf graphic." });
            AllItems.Add(new CSItemInfo { id = "wpn_awp_dragonlore", name = "AWP | Dragon Lore", category = ItemCategory.Weapon, rarity = ItemRarity.Covert, priceInCoins = 2500, primaryColor = new Color(0.95f, 0.8f, 0.2f), description = "Legendary knotwork fire-breathing dragon." });

            // --- 4. GLOVES (SPECIAL GOLD DROPS!) ---
            AllItems.Add(new CSItemInfo { id = "glove_specialist_crimson", name = "Specialist Gloves | Crimson Web", category = ItemCategory.Glove, rarity = ItemRarity.Special, priceInCoins = 1600, primaryColor = new Color(0.75f, 0.05f, 0.05f), secondaryColor = new Color(0.1f, 0.1f, 0.1f), description = "Deep blood red leather with black web stitching." });
            AllItems.Add(new CSItemInfo { id = "glove_driver_imperial", name = "Driver Gloves | Imperial Plaid", category = ItemCategory.Glove, rarity = ItemRarity.Special, priceInCoins = 1700, primaryColor = new Color(0.5f, 0.15f, 0.7f), secondaryColor = new Color(0.2f, 0.1f, 0.3f), description = "Royal purple tartan leather driver gloves." });
            AllItems.Add(new CSItemInfo { id = "glove_moto_emerald", name = "Moto Gloves | Turtle Emerald", category = ItemCategory.Glove, rarity = ItemRarity.Special, priceInCoins = 1800, primaryColor = new Color(0.0f, 0.85f, 0.4f), secondaryColor = new Color(0.1f, 0.2f, 0.15f), description = "Reinforced green motorcycling gloves." });
            AllItems.Add(new CSItemInfo { id = "glove_handwraps_cobalt", name = "Hand Wraps | Cobalt Skulls", category = ItemCategory.Glove, rarity = ItemRarity.Special, priceInCoins = 1900, primaryColor = new Color(0.15f, 0.4f, 0.95f), secondaryColor = new Color(0.1f, 0.1f, 0.2f), description = "Heavy duty blue fabric wraps with skull patterns." });

            // --- 5. PROCEDURAL KNIVES (SPECIAL GOLD DROPS!) ---
            AllItems.Add(new KnifeDataInfo { id = "knife_classic_gold", name = "Classic Knife | Gold", category = ItemCategory.Knife, knifeType = KnifeType.Classic, skin = KnifeSkin.Gold, rarity = ItemRarity.Special, priceInCoins = 1200, primaryColor = new Color(1f, 0.84f, 0f), secondaryColor = new Color(0.8f, 0.65f, 0.1f), description = "Pure 24k polished gold plated classic knife." });
            AllItems.Add(new KnifeDataInfo { id = "knife_bayonet_fade", name = "Bayonet | Fade", category = ItemCategory.Knife, knifeType = KnifeType.Bayonet, skin = KnifeSkin.Fade, rarity = ItemRarity.Special, priceInCoins = 1800, primaryColor = new Color(0.95f, 0.2f, 0.8f), secondaryColor = new Color(1f, 0.8f, 0.2f), description = "Vibrant rainbow gradient fade bayonet." });
            AllItems.Add(new KnifeDataInfo { id = "knife_karambit_doppler", name = "Karambit | Doppler Phase 2", category = ItemCategory.Knife, knifeType = KnifeType.Karambit, skin = KnifeSkin.Doppler, rarity = ItemRarity.Special, priceInCoins = 2200, primaryColor = new Color(0.8f, 0.1f, 0.6f), secondaryColor = new Color(0.1f, 0.05f, 0.2f), description = "Curved claw knife with cosmic ruby swirls." });
            AllItems.Add(new KnifeDataInfo { id = "knife_karambit_casehardened", name = "Karambit | Case Hardened (Blue Gem)", category = ItemCategory.Knife, knifeType = KnifeType.Karambit, skin = KnifeSkin.CaseHardened, rarity = ItemRarity.Special, priceInCoins = 2400, primaryColor = new Color(0.2f, 0.5f, 0.95f), secondaryColor = new Color(0.7f, 0.6f, 0.3f), description = "Electric blue heat-treated steel blade." });
            AllItems.Add(new KnifeDataInfo { id = "knife_butterfly_gold", name = "Butterfly Knife | Gold Prestige", category = ItemCategory.Knife, knifeType = KnifeType.Butterfly, skin = KnifeSkin.Gold, rarity = ItemRarity.Special, priceInCoins = 2500, primaryColor = new Color(1f, 0.85f, 0.1f), secondaryColor = new Color(0.2f, 0.2f, 0.2f), description = "Mirror gold sheen balisong butterfly knife." });
            AllItems.Add(new KnifeDataInfo { id = "knife_m9_doppler", name = "M9 Bayonet | Emerald Doppler", category = ItemCategory.Knife, knifeType = KnifeType.M9Bayonet, skin = KnifeSkin.Doppler, rarity = ItemRarity.Special, priceInCoins = 2600, primaryColor = new Color(0.0f, 0.9f, 0.4f), secondaryColor = new Color(0.05f, 0.2f, 0.1f), description = "Glowing emerald tactical bayonet." });

            // Catalog of Maps
            AllMaps.Clear();
            AllMaps.Add(new MapDataInfo { mapId = "bhop_aztec_classic", mapName = "bhop_aztec_classic", description = "Classic CS 1.6 Aztec style floating stone blocks & toxic lava void.", difficulty = "Easy / Medium", coinReward = 300, crateDropChance = 0.75f, keyDropChance = 0.45f });
            AllMaps.Add(new MapDataInfo { mapId = "bhop_cyber_sky", mapName = "bhop_cyber_sky", description = "Futuristic neon sky platforms with speed boosters & long gap jumps.", difficulty = "Hard", coinReward = 500, crateDropChance = 0.90f, keyDropChance = 0.60f });
            AllMaps.Add(new MapDataInfo { mapId = "bhop_dust_temple", mapName = "bhop_dust_temple", description = "Warm sandstone ruins, forgiving gaps and a flowing beginner route.", difficulty = "Easy", coinReward = 280, crateDropChance = 0.55f, keyDropChance = 0.30f });
            AllMaps.Add(new MapDataInfo { mapId = "bhop_neon_nights", mapName = "bhop_neon_nights", description = "A luminous spiral course with moving blocks, boosts and laser sweepers.", difficulty = "Medium / Hard", coinReward = 480, crateDropChance = 0.78f, keyDropChance = 0.48f });
            AllMaps.Add(new MapDataInfo { mapId = "bhop_icebound", mapName = "bhop_icebound", description = "Wide frozen slaloms that reward controlled air-strafing and momentum.", difficulty = "Medium", coinReward = 380, crateDropChance = 0.65f, keyDropChance = 0.38f });
            AllMaps.Add(new MapDataInfo { mapId = "bhop_lava_core", mapName = "bhop_lava_core", description = "Rising volcanic stairs, bounce pads and rotating lethal beams.", difficulty = "Hard", coinReward = 560, crateDropChance = 0.86f, keyDropChance = 0.55f });
            AllMaps.Add(new MapDataInfo { mapId = "bhop_void_runner", mapName = "bhop_void_runner", description = "Small precision platforms drifting through a hostile purple void.", difficulty = "Very Hard", coinReward = 680, crateDropChance = 0.94f, keyDropChance = 0.66f });
            AllMaps.Add(new MapDataInfo { mapId = "bhop_sakura_rooftops", mapName = "bhop_sakura_rooftops", description = "Flowing rooftop lines with pink beacons, long arcs and bounce transfers.", difficulty = "Medium", coinReward = 420, crateDropChance = 0.70f, keyDropChance = 0.42f });
            AllMaps.Add(new MapDataInfo { mapId = "bhop_industrial_rush", mapName = "bhop_industrial_rush", description = "Fast lane changes through moving machinery and warning lasers.", difficulty = "Hard", coinReward = 540, crateDropChance = 0.84f, keyDropChance = 0.52f });
            AllMaps.Add(new MapDataInfo { mapId = "bhop_final_ascent", mapName = "bhop_final_ascent", description = "The championship climb: narrow blocks, vertical transfers and every mechanic.", difficulty = "Expert", coinReward = 850, crateDropChance = 1.0f, keyDropChance = 0.82f });
            AllMaps.Add(new MapDataInfo { mapId = "bhop_freeplay_arena", mapName = "bhop_freeplay_arena", description = "A huge no-timer playground with speed lanes, ramps, bounce pads and trick platforms.", difficulty = "Freeplay", coinReward = 0, crateDropChance = 0f, keyDropChance = 0f, isFreeplay = true });
        }

        public void LoadData()
        {
            string json = PlayerPrefs.GetString("BhopSaveData", "");
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    SaveData = JsonUtility.FromJson<PlayerSaveData>(json);
                }
                catch
                {
                    SaveData = new PlayerSaveData();
                }
            }
            else
            {
                SaveData = new PlayerSaveData();
            }

            if (SaveData.ownedItemIds == null || SaveData.ownedItemIds.Count == 0)
            {
                SaveData.ownedItemIds = new List<string> { "knife_classic_default", "glove_default" };
            }
            if (SaveData.mapRecords == null) SaveData.mapRecords = new List<MapRecordInfo>();
            foreach (MapRecordInfo record in SaveData.mapRecords)
            {
                // Old saves only contained bestTimeSeconds. Keep that PB and
                // migrate it into the richer records screen without data loss.
                if (record.bestTimeSeconds > 0f && record.completionCount <= 0)
                    record.completionCount = 1;
            }
            if (string.IsNullOrEmpty(SaveData.equippedKnifeId))
            {
                SaveData.equippedKnifeId = "knife_classic_default";
            }
            if (string.IsNullOrEmpty(SaveData.equippedGloveId))
            {
                SaveData.equippedGloveId = "glove_default";
            }
        }

        public void Save()
        {
            string json = JsonUtility.ToJson(SaveData);
            PlayerPrefs.SetString("BhopSaveData", json);
            PlayerPrefs.Save();
            OnDataUpdated?.Invoke();
        }

        public CSItemInfo GetItemById(string id)
        {
            return AllItems.Find(k => k.id == id) ?? AllItems[0];
        }

        public KnifeDataInfo GetEquippedKnife()
        {
            var item = GetItemById(SaveData.equippedKnifeId);
            if (item is KnifeDataInfo k) return k;
            return new KnifeDataInfo { id = "knife_classic_default", name = "Classic Knife", knifeType = KnifeType.Classic, skin = KnifeSkin.Default };
        }

        public CSItemInfo GetEquippedGlove()
        {
            return GetItemById(SaveData.equippedGloveId);
        }

        public void EquipItem(string itemId)
        {
            if (!SaveData.ownedItemIds.Contains(itemId)) return;

            var item = GetItemById(itemId);
            if (item.category == ItemCategory.Knife)
            {
                SaveData.equippedKnifeId = itemId;
            }
            else if (item.category == ItemCategory.Glove)
            {
                SaveData.equippedGloveId = itemId;
            }
            Save();
        }

        public void AddCoins(int amount)
        {
            SaveData.coins = Mathf.Max(0, SaveData.coins + amount);
            Save();
        }

        public bool SpendCoins(int amount)
        {
            if (SaveData.coins >= amount)
            {
                SaveData.coins -= amount;
                Save();
                return true;
            }
            return false;
        }

        public void AddCrates(int count)
        {
            SaveData.ownedCratesCount += count;
            Save();
        }

        public void AddKeys(int count)
        {
            SaveData.ownedKeysCount += count;
            Save();
        }

        public void AddItemToInventory(string itemId)
        {
            if (!SaveData.ownedItemIds.Contains(itemId))
            {
                SaveData.ownedItemIds.Add(itemId);
                Save();
            }
        }

        public float GetMapBestTime(string mapId)
        {
            var record = GetMapRecord(mapId);
            return record != null ? record.bestTimeSeconds : 0f;
        }

        public MapRecordInfo GetMapRecord(string mapId)
        {
            return SaveData.mapRecords.Find(r => r.mapId == mapId);
        }

        public bool RecordMapRun(
            string mapId,
            float timeSeconds,
            int score,
            float topSpeedUnits,
            float averageSpeedUnits,
            int jumpCount,
            int perfectHopChain,
            int falls,
            out bool isNewHighScore)
        {
            MapRecordInfo record = GetMapRecord(mapId);
            bool isNewBestTime = record == null ||
                record.bestTimeSeconds <= 0f ||
                timeSeconds < record.bestTimeSeconds;

            if (record == null)
            {
                record = new MapRecordInfo { mapId = mapId };
                SaveData.mapRecords.Add(record);
            }

            isNewHighScore = score > record.bestScore;
            record.completionCount++;
            record.lastTimeSeconds = timeSeconds;
            record.lastScore = score;
            record.bestScore = Mathf.Max(record.bestScore, score);
            record.bestTopSpeedUnits = Mathf.Max(record.bestTopSpeedUnits, topSpeedUnits);
            record.bestPerfectHopChain = Mathf.Max(record.bestPerfectHopChain, perfectHopChain);

            if (isNewBestTime)
            {
                record.bestTimeSeconds = timeSeconds;
                record.bestAverageSpeedUnits = averageSpeedUnits;
                record.bestJumpCount = jumpCount;
                record.bestFalls = falls;
            }

            Save();
            return isNewBestTime;
        }
    }
}
