using System.Collections;
using UnityEngine;
using BhopGame.Data;
using BhopGame.Maps;
using BhopGame.Audio;
using BhopGame.Player;
using BhopGame.UI;
using BhopGame.Online;

namespace BhopGame.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public string CurrentMapId { get; private set; } = "bhop_aztec_classic";
        public float CurrentMapTime { get; private set; } = 0f;
        public bool IsTimerRunning { get; private set; } = false;
        public bool IsFreeplayMode { get; private set; }
        public int CurrentCheckpoint { get; private set; }
        public int TotalCheckpoints { get; private set; } = 3;
        public int Falls { get; private set; }
        public float RunTopSpeed { get; private set; }
        public float RunAverageSpeed => runSampleTime > 0f ? runSpeedTotal / runSampleTime : 0f;
        public int RunBestHopChain { get; private set; }
        public int LastRunScore { get; private set; }
        public string LastCompletedMapId { get; private set; } = "";
        public bool LastRunWasBestTime { get; private set; }
        public bool LastRunWasHighScore { get; private set; }

        private float runSpeedTotal;
        private float runSampleTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            StartCoroutine(InitialSetupRoutine());
        }

        private IEnumerator InitialSetupRoutine()
        {
            yield return new WaitForEndOfFrame();
            LoadMap(CurrentMapId);
        }

        private void Update()
        {
            if (IsTimerRunning && (MainMenuUI.Instance == null || !MainMenuUI.Instance.IsMenuOpen))
            {
                CurrentMapTime += Time.deltaTime;
                BhopPlayerController player = BhopPlayerController.Instance;
                if (player != null)
                {
                    float speed = player.CurrentSpeedUnitsPerSec;
                    RunTopSpeed = Mathf.Max(RunTopSpeed, speed);
                    runSpeedTotal += speed * Time.deltaTime;
                    runSampleTime += Time.deltaTime;
                    RunBestHopChain = Mathf.Max(RunBestHopChain, player.PerfectHopChain);
                }
            }
        }

        public void LoadMap(string mapId)
        {
            CurrentMapId = mapId;
            CurrentMapTime = 0f;
            IsFreeplayMode = mapId == "bhop_freeplay_arena";
            IsTimerRunning = !IsFreeplayMode;
            CurrentCheckpoint = 0;
            Falls = 0;
            RunTopSpeed = 0f;
            RunBestHopChain = 0;
            runSpeedTotal = 0f;
            runSampleTime = 0f;
            LastRunScore = 0;
            LastCompletedMapId = "";
            LastRunWasBestTime = false;
            LastRunWasHighScore = false;

            // Build Map Geometry & Triggers
            if (BhopMapBuilder.Instance != null)
            {
                BhopMapBuilder.Instance.BuildMap(mapId);
            }

            ProceduralAudio.Instance?.SetMapAmbience(mapId);

            // Reset Player Position & Stats
            if (BhopPlayerController.Instance != null)
            {
                BhopPlayerController.Instance.SetCheckpoint(Vector3.up * 1.5f, Quaternion.identity);
                BhopPlayerController.Instance.RespawnAtCheckpoint();
                BhopPlayerController.Instance.ResetJumps();
            }

            if (HUDController.Instance != null)
            {
                HUDController.Instance.ShowNotification(
                    IsFreeplayMode ? "FREEPLAY ARENA - NO TIMER, JUST MOVEMENT" : "MAP LOADED: " + mapId,
                    2.5f);
            }
        }

        public void CompleteMap(string mapId)
        {
            if (!IsTimerRunning) return;
            if (CurrentCheckpoint < TotalCheckpoints)
            {
                HUDController.Instance?.ShowNotification(
                    string.Format("FINISH LOCKED — CHECKPOINT {0}/{1}", CurrentCheckpoint, TotalCheckpoints),
                    1.6f);
                return;
            }
            IsTimerRunning = false;

            float finalTime = CurrentMapTime;

            int baseReward = 250;
            float crateChance = 0.70f;
            float keyChance = 0.40f;
            if (PlayerDataManager.Instance != null)
            {
                var mapInfo = PlayerDataManager.Instance.AllMaps.Find(m => m.mapId == mapId);
                if (mapInfo != null)
                {
                    baseReward = mapInfo.coinReward;
                    crateChance = mapInfo.crateDropChance;
                    keyChance = mapInfo.keyDropChance;
                }
            }

            int chain = BhopPlayerController.Instance != null
                ? Mathf.Max(RunBestHopChain, BhopPlayerController.Instance.PerfectHopChain)
                : RunBestHopChain;
            int jumps = BhopPlayerController.Instance != null
                ? BhopPlayerController.Instance.JumpCount
                : 0;
            LastRunScore = CalculateRunScore(finalTime, baseReward, chain);
            LastCompletedMapId = mapId;
            LastRunWasBestTime = PlayerDataManager.Instance.RecordMapRun(
                mapId,
                finalTime,
                LastRunScore,
                RunTopSpeed,
                RunAverageSpeed,
                jumps,
                chain,
                Falls,
                out bool isNewHighScore);
            LastRunWasHighScore = isNewHighScore;
            GlobalLeaderboardManager.Instance?.SubmitRun(
                mapId,
                LastRunScore,
                finalTime,
                RunTopSpeed,
                RunAverageSpeed,
                jumps,
                chain,
                Falls);

            int cleanRunBonus = Falls == 0 ? Mathf.RoundToInt(baseReward * 0.25f) : 0;
            int chainBonus = Mathf.Min(200, chain * 8);
            int earnedCoins = baseReward + cleanRunBonus + chainBonus;
            PlayerDataManager.Instance.AddCoins(earnedCoins);

            // Roll Case and Key Drops
            bool droppedCase = Random.value < crateChance;
            bool droppedKey = Random.value < keyChance;

            if (droppedCase) PlayerDataManager.Instance.AddCrates(1);
            if (droppedKey) PlayerDataManager.Instance.AddKeys(1);

            if (ProceduralAudio.Instance != null)
                ProceduralAudio.Instance.PlaySound("map_finish", 1.0f);

            // Display Completion Notification
            string dropMsg = "";
            if (droppedCase && droppedKey) dropMsg = "\nDROPPED: +1 Case & +1 Key!";
            else if (droppedCase) dropMsg = "\nDROPPED: +1 Case!";
            else if (droppedKey) dropMsg = "\nDROPPED: +1 Key!";

            string recordMsg = LastRunWasBestTime ? " [NEW BEST TIME!]" :
                LastRunWasHighScore ? " [NEW HIGH SCORE!]" : "";
            string cleanText = Falls == 0 ? " | CLEAN RUN" : " | FALLS: " + Falls;
            string message = string.Format(
                "MAP FINISHED in {0:F2}s!{1}\nSCORE {2:N0} | TOP {3:F0} u/s | AVG {4:F0} u/s\nEARNED: +${5} Coins{6}{7}",
                finalTime, recordMsg, LastRunScore, RunTopSpeed, RunAverageSpeed,
                earnedCoins, cleanText, dropMsg);

            if (HUDController.Instance != null)
            {
                HUDController.Instance.ShowNotification(message, 5.0f);
            }

            // Open Menu after a short delay
            StartCoroutine(ShowMenuAfterDelay(2.5f));
        }

        private int CalculateRunScore(float finalTime, int baseReward, int bestChain)
        {
            int courseScore = baseReward * 5;
            int timeScore = Mathf.RoundToInt(60000f / Mathf.Max(10f, finalTime));
            int speedScore = Mathf.RoundToInt(RunAverageSpeed * 1.2f + RunTopSpeed * 0.55f);
            int chainScore = Mathf.Min(3500, bestChain * 90);
            int cleanScore = Falls == 0 ? 1500 : 0;
            int fallPenalty = Falls * 225;
            return Mathf.Max(0, courseScore + timeScore + speedScore + chainScore + cleanScore - fallPenalty);
        }

        public void ConfigureCourse(int checkpointCount)
        {
            TotalCheckpoints = IsFreeplayMode ? 0 : Mathf.Max(1, checkpointCount);
            CurrentCheckpoint = 0;
        }

        public bool ReachCheckpoint(int stageIndex)
        {
            if (stageIndex <= CurrentCheckpoint) return false;
            if (stageIndex != CurrentCheckpoint + 1)
            {
                HUDController.Instance?.ShowNotification(
                    "CHECKPOINT MISSED — FOLLOW THE COURSE", 1.35f);
                return false;
            }

            CurrentCheckpoint = stageIndex;
            BhopPlayerController player = BhopPlayerController.Instance;
            float speed = player != null ? player.CurrentSpeedUnitsPerSec : 0f;
            int chain = player != null ? player.PerfectHopChain : 0;
            HUDController.Instance?.ShowNotification(
                string.Format("CHECKPOINT {0}/{1}  |  {2:F2}s  |  {3:F0} u/s  |  BHOP x{4}",
                    CurrentCheckpoint, TotalCheckpoints, CurrentMapTime, speed, chain), 1.35f);
            return true;
        }

        public void RegisterFall()
        {
            Falls++;
        }

        private IEnumerator ShowMenuAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (MainMenuUI.Instance != null)
            {
                MainMenuUI.Instance.OpenRecords();
                MainMenuUI.Instance.SetMenuState(true);
            }
        }
    }
}
