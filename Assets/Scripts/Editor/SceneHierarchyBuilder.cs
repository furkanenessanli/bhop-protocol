using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using BhopGame.Audio;
using BhopGame.Core;
using BhopGame.Maps;
using BhopGame.Online;
using BhopGame.Player;
using BhopGame.Shop;
using BhopGame.UI;
using BhopGame.Weapons;

namespace BhopGame.EditorTools
{
    [InitializeOnLoad]
    public static class SceneHierarchyBuilder
    {
        private const string RequestPath = "Release/.bake-hierarchy-request";

        static SceneHierarchyBuilder()
        {
            if (!File.Exists(RequestPath)) return;
            File.Delete(RequestPath);
            EditorApplication.delayCall += BakeAndBuild;
        }

        [MenuItem("BHOP PROTOCOL/Setup/Bake Runtime Hierarchy Into Scene")]
        public static void BakeHierarchy()
        {
            GameObject managerRoot = GameObject.Find("[GAME_MANAGERS]") ?? new GameObject("[GAME_MANAGERS]");
            Ensure<PlayerDataManager>(managerRoot);
            Ensure<ProceduralAudio>(managerRoot);
            Ensure<ShopManager>(managerRoot);
            Ensure<CaseOpener>(managerRoot);
            Ensure<GlobalLeaderboardManager>(managerRoot);
            Ensure<ProceduralKnifeBuilder>(managerRoot);
            Ensure<ItemPreviewRenderer>(managerRoot);
            Ensure<BhopMapBuilder>(managerRoot);
            Ensure<HUDController>(managerRoot);
            Ensure<MainMenuUI>(managerRoot);
            Ensure<GameManager>(managerRoot);

            GameObject player = GameObject.Find("BhopPlayer") ?? new GameObject("BhopPlayer");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1.5f, 0f);
            CharacterController controller = Ensure<CharacterController>(player);
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 1f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;
            Ensure<BhopPlayerController>(player);

            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                camera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }
            camera.transform.SetParent(player.transform, false);
            camera.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            camera.transform.localRotation = Quaternion.identity;
            camera.nearClipPlane = 0.05f;
            camera.fieldOfView = 90f;
            camera.allowHDR = true;
            Ensure<PlayerCamera>(camera.gameObject);
            UniversalAdditionalCameraData cameraData = Ensure<UniversalAdditionalCameraData>(camera.gameObject);
            cameraData.renderPostProcessing = true;

            Transform holder = camera.transform.Find("KnifeViewModelHolder");
            if (holder == null)
            {
                GameObject holderObject = new GameObject("KnifeViewModelHolder");
                holderObject.transform.SetParent(camera.transform, false);
                holderObject.transform.localPosition = new Vector3(0.29f, -0.23f, 0.55f);
                holder = holderObject.transform;
            }
            Ensure<KnifeViewModel>(holder.gameObject);

            Transform fillTransform = camera.transform.Find("ViewmodelFillLight");
            if (fillTransform == null)
            {
                GameObject fillObject = new GameObject("ViewmodelFillLight");
                fillObject.transform.SetParent(camera.transform, false);
                fillObject.transform.localPosition = new Vector3(0.2f, -0.05f, 0.25f);
                Light fill = fillObject.AddComponent<Light>();
                fill.type = LightType.Point;
                fill.color = new Color(0.72f, 0.84f, 1f);
                fill.intensity = 1.1f;
                fill.range = 3.5f;
                fill.shadows = LightShadows.None;
            }

            GameObject oldVolume = GameObject.Find("Global Volume");
            if (oldVolume != null) oldVolume.name = "Global_PostProcessing_Volume";

            if (GameObject.Find("[RUNTIME_MAP_GENERATED_ON_PLAY]") == null)
            {
                new GameObject("[RUNTIME_MAP_GENERATED_ON_PLAY]");
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("BHOP PROTOCOL runtime hierarchy baked into SampleScene.");
        }

        private static void BakeAndBuild()
        {
            BakeHierarchy();
            EditorApplication.delayCall += OptimizedReleaseBuilder.BuildWindowsRelease;
        }

        private static T Ensure<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }
    }
}
