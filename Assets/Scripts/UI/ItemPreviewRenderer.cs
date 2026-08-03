using System.Collections.Generic;
using UnityEngine;
using BhopGame.Data;
using BhopGame.Weapons;

namespace BhopGame.UI
{
    public class ItemPreviewRenderer : MonoBehaviour
    {
        public static ItemPreviewRenderer Instance { get; private set; }

        private const int PreviewLayer = 31;
        private const int PreviewSize = 256;
        private readonly Dictionary<string, Texture2D> previews = new Dictionary<string, Texture2D>();
        private readonly Queue<KnifeDataInfo> renderQueue = new Queue<KnifeDataInfo>();
        private readonly HashSet<string> queuedItemIds = new HashSet<string>();
        private Camera previewCamera;
        private Light keyLight;
        private Light rimLight;
        private GameObject previewStage;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            BuildPreviewStage();
        }

        private void OnDestroy()
        {
            foreach (Texture2D preview in previews.Values)
            {
                if (preview != null) Destroy(preview);
            }
            previews.Clear();
            renderQueue.Clear();
            queuedItemIds.Clear();

            if (previewStage != null) Destroy(previewStage);
            if (Instance == this) Instance = null;
        }

        public Texture2D GetPreview(CSItemInfo item)
        {
            if (item == null || item.category != ItemCategory.Knife) return null;
            if (previews.TryGetValue(item.id, out Texture2D cached)) return cached;

            KnifeDataInfo knife = item as KnifeDataInfo;
            if (knife == null || ProceduralKnifeBuilder.Instance == null) return null;

            // OnGUI runs while URP owns the active ContextContainer. Calling
            // Camera.Render there makes Unity 6 try to create UniversalCameraData
            // twice. Queue requests and render before the regular camera pass.
            if (queuedItemIds.Add(item.id)) renderQueue.Enqueue(knife);
            return null;
        }

        private void LateUpdate()
        {
            if (renderQueue.Count == 0 || ProceduralKnifeBuilder.Instance == null) return;

            KnifeDataInfo knife = renderQueue.Dequeue();
            queuedItemIds.Remove(knife.id);
            if (previews.ContainsKey(knife.id)) return;

            Texture2D rendered = RenderKnife(knife);
            if (rendered != null) previews[knife.id] = rendered;
        }

        private void BuildPreviewStage()
        {
            previewStage = new GameObject("[ITEM_PREVIEW_STAGE]");
            previewStage.hideFlags = HideFlags.HideAndDontSave;
            previewStage.transform.position = new Vector3(10000f, 10000f, 10000f);

            GameObject cameraObject = new GameObject("PreviewCamera");
            cameraObject.hideFlags = HideFlags.HideAndDontSave;
            cameraObject.transform.SetParent(previewStage.transform, false);
            previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.enabled = false;
            previewCamera.orthographic = true;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.allowHDR = true;
            previewCamera.nearClipPlane = 0.01f;
            previewCamera.farClipPlane = 20f;

            keyLight = CreatePreviewLight("KeyLight", new Color(0.78f, 0.88f, 1f), 2.2f);
            keyLight.transform.localRotation = Quaternion.Euler(28f, -38f, 0f);
            rimLight = CreatePreviewLight("RimLight", new Color(1f, 0.58f, 0.24f), 1.45f);
            rimLight.transform.localRotation = Quaternion.Euler(315f, 145f, 0f);
        }

        private Light CreatePreviewLight(string lightName, Color color, float intensity)
        {
            GameObject lightObject = new GameObject(lightName);
            lightObject.hideFlags = HideFlags.HideAndDontSave;
            lightObject.transform.SetParent(previewStage.transform, false);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            light.cullingMask = 1 << PreviewLayer;
            return light;
        }

        private Texture2D RenderKnife(KnifeDataInfo knife)
        {
            GameObject model = ProceduralKnifeBuilder.Instance.BuildKnifeObject(knife);
            if (model == null) return null;

            model.hideFlags = HideFlags.HideAndDontSave;
            model.transform.SetParent(previewStage.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = GetPreviewRotation(knife);
            model.transform.localScale = Vector3.one;
            SetLayerRecursively(model, PreviewLayer);

            if (!TryGetRendererBounds(model, out Bounds bounds))
            {
                Destroy(model);
                return null;
            }

            Vector3 localCenter = previewStage.transform.InverseTransformPoint(bounds.center);
            float halfWidth = Mathf.Max(0.01f, bounds.extents.x);
            float halfHeight = Mathf.Max(0.01f, bounds.extents.y);
            previewCamera.orthographicSize = Mathf.Max(halfHeight * 1.28f, halfWidth * 1.15f);
            previewCamera.transform.localPosition = localCenter + new Vector3(0f, 0f, -3f);
            previewCamera.transform.localRotation = Quaternion.identity;

            RenderTexture renderTexture = RenderTexture.GetTemporary(
                PreviewSize, PreviewSize, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            previewCamera.targetTexture = renderTexture;
            RenderTexture previous = RenderTexture.active;
            previewCamera.Render();
            RenderTexture.active = renderTexture;

            Texture2D result = new Texture2D(PreviewSize, PreviewSize, TextureFormat.RGBA32, false, false);
            result.name = "Preview_" + knife.id;
            result.ReadPixels(new Rect(0, 0, PreviewSize, PreviewSize), 0, 0);
            result.Apply(false, true);

            previewCamera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(renderTexture);
            Destroy(model);
            return result;
        }

        private static Quaternion GetPreviewRotation(KnifeDataInfo knife)
        {
            string sourceItemId = ProceduralKnifeBuilder.GetSourcePrefabItemId(knife.id);

            if (sourceItemId.StartsWith("knife_battle_knife_"))
            {
                return Quaternion.AngleAxis(-18f, Vector3.forward) *
                    Quaternion.AngleAxis(-90f, Vector3.up) *
                    Quaternion.AngleAxis(12f, Vector3.right);
            }

            if (sourceItemId.StartsWith("knife_special_dagger_"))
            {
                return Quaternion.AngleAxis(-112f, Vector3.forward) *
                    Quaternion.AngleAxis(14f, Vector3.right);
            }

            if (knife.knifeType == KnifeType.Karambit)
            {
                return Quaternion.AngleAxis(122f, Vector3.forward) *
                    Quaternion.AngleAxis(12f, Vector3.right);
            }

            return Quaternion.AngleAxis(58f, Vector3.forward) *
                Quaternion.AngleAxis(12f, Vector3.right);
        }

        private static bool TryGetRendererBounds(GameObject root, out Bounds bounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                bounds = default;
                return false;
            }

            bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return true;
        }

        private static void SetLayerRecursively(GameObject target, int layer)
        {
            target.layer = layer;
            foreach (Transform child in target.transform) SetLayerRecursively(child.gameObject, layer);
        }
    }
}
