using UnityEngine;
using BhopGame.Utils;
using BhopGame.UI;

namespace BhopGame.Player
{
    public class PlayerCamera : MonoBehaviour
    {
        public static PlayerCamera Instance { get; private set; }

        [Header("Sensitivity Settings")]
        public float mouseSensitivity = 2.0f; // Responsive CS 1.6 mouse feel

        [Header("Strafe Roll & Tilt Settings")]
        public float strafeRollAmount = 1.8f;
        public float rollSpeed = 10.0f;

        [Header("FOV Dynamics")]
        public float baseFOV = 90.0f;
        public float maxSpeedFOVBoost = 10.0f;

        [Header("Movement Feedback")]
        public float standingCameraHeight = 1.6f;
        public float crouchingCameraHeight = 1.08f;
        public float landingKickStrength = 0.022f;

        private Transform playerTransform;
        private Camera cam;
        private float xRotation = 0f;
        private float currentRoll = 0f;
        private float landingKick;
        private float shakeAmount;

        public bool IsMouseLocked { get; private set; } = false;

        private void Awake()
        {
            Instance = this;
            cam = GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
        }

        private void Start()
        {
            if (transform.parent != null)
            {
                playerTransform = transform.parent;
            }

            bool menuOpen = MainMenuUI.Instance != null && MainMenuUI.Instance.IsMenuOpen;
            SetMouseLock(!menuOpen);

            if (BhopPlayerController.Instance != null)
            {
                BhopPlayerController.Instance.OnLanded += HandleLanding;
                BhopPlayerController.Instance.OnRespawned += HandleRespawn;
            }
        }

        private void OnDestroy()
        {
            if (BhopPlayerController.Instance != null)
            {
                BhopPlayerController.Instance.OnLanded -= HandleLanding;
                BhopPlayerController.Instance.OnRespawned -= HandleRespawn;
            }
        }

        private void Update()
        {
            bool menuOpen = MainMenuUI.Instance != null && MainMenuUI.Instance.IsMenuOpen;
            if (menuOpen && IsMouseLocked)
            {
                SetMouseLock(false);
            }

            if (!IsMouseLocked) return;

            // Zero-delay direct mouse processing
            float mouseX = BhopInput.GetMouseX() * mouseSensitivity * 0.15f;
            float mouseY = BhopInput.GetMouseY() * mouseSensitivity * 0.15f;

            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -89.5f, 89.5f);

            BhopPlayerController player = BhopPlayerController.Instance;
            float horizontalInput = BhopInput.GetAxisRawHorizontal();
            float speedRollScale = player != null
                ? Mathf.Lerp(0.7f, 1.35f, Mathf.Clamp01(player.CurrentSpeedUnitsPerSec / 700f))
                : 1f;
            float targetRoll = -horizontalInput * strafeRollAmount * speedRollScale;
            currentRoll = Mathf.Lerp(currentRoll, targetRoll, Time.deltaTime * rollSpeed);

            landingKick = Mathf.Lerp(landingKick, 0f, Time.deltaTime * 9f);
            shakeAmount = Mathf.Lerp(shakeAmount, 0f, Time.deltaTime * 12f);
            float shakeX = (Mathf.PerlinNoise(Time.time * 31f, 0.2f) - 0.5f) * shakeAmount;
            float shakeY = (Mathf.PerlinNoise(0.7f, Time.time * 29f) - 0.5f) * shakeAmount;
            transform.localRotation = Quaternion.Euler(xRotation + landingKick + shakeX, shakeY, currentRoll);

            float desiredHeight = player != null && player.IsCrouching
                ? crouchingCameraHeight
                : standingCameraHeight;
            Vector3 cameraPosition = transform.localPosition;
            cameraPosition.y = Mathf.Lerp(cameraPosition.y, desiredHeight - Mathf.Abs(landingKick) * landingKickStrength, Time.deltaTime * 13f);
            transform.localPosition = cameraPosition;

            if (playerTransform != null)
            {
                playerTransform.Rotate(Vector3.up * mouseX);
            }

            if (cam != null && player != null)
            {
                float speed = player.CurrentSpeedUnitsPerSec;
                float speedRatio = Mathf.Clamp01((speed - 250f) / 750f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, baseFOV + speedRatio * maxSpeedFOVBoost, Time.deltaTime * 4f);
            }
        }

        private void HandleLanding(float impactSpeed)
        {
            float impact = Mathf.Clamp01(impactSpeed / 12f);
            landingKick = Mathf.Lerp(1.2f, 5.5f, impact);
            shakeAmount = Mathf.Lerp(0.3f, 1.7f, impact);
        }

        private void HandleRespawn()
        {
            shakeAmount = 1.2f;
            landingKick = 2f;
        }

        public void SetMouseLock(bool locked)
        {
            IsMouseLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
