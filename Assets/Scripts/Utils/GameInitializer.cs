using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using BhopGame.Core;
using BhopGame.Audio;
using BhopGame.Shop;
using BhopGame.Maps;
using BhopGame.Weapons;
using BhopGame.Player;
using BhopGame.UI;
using BhopGame.Online;

namespace BhopGame.Utils
{
    public class GameInitializer : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInitializeGame()
        {
            GameObject managerRoot = GameObject.Find("[GAME_MANAGERS]");
            if (managerRoot == null)
            {
                managerRoot = new GameObject("[GAME_MANAGERS]");
                DontDestroyOnLoad(managerRoot);
            }

            // 1. Data & Audio Managers
            if (PlayerDataManager.Instance == null) managerRoot.AddComponent<PlayerDataManager>();
            if (ProceduralAudio.Instance == null) managerRoot.AddComponent<ProceduralAudio>();
            if (ShopManager.Instance == null) managerRoot.AddComponent<ShopManager>();
            if (CaseOpener.Instance == null) managerRoot.AddComponent<CaseOpener>();
            if (GlobalLeaderboardManager.Instance == null) managerRoot.AddComponent<GlobalLeaderboardManager>();

            // 2. Map & Knife Builders
            if (ProceduralKnifeBuilder.Instance == null) managerRoot.AddComponent<ProceduralKnifeBuilder>();
            if (ItemPreviewRenderer.Instance == null) managerRoot.AddComponent<ItemPreviewRenderer>();
            if (BhopMapBuilder.Instance == null) managerRoot.AddComponent<BhopMapBuilder>();

            // 3. UI Controllers
            if (HUDController.Instance == null) managerRoot.AddComponent<HUDController>();
            if (MainMenuUI.Instance == null) managerRoot.AddComponent<MainMenuUI>();

            // 4. Core Game Manager
            if (GameManager.Instance == null) managerRoot.AddComponent<GameManager>();

            // 5. Setup Player Rig
            SetupPlayerRig();

            // 6. Setup Lighting & URP Post Processing Bloom
            SetupEnvironmentLightingAndPostProcessing();

            // 7. Cleanup extra AudioListeners
            CleanupDuplicateAudioListeners();
        }

        private static Camera cam;

        private static void SetupPlayerRig()
        {
            if (BhopPlayerController.Instance != null) return;

            GameObject playerObj = GameObject.Find("BhopPlayer");
            if (playerObj == null)
            {
                playerObj = new GameObject("BhopPlayer");
                playerObj.tag = "Player";
                playerObj.transform.position = new Vector3(0, 1.5f, 0);

                CharacterController cc = playerObj.AddComponent<CharacterController>();
                cc.height = 2.0f;
                cc.radius = 0.5f;
                cc.slopeLimit = 45f;
                cc.stepOffset = 0.3f;

                playerObj.AddComponent<BhopPlayerController>();
            }

            Camera mainCam = Camera.main;
            GameObject camObj = mainCam != null ? mainCam.gameObject : null;

            if (camObj == null)
            {
                camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
            }
            else
            {
                cam = camObj.GetComponent<Camera>();
            }

            camObj.transform.SetParent(playerObj.transform, false);
            camObj.transform.localPosition = new Vector3(0, 1.6f, 0);
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 90f;
            cam.allowHDR = true;

            if (camObj.GetComponent<PlayerCamera>() == null)
            {
                camObj.AddComponent<PlayerCamera>();
            }

            // Enable Post Processing on Camera
            var camData = camObj.GetComponent<UniversalAdditionalCameraData>();
            if (camData == null)
            {
                camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            }
            camData.renderPostProcessing = true;

            if (camObj.transform.Find("ViewmodelFillLight") == null)
            {
                GameObject fillObject = new GameObject("ViewmodelFillLight");
                fillObject.transform.SetParent(camObj.transform, false);
                fillObject.transform.localPosition = new Vector3(0.2f, -0.05f, 0.25f);
                Light fill = fillObject.AddComponent<Light>();
                fill.type = LightType.Point;
                fill.color = new Color(0.72f, 0.84f, 1f);
                fill.intensity = 1.1f;
                fill.range = 3.5f;
                fill.shadows = LightShadows.None;
            }

            KnifeViewModel existingVm = camObj.GetComponentInChildren<KnifeViewModel>();
            if (existingVm == null)
            {
                GameObject vmObj = new GameObject("KnifeViewModelHolder");
                vmObj.transform.SetParent(camObj.transform, false);
                vmObj.transform.localPosition = new Vector3(0.29f, -0.23f, 0.55f);
                vmObj.AddComponent<KnifeViewModel>();
            }
        }

        private static void SetupEnvironmentLightingAndPostProcessing()
        {
            if (RenderSettings.sun == null)
            {
#pragma warning disable 0618
                Light sun = Object.FindObjectOfType<Light>();
#pragma warning restore 0618
                if (sun == null)
                {
                    GameObject lightObj = new GameObject("Directional Light");
                    sun = lightObj.AddComponent<Light>();
                    sun.type = LightType.Directional;
                    sun.intensity = 1.3f;
                    sun.color = new Color(1.0f, 0.95f, 0.85f);
                    lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                }
                RenderSettings.sun = sun;
            }

            RenderSettings.ambientLight = new Color(0.35f, 0.42f, 0.52f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.1f, 0.15f, 0.22f);
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.005f;

            // Setup Global Post-Processing Volume for Bloom Glow & Color Grading
            GameObject volumeObj = GameObject.Find("Global_PostProcessing_Volume");
            if (volumeObj == null)
            {
                volumeObj = new GameObject("Global_PostProcessing_Volume");
                Volume volume = volumeObj.AddComponent<Volume>();
                volume.isGlobal = true;

                VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();

                // Bloom Effect (Neon Glow)
                Bloom bloom = profile.Add<Bloom>(true);
                bloom.threshold.Override(0.85f);
                bloom.intensity.Override(1.4f);
                bloom.scatter.Override(0.7f);

                // Tonemapping (Punchy contrast)
                Tonemapping tonemapping = profile.Add<Tonemapping>(true);
                tonemapping.mode.Override(TonemappingMode.ACES);

                // Vignette
                Vignette vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.18f);
                vignette.smoothness.Override(0.5f);

                ColorAdjustments color = profile.Add<ColorAdjustments>(true);
                color.postExposure.Override(0.08f);
                color.contrast.Override(11f);
                color.saturation.Override(7f);

                ChromaticAberration chromatic = profile.Add<ChromaticAberration>(true);
                chromatic.intensity.Override(0.055f);

                FilmGrain grain = profile.Add<FilmGrain>(true);
                grain.intensity.Override(0.08f);
                grain.response.Override(0.72f);

                volume.profile = profile;
            }
        }

        private static void CleanupDuplicateAudioListeners()
        {
#pragma warning disable 0618
            AudioListener[] listeners = Object.FindObjectsOfType<AudioListener>();
#pragma warning restore 0618
            if (listeners.Length > 1)
            {
                for (int i = 1; i < listeners.Length; i++)
                {
                    Destroy(listeners[i]);
                }
            }
        }
    }
}
