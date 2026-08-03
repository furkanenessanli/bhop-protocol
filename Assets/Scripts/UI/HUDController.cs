using System;
using UnityEngine;
using BhopGame.Core;
using BhopGame.Player;

namespace BhopGame.UI
{
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        public bool ShowHUD { get; set; } = true;
        public string NotificationMessage { get; private set; } = "";

        private float notificationTimer;
        private float notificationDuration;
        private GUIStyle panelStyle;
        private GUIStyle digitStyle;
        private GUIStyle labelStyle;
        private GUIStyle headerStyle;
        private Texture2D crosshairTexture;
        private Texture2D speedLineTexture;

        private void Awake()
        {
            Instance = this;
        }

        public void ShowNotification(string message, float duration = 3f)
        {
            NotificationMessage = message;
            notificationDuration = Mathf.Max(0.1f, duration);
            notificationTimer = notificationDuration;
        }

        private void Update()
        {
            if (notificationTimer > 0f) notificationTimer -= Time.deltaTime;
        }

        private void OnGUI()
        {
            if (!ShowHUD || (MainMenuUI.Instance != null && MainMenuUI.Instance.IsMenuOpen)) return;
            InitializeStyles();

            float scale = Mathf.Max(0.65f, Mathf.Min(Screen.width / 1600f, Screen.height / 900f));
            Matrix4x4 previousMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            DrawSpeedLines(width, height);
            DrawCrosshair(width, height);
            DrawVitals(height);
            DrawSpeedometer(width, height);
            DrawTimer(width);
            DrawControls(width);
            DrawNotification(width, height);

            GUI.matrix = previousMatrix;
        }

        private void InitializeStyles()
        {
            if (panelStyle != null) return;

            panelStyle = new GUIStyle(GUI.skin.box);
            panelStyle.normal.background = CS16UITheme.CreateSolidTexture(new Color(0.035f, 0.065f, 0.045f, 0.90f));
            panelStyle.border = new RectOffset(2, 2, 2, 2);

            digitStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 21,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            digitStyle.normal.textColor = CS16UITheme.ColorHudYellow;

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft
            };
            labelStyle.normal.textColor = CS16UITheme.ColorTextLightGreen;

            headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft
            };
            headerStyle.normal.textColor = CS16UITheme.ColorBrightNeonGreen;

            crosshairTexture = CS16UITheme.CreateSolidTexture(CS16UITheme.ColorBrightNeonGreen);
            speedLineTexture = CS16UITheme.CreateSolidTexture(Color.white);
        }

        private void DrawCrosshair(float width, float height)
        {
            float speed = BhopPlayerController.Instance != null
                ? BhopPlayerController.Instance.CurrentSpeedUnitsPerSec
                : 0f;
            float gap = Mathf.Clamp(4f + Mathf.Max(0f, speed - 250f) * 0.012f, 4f, 17f);
            float centerX = width * 0.5f;
            float centerY = height * 0.5f;
            const float size = 9f;
            const float thickness = 2f;

            GUI.DrawTexture(new Rect(centerX - gap - size, centerY - 1f, size, thickness), crosshairTexture);
            GUI.DrawTexture(new Rect(centerX + gap, centerY - 1f, size, thickness), crosshairTexture);
            GUI.DrawTexture(new Rect(centerX - 1f, centerY - gap - size, thickness, size), crosshairTexture);
            GUI.DrawTexture(new Rect(centerX - 1f, centerY + gap, thickness, size), crosshairTexture);
        }

        private void DrawSpeedLines(float width, float height)
        {
            float speed = BhopPlayerController.Instance != null
                ? BhopPlayerController.Instance.CurrentSpeedUnitsPerSec
                : 0f;
            float intensity = Mathf.Clamp01((speed - 520f) / 650f);
            if (intensity <= 0.01f) return;

            Color previous = GUI.color;
            GUI.color = new Color(0.5f, 0.9f, 1f, intensity * 0.2f);
            for (int i = 0; i < 10; i++)
            {
                float y = (i * 89f + Time.time * (100f + i * 6f)) % height;
                float length = 15f + (i % 4) * 10f;
                float inset = 12f + (i % 3) * 22f;
                GUI.DrawTexture(new Rect(inset, y, 2f, length), speedLineTexture);
                GUI.DrawTexture(new Rect(width - inset, height - y, 2f, length), speedLineTexture);
            }
            GUI.color = previous;
        }

        private void DrawVitals(float height)
        {
            Rect panel = new Rect(20f, height - 72f, 270f, 52f);
            GUI.Box(panel, "", panelStyle);
            GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, 92f, 34f), "+ 100", digitStyle);
            GUI.Label(new Rect(panel.x + 115f, panel.y + 8f, 140f, 34f), "ARMOR 100", digitStyle);
        }

        private void DrawSpeedometer(float width, float height)
        {
            BhopPlayerController player = BhopPlayerController.Instance;
            float speed = player != null ? player.CurrentSpeedUnitsPerSec : 0f;
            int jumps = player != null ? player.JumpCount : 0;
            int chain = player != null ? player.PerfectHopChain : 0;
            float strafe = player != null ? player.StrafeEfficiency * 100f : 0f;
            float gain = player != null ? player.AirSpeedGain : 0f;
            float topSpeed = GameManager.Instance != null ? GameManager.Instance.RunTopSpeed : 0f;
            float averageSpeed = GameManager.Instance != null ? GameManager.Instance.RunAverageSpeed : 0f;

            Rect panel = new Rect(width * 0.5f - 190f, height - 100f, 380f, 82f);
            GUI.Box(panel, "", panelStyle);

            GUIStyle speedStyle = new GUIStyle(digitStyle);
            speedStyle.normal.textColor = speed >= 500f
                ? CS16UITheme.ColorBrightNeonGreen
                : CS16UITheme.ColorHudYellow;
            GUI.Label(new Rect(panel.x + 15f, panel.y + 3f, 350f, 30f),
                string.Format("SPEED {0:F0} u/s", speed), speedStyle);
            GUI.Label(new Rect(panel.x + 15f, panel.y + 31f, 350f, 22f),
                string.Format("BHOP x{0} | STRAFE %{1:F0} | GAIN +{2:F1} | J {3}",
                    chain, strafe, gain, jumps), labelStyle);
            GUI.Label(new Rect(panel.x + 15f, panel.y + 53f, 350f, 22f),
                string.Format("RUN TOP {0:F0} u/s  |  AVG {1:F0} u/s", topSpeed, averageSpeed), labelStyle);
        }

        private void DrawTimer(float width)
        {
            float time = GameManager.Instance != null ? GameManager.Instance.CurrentMapTime : 0f;
            string mapName = GameManager.Instance != null ? GameManager.Instance.CurrentMapId : "bhop_aztec_classic";
            bool isFreeplay = GameManager.Instance != null && GameManager.Instance.IsFreeplayMode;
            float bestTime = PlayerDataManager.Instance != null ? PlayerDataManager.Instance.GetMapBestTime(mapName) : 0f;

            string timeText = FormatTime(time);
            string bestText = bestTime > 0f ? FormatTime(bestTime) : "--:--.---";
            Rect panel = new Rect(width * 0.5f - 190f, 15f, 380f, 76f);
            GUI.Box(panel, "", panelStyle);
            GUI.Label(new Rect(panel.x + 15f, panel.y + 7f, 350f, 22f), mapName.ToUpperInvariant(), headerStyle);
            GUI.Label(new Rect(panel.x + 15f, panel.y + 31f, 195f, 32f), isFreeplay ? "FREEPLAY" : timeText, digitStyle);
            GUI.Label(new Rect(panel.x + 215f, panel.y + 30f, 150f, 20f), isFreeplay ? "NO TIMER" : "PB " + bestText, labelStyle);

            if (GameManager.Instance != null)
            {
                GUI.Label(new Rect(panel.x + 215f, panel.y + 50f, 150f, 20f),
                    isFreeplay ? "TRAIN - SURF - EXPLORE" :
                    string.Format("CP {0}/{1}  |  FALL {2}", GameManager.Instance.CurrentCheckpoint,
                        GameManager.Instance.TotalCheckpoints, GameManager.Instance.Falls), labelStyle);
            }
        }

        private void DrawControls(float width)
        {
            Rect panel = new Rect(width - 225f, 15f, 210f, 133f);
            GUI.Box(panel, "", panelStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 7f, 185f, 20f), "CONTROLS", headerStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 31f, 185f, 18f), "[SPACE] Auto Bhop", labelStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 49f, 185f, 18f), "[A/D] Air Strafe", labelStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 67f, 185f, 18f), "[LMB/RMB] Slash / Stab", labelStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 85f, 185f, 18f), "[F] Knife Inspect", labelStyle);
            GUI.Label(new Rect(panel.x + 12f, panel.y + 103f, 185f, 18f), "[R] Checkpoint", labelStyle);
        }

        private void DrawNotification(float width, float height)
        {
            if (notificationTimer <= 0f || string.IsNullOrEmpty(NotificationMessage)) return;

            float fadeIn = Mathf.Clamp01((notificationDuration - notificationTimer) / 0.14f);
            float fadeOut = Mathf.Clamp01(notificationTimer / 0.22f);
            float alpha = Mathf.Min(fadeIn, fadeOut);
            float slide = (1f - fadeIn) * 22f;

            Color previous = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            Rect panel = new Rect(width * 0.5f - 255f, height * 0.5f - 105f - slide, 510f, 72f);
            GUI.Box(panel, "", panelStyle);
            GUIStyle notificationStyle = new GUIStyle(headerStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 17
            };
            GUI.Label(panel, NotificationMessage, notificationStyle);
            GUI.color = previous;
        }

        private static string FormatTime(float seconds)
        {
            TimeSpan time = TimeSpan.FromSeconds(seconds);
            return string.Format("{0:D2}:{1:D2}.{2:D3}", time.Minutes, time.Seconds, time.Milliseconds);
        }
    }
}
