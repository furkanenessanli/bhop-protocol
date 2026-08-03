using UnityEngine;
using BhopGame.Core;
using BhopGame.Data;
using BhopGame.Audio;

namespace BhopGame.Shop
{
    public class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }

        public const int CASE_PRICE = 150;
        public const int KEY_PRICE = 100;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public bool BuyCrate()
        {
            if (PlayerDataManager.Instance != null && PlayerDataManager.Instance.SpendCoins(CASE_PRICE))
            {
                PlayerDataManager.Instance.AddCrates(1);
                if (ProceduralAudio.Instance != null)
                    ProceduralAudio.Instance.PlaySound("click", 0.8f);
                return true;
            }
            return false;
        }

        public bool BuyKey()
        {
            if (PlayerDataManager.Instance != null && PlayerDataManager.Instance.SpendCoins(KEY_PRICE))
            {
                PlayerDataManager.Instance.AddKeys(1);
                if (ProceduralAudio.Instance != null)
                    ProceduralAudio.Instance.PlaySound("click", 0.8f);
                return true;
            }
            return false;
        }

        public bool BuyKnife(CSItemInfo itemInfo)
        {
            if (PlayerDataManager.Instance == null) return false;

            if (PlayerDataManager.Instance.SaveData.ownedItemIds.Contains(itemInfo.id))
            {
                PlayerDataManager.Instance.EquipItem(itemInfo.id);
                return true;
            }

            if (PlayerDataManager.Instance.SpendCoins(itemInfo.priceInCoins))
            {
                PlayerDataManager.Instance.AddItemToInventory(itemInfo.id);
                PlayerDataManager.Instance.EquipItem(itemInfo.id);

                if (ProceduralAudio.Instance != null)
                    ProceduralAudio.Instance.PlaySound("unbox_win", 0.9f);
                return true;
            }

            return false;
        }
    }
}
