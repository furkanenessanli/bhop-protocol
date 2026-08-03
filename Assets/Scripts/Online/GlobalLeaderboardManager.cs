using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;

namespace BhopGame.Online
{
    public class GlobalLeaderboardManager : MonoBehaviour
    {
        [Serializable]
        public class RunMetadata
        {
            public float time;
            public float topSpeed;
            public float averageSpeed;
            public int jumps;
            public int chain;
            public int falls;
        }

        public class GlobalScoreEntry
        {
            public int rank;
            public string playerId;
            public string playerName;
            public int score;
            public bool isCurrentPlayer;
            public RunMetadata run = new RunMetadata();
        }

        public static GlobalLeaderboardManager Instance { get; private set; }

        public bool IsReady { get; private set; }
        public bool IsLoading { get; private set; }
        public string StatusText { get; private set; } = "GLOBAL SERVICE CONNECTING";
        public string ActiveMapId { get; private set; } = "bhop_aztec_classic";
        public string PlayerName { get; private set; } = "";
        public string ServiceNotification { get; private set; } = "";
        public IReadOnlyList<GlobalScoreEntry> Entries => entries;

        public event Action OnChanged;

        private readonly List<GlobalScoreEntry> entries = new List<GlobalScoreEntry>();
        private Task initializationTask;
        private int requestVersion;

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

        private async void Start()
        {
            await EnsureInitializedAsync();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public Task EnsureInitializedAsync()
        {
            if (IsReady) return Task.CompletedTask;
            if (initializationTask == null) initializationTask = InitializeServicesAsync();
            return initializationTask;
        }

        private async Task InitializeServicesAsync()
        {
            try
            {
                StatusText = "CONNECTING TO GLOBAL LEADERBOARDS";
                OnChanged?.Invoke();

                await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();

                try
                {
                    List<Notification> notifications = await AuthenticationService.Instance.GetNotificationsAsync();
                    if (notifications != null && notifications.Count > 0)
                    {
                        Notification latest = notifications[notifications.Count - 1];
                        ServiceNotification = latest.Message;
                        if (!string.IsNullOrWhiteSpace(latest.CaseId))
                            ServiceNotification += "\nCASE ID: " + latest.CaseId;
                    }
                }
                catch (Exception notificationException)
                {
                    Debug.LogWarning("Player service notification check failed: " + notificationException.Message);
                }

                try
                {
                    PlayerName = await AuthenticationService.Instance.GetPlayerNameAsync(true);
                }
                catch
                {
                    PlayerName = CreateFallbackPlayerName(AuthenticationService.Instance.PlayerId);
                }

                IsReady = true;
                StatusText = "ONLINE — " + PlayerName;
            }
            catch (Exception exception)
            {
                IsReady = false;
                initializationTask = null;
                StatusText = "OFFLINE — LOCAL SCORES AVAILABLE";
                Debug.LogWarning("Global leaderboard connection failed: " + exception.Message);
            }

            OnChanged?.Invoke();
        }

        public async void SubmitRun(
            string mapId,
            int score,
            float time,
            float topSpeed,
            float averageSpeed,
            int jumps,
            int chain,
            int falls)
        {
            await EnsureInitializedAsync();
            if (!IsReady) return;

            try
            {
                RunMetadata metadata = new RunMetadata
                {
                    time = time,
                    topSpeed = topSpeed,
                    averageSpeed = averageSpeed,
                    jumps = jumps,
                    chain = chain,
                    falls = falls
                };

                await LeaderboardsService.Instance.AddPlayerScoreAsync(
                    GetLeaderboardId(mapId),
                    score,
                    new AddPlayerScoreOptions { Metadata = metadata });

                StatusText = "GLOBAL SCORE UPLOADED";
                if (ActiveMapId == mapId) RefreshScores(mapId);
            }
            catch (Exception exception)
            {
                StatusText = GetFriendlyFailure(exception);
                Debug.LogWarning("Global score submission failed: " + exception.Message);
                OnChanged?.Invoke();
            }
        }

        public async void RefreshScores(string mapId)
        {
            ActiveMapId = mapId;
            int thisRequest = ++requestVersion;
            IsLoading = true;
            StatusText = "LOADING GLOBAL RANKINGS";
            OnChanged?.Invoke();

            await EnsureInitializedAsync();
            if (!IsReady || thisRequest != requestVersion)
            {
                IsLoading = false;
                OnChanged?.Invoke();
                return;
            }

            try
            {
                LeaderboardScoresPage page = await LeaderboardsService.Instance.GetScoresAsync(
                    GetLeaderboardId(mapId),
                    new GetScoresOptions
                    {
                        Offset = 0,
                        Limit = 50,
                        IncludeMetadata = true
                    });

                if (thisRequest != requestVersion) return;

                entries.Clear();
                foreach (LeaderboardEntry source in page.Results)
                {
                    RunMetadata metadata = ParseMetadata(source.Metadata);
                    entries.Add(new GlobalScoreEntry
                    {
                        rank = source.Rank + 1,
                        playerId = source.PlayerId,
                        playerName = string.IsNullOrWhiteSpace(source.PlayerName)
                            ? CreateFallbackPlayerName(source.PlayerId)
                            : source.PlayerName,
                        score = Mathf.RoundToInt((float)source.Score),
                        isCurrentPlayer = source.PlayerId == AuthenticationService.Instance.PlayerId,
                        run = metadata
                    });
                }

                StatusText = entries.Count == 0
                    ? "NO GLOBAL RUNS YET — BE THE FIRST"
                    : "GLOBAL TOP 50 — " + entries.Count + " RUNNERS";
            }
            catch (Exception exception)
            {
                entries.Clear();
                StatusText = GetFriendlyFailure(exception);
                Debug.LogWarning("Global score refresh failed: " + exception.Message);
            }
            finally
            {
                IsLoading = false;
                OnChanged?.Invoke();
            }
        }

        public async void UpdatePlayerName(string requestedName)
        {
            string cleanName = string.IsNullOrWhiteSpace(requestedName)
                ? ""
                : requestedName.Trim();
            if (cleanName.Length < 3 || cleanName.Length > 20)
            {
                StatusText = "NAME MUST BE 3–20 CHARACTERS";
                OnChanged?.Invoke();
                return;
            }

            await EnsureInitializedAsync();
            if (!IsReady) return;

            try
            {
                PlayerName = await AuthenticationService.Instance.UpdatePlayerNameAsync(cleanName);
                StatusText = "PLAYER NAME UPDATED — " + PlayerName;
            }
            catch (Exception exception)
            {
                StatusText = "PLAYER NAME COULD NOT BE UPDATED";
                Debug.LogWarning("Player name update failed: " + exception.Message);
            }
            OnChanged?.Invoke();
        }

        private static RunMetadata ParseMetadata(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new RunMetadata();
            try
            {
                return JsonUtility.FromJson<RunMetadata>(json) ?? new RunMetadata();
            }
            catch
            {
                return new RunMetadata();
            }
        }

        private static string GetLeaderboardId(string mapId)
        {
            return mapId;
        }

        private static string GetFriendlyFailure(Exception exception)
        {
            string message = exception.Message.ToLowerInvariant();
            if (message.Contains("not found") || message.Contains("404"))
                return "GLOBAL BOARD SETUP REQUIRED";
            if (message.Contains("network") || message.Contains("timeout"))
                return "OFFLINE — LOCAL SCORES AVAILABLE";
            return "GLOBAL SERVICE UNAVAILABLE";
        }

        private static string CreateFallbackPlayerName(string playerId)
        {
            if (string.IsNullOrEmpty(playerId)) return "BHOP RUNNER";
            int length = Mathf.Min(6, playerId.Length);
            return "RUNNER-" + playerId.Substring(0, length).ToUpperInvariant();
        }
    }
}
