using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BhopGame.Core;
using BhopGame.Data;
using BhopGame.Audio;

namespace BhopGame.Shop
{
    public class CaseOpener : MonoBehaviour
    {
        public static CaseOpener Instance { get; private set; }

        public event Action<List<CSItemInfo>, int> OnSpinStarted;
        public event Action<float> OnSpinProgress;
        public event Action<CSItemInfo> OnSpinCompleted;

        public bool IsSpinning { get; private set; } = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public bool OpenCase()
        {
            if (IsSpinning) return false;
            if (PlayerDataManager.Instance == null) return false;

            var data = PlayerDataManager.Instance.SaveData;
            if (data.ownedCratesCount < 1 || data.ownedKeysCount < 1)
            {
                return false;
            }

            data.ownedCratesCount--;
            data.ownedKeysCount--;
            PlayerDataManager.Instance.Save();

            List<CSItemInfo> reelItems = GenerateRouletteReel(50, out int winIndex);
            CSItemInfo wonItem = reelItems[winIndex];

            StartCoroutine(SpinRoutine(reelItems, winIndex, wonItem));
            return true;
        }

        private List<CSItemInfo> GenerateRouletteReel(int totalCount, out int winIndex)
        {
            List<CSItemInfo> reel = new List<CSItemInfo>();
            winIndex = 40;

            var allItems = PlayerDataManager.Instance.AllItems;

            for (int i = 0; i < totalCount; i++)
            {
                if (i == winIndex)
                {
                    reel.Add(GetRandomWeightedItem(allItems));
                }
                else
                {
                    reel.Add(allItems[UnityEngine.Random.Range(0, allItems.Count)]);
                }
            }

            return reel;
        }

        private CSItemInfo GetRandomWeightedItem(List<CSItemInfo> catalog)
        {
            float roll = UnityEngine.Random.value;

            // CS:GO Case Odds (Slightly generous Gold drop chance ~4%)
            ItemRarity targetRarity;
            if (roll < 0.04f) targetRarity = ItemRarity.Special;       // 4% Gold (Knives & Gloves!)
            else if (roll < 0.10f) targetRarity = ItemRarity.Covert;   // 6% Red
            else if (roll < 0.25f) targetRarity = ItemRarity.Classified; // 15% Pink
            else if (roll < 0.55f) targetRarity = ItemRarity.Rare;     // 30% Purple
            else targetRarity = ItemRarity.Common;                     // 45% Blue

            var matches = catalog.FindAll(k => k.rarity == targetRarity);
            if (matches.Count > 0)
            {
                return matches[UnityEngine.Random.Range(0, matches.Count)];
            }
            return catalog[UnityEngine.Random.Range(0, catalog.Count)];
        }

        private IEnumerator SpinRoutine(List<CSItemInfo> reelItems, int winIndex, CSItemInfo wonItem)
        {
            IsSpinning = true;
            try { OnSpinStarted?.Invoke(reelItems, winIndex); }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                OnSpinStarted = null;
            }

            float duration = 5.5f;
            float elapsed = 0f;
            float lastTickProgress = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;

                float easedProgress = 1.0f - Mathf.Pow(1.0f - progress, 3.5f);

                try { OnSpinProgress?.Invoke(easedProgress); }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    OnSpinProgress = null;
                }

                if (easedProgress - lastTickProgress > 0.02f)
                {
                    lastTickProgress = easedProgress;
                    if (ProceduralAudio.Instance != null)
                        ProceduralAudio.Instance.PlaySound("tick", 0.4f);
                }

                yield return null;
            }

            PlayerDataManager.Instance.AddItemToInventory(wonItem.id);
            if (ProceduralAudio.Instance != null)
                ProceduralAudio.Instance.PlaySound("unbox_win", 1.0f);

            IsSpinning = false;
            try { OnSpinCompleted?.Invoke(wonItem); }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                OnSpinCompleted = null;
            }
        }
    }
}
