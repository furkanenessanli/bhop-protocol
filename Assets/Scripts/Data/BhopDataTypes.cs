using System;
using System.Collections.Generic;
using UnityEngine;

namespace BhopGame.Data
{
    public enum KnifeType
    {
        Classic,
        Bayonet,
        Karambit,
        Butterfly,
        M9Bayonet,
        FlipKnife
    }

    public enum KnifeSkin
    {
        Default,
        Gold,
        Fade,
        CrimsonWeb,
        Doppler,
        CaseHardened,
        Lore
    }

    public enum GloveType
    {
        Specialist,
        Driver,
        Moto,
        HandWraps
    }

    public enum ItemCategory
    {
        Weapon,
        Glove,
        Knife
    }

    public enum ItemRarity
    {
        Common,      // Blue (Mil-Spec)
        Rare,        // Purple (Restricted)
        Classified,  // Pink (Classified)
        Covert,      // Red (Covert)
        Special      // Gold (Knives & Gloves!)
    }

    [Serializable]
    public class CSItemInfo
    {
        public string id;
        public string name;
        public ItemCategory category;
        public ItemRarity rarity;
        public int priceInCoins;
        public Color primaryColor;
        public Color secondaryColor;
        public string description;

        public static Color GetRarityColor(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return new Color(0.3f, 0.5f, 1f);      // Blue
                case ItemRarity.Rare: return new Color(0.6f, 0.2f, 0.9f);       // Purple
                case ItemRarity.Classified: return new Color(0.9f, 0.2f, 0.6f); // Pink
                case ItemRarity.Covert: return new Color(0.9f, 0.1f, 0.2f);     // Red
                case ItemRarity.Special: return new Color(1f, 0.8f, 0.1f);      // Gold (Knives/Gloves)
                default: return Color.white;
            }
        }
    }

    [Serializable]
    public class KnifeDataInfo : CSItemInfo
    {
        public KnifeType knifeType;
        public KnifeSkin skin;
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int coins = 300;
        public string equippedKnifeId = "knife_classic_default";
        public string equippedGloveId = "glove_default";
        public List<string> ownedItemIds = new List<string> { "knife_classic_default", "glove_default" };
        public int ownedCratesCount;
        public int ownedKeysCount;
        public List<MapRecordInfo> mapRecords = new List<MapRecordInfo>();
    }

    [Serializable]
    public class MapRecordInfo
    {
        public string mapId;
        public float bestTimeSeconds;
        public int bestScore;
        public float bestTopSpeedUnits;
        public float bestAverageSpeedUnits;
        public int bestPerfectHopChain;
        public int bestJumpCount;
        public int bestFalls;
        public int completionCount;
        public float lastTimeSeconds;
        public int lastScore;
    }
}
