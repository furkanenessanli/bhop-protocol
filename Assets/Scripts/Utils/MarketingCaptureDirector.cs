using System;
using System.Collections;
using System.IO;
using UnityEngine;
using BhopGame.Core;
using BhopGame.Player;
using BhopGame.UI;

namespace BhopGame.Utils
{
    /// <summary>Runs a deterministic, real-time tour used only for store screenshots and trailer capture.</summary>
    public sealed class MarketingCaptureDirector : MonoBehaviour
    {
        public event Action CaptureCompleted;

        private Camera captureCamera;
        private Transform playerTransform;
        private CharacterController characterController;
        private BhopPlayerController playerController;
        private PlayerCamera playerCamera;
        private string screenshotDirectory;

        public void Begin(string outputDirectory)
        {
            screenshotDirectory = outputDirectory;
            Directory.CreateDirectory(screenshotDirectory);
            StartCoroutine(CaptureRoutine());
        }

        private IEnumerator CaptureRoutine()
        {
            Screen.SetResolution(1920, 1080, false);
            yield return new WaitForSecondsRealtime(2f);
            CaptureScreenshot("01-main-menu");
            yield return new WaitForSecondsRealtime(1f);

            captureCamera = Camera.main;
            if (captureCamera == null || BhopPlayerController.Instance == null)
            {
                Debug.LogError("Marketing capture could not find the player camera.");
                CaptureCompleted?.Invoke();
                yield break;
            }

            playerTransform = BhopPlayerController.Instance.transform;
            characterController = playerTransform.GetComponent<CharacterController>();
            playerController = playerTransform.GetComponent<BhopPlayerController>();
            playerCamera = captureCamera.GetComponent<PlayerCamera>();

            if (characterController != null) characterController.enabled = false;
            if (playerController != null) playerController.enabled = false;
            if (playerCamera != null) playerCamera.enabled = false;
            MainMenuUI.Instance?.SetMenuState(false);
            if (HUDController.Instance != null) HUDController.Instance.ShowHUD = false;

            yield return CaptureMap("bhop_aztec_classic", "02-aztec-course", 6.5f, 0.18f);
            yield return CaptureMap("bhop_cyber_sky", "03-cyber-sky", 6.5f, 0.25f);
            yield return CaptureMap("bhop_freeplay_arena", "04-freeplay-arena", 6.5f, 0.35f);

            CaptureCompleted?.Invoke();
        }

        private IEnumerator CaptureMap(string mapId, string screenshotName, float duration, float lateralAmount)
        {
            GameManager.Instance?.LoadMap(mapId);
            yield return null;
            yield return new WaitForEndOfFrame();

            GameObject mapRoot = GameObject.Find("MapRoot_" + mapId);
            Bounds bounds = CalculateBounds(mapRoot);
            float length = Mathf.Max(40f, bounds.size.z);
            float startZ = bounds.min.z + Mathf.Min(12f, length * 0.12f);
            float endZ = bounds.max.z - Mathf.Min(12f, length * 0.12f);
            float cameraY = Mathf.Max(bounds.center.y + 4.5f, bounds.max.y + 2.5f);
            Vector3 start = new Vector3(bounds.center.x - bounds.size.x * lateralAmount, cameraY, startZ);
            Vector3 end = new Vector3(bounds.center.x + bounds.size.x * lateralAmount, cameraY, endZ);

            float elapsed = 0f;
            bool screenshotTaken = false;
            while (elapsed < duration)
            {
                float t = Mathf.Clamp01(elapsed / duration);
                float smooth = t * t * (3f - 2f * t);
                playerTransform.position = Vector3.Lerp(start, end, smooth);
                Vector3 lookTarget = Vector3.Lerp(start, end, Mathf.Clamp01(smooth + 0.12f));
                lookTarget.y = bounds.center.y;
                Vector3 lookDirection = lookTarget - captureCamera.transform.position;
                if (lookDirection.sqrMagnitude > 0.01f)
                    captureCamera.transform.rotation = Quaternion.Slerp(
                        captureCamera.transform.rotation,
                        Quaternion.LookRotation(lookDirection.normalized, Vector3.up),
                        Time.unscaledDeltaTime * 3.5f);

                if (!screenshotTaken && t >= 0.50f)
                {
                    CaptureScreenshot(screenshotName);
                    screenshotTaken = true;
                }

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static Bounds CalculateBounds(GameObject root)
        {
            if (root == null) return new Bounds(new Vector3(0f, 2f, 80f), new Vector3(30f, 10f, 160f));
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(root.transform.position, new Vector3(30f, 10f, 160f));

            int firstUsable = -1;
            for (int i = 0; i < renderers.Length; i++)
            {
                Bounds candidate = renderers[i].bounds;
                string objectName = renderers[i].gameObject.name;
                if (objectName.IndexOf("kill", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    candidate.size.x > 160f || candidate.size.z > 160f)
                    continue;
                firstUsable = i;
                break;
            }

            if (firstUsable < 0) return new Bounds(root.transform.position, new Vector3(30f, 10f, 160f));
            Bounds bounds = renderers[firstUsable].bounds;
            for (int i = firstUsable + 1; i < renderers.Length; i++)
            {
                Bounds candidate = renderers[i].bounds;
                string objectName = renderers[i].gameObject.name;
                if (objectName.IndexOf("kill", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    candidate.size.x > 160f || candidate.size.z > 160f)
                    continue;
                bounds.Encapsulate(candidate);
            }
            return bounds;
        }

        private void CaptureScreenshot(string fileName)
        {
            string path = Path.Combine(screenshotDirectory, fileName + ".png");
            ScreenCapture.CaptureScreenshot(path, 1);
            Debug.Log("Captured real gameplay screenshot: " + path);
        }
    }
}
