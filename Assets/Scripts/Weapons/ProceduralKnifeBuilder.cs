using UnityEngine;
using BhopGame.Data;
using BhopGame.Maps;
using System.Collections.Generic;

namespace BhopGame.Weapons
{
    public class ProceduralKnifeBuilder : MonoBehaviour
    {
        public static ProceduralKnifeBuilder Instance { get; private set; }

        private Mesh cachedClassicBladeMesh;
        private Mesh cachedKarambitBladeMesh;
        private Mesh cachedKarambitRingMesh;
        private Mesh cachedHandleMesh;
        private static readonly Dictionary<Material, Material> convertedMaterials =
            new Dictionary<Material, Material>();
        private static readonly Dictionary<Material, Dictionary<KnifeSkin, Material>> skinnedMaterials =
            new Dictionary<Material, Dictionary<KnifeSkin, Material>>();
        private KnifePrefabLibrary prefabLibrary;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public GameObject BuildKnifeObject(KnifeDataInfo knifeInfo)
        {
            // 1. Try Loading Imported FBX Prefab from Assets
            GameObject importedPrefab = TryLoadImportedPrefab(knifeInfo);
            if (importedPrefab != null)
            {
                GameObject knifeInstance = Instantiate(importedPrefab);
                knifeInstance.name = "KnifeModel_" + knifeInfo.id;
                knifeInstance.transform.localScale = Vector3.one;
                PrepareImportedModel(knifeInstance, knifeInfo);
                return knifeInstance;
            }

            // 2. Procedural Mesh Construction
            Material skinMat = CreateSkinMaterial(knifeInfo);
            GameObject knifeObj = new GameObject("KnifeModel_" + knifeInfo.id);

            GameObject bladeObj = new GameObject("Blade");
            bladeObj.transform.SetParent(knifeObj.transform, false);
            MeshFilter bladeMf = bladeObj.AddComponent<MeshFilter>();
            MeshRenderer bladeMr = bladeObj.AddComponent<MeshRenderer>();

            GameObject handleObj = new GameObject("Handle");
            handleObj.transform.SetParent(knifeObj.transform, false);
            MeshFilter handleMf = handleObj.AddComponent<MeshFilter>();
            MeshRenderer handleMr = handleObj.AddComponent<MeshRenderer>();

            switch (knifeInfo.knifeType)
            {
                case KnifeType.Karambit:
                    bladeMf.sharedMesh = GetKarambitBladeMesh();
                    handleMf.sharedMesh = GetStraightHandleMesh();
                    break;
                case KnifeType.Bayonet:
                case KnifeType.M9Bayonet:
                case KnifeType.Butterfly:
                case KnifeType.FlipKnife:
                case KnifeType.Classic:
                default:
                    bladeMf.sharedMesh = GetClassicTacticalBladeMesh();
                    handleMf.sharedMesh = GetStraightHandleMesh();
                    break;
            }

            Material handleMaterial = CreateHandleMaterial();

            bladeMr.sharedMaterial = skinMat;
            handleMr.sharedMaterial = handleMaterial;

            AddProceduralKnifeDetails(knifeObj, knifeInfo, skinMat, handleMaterial);
            knifeObj.transform.localScale = Vector3.one * 1.2f;
            return knifeObj;
        }

        private void AddProceduralKnifeDetails(
            GameObject knifeRoot,
            KnifeDataInfo knifeInfo,
            Material bladeMaterial,
            Material handleMaterial)
        {
            GameObject guard = CreateMeshPart(
                knifeRoot, "Guard", GetStraightHandleMesh(), bladeMaterial,
                new Vector3(0f, 0.015f, 0f),
                Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.16f, 0.22f, 0.72f));

            if (knifeInfo.knifeType == KnifeType.Karambit)
            {
                guard.transform.localScale = new Vector3(0.12f, 0.18f, 0.62f);
                CreateMeshPart(
                    knifeRoot, "FingerRing", GetKarambitRingMesh(), handleMaterial,
                    new Vector3(0f, -0.225f, 0f), Quaternion.identity, Vector3.one);
            }

            // Subtle grip ribs catch the key light and make the procedural fallback
            // read like a manufactured viewmodel instead of a single dark block.
            for (int i = 0; i < 4; i++)
            {
                CreateMeshPart(
                    knifeRoot, "GripRib_" + i, GetStraightHandleMesh(), handleMaterial,
                    new Vector3(0f, -0.045f - (i * 0.043f), 0f),
                    Quaternion.identity,
                    new Vector3(1.12f, 0.075f, 1.12f));
            }
        }

        private static GameObject CreateMeshPart(
            GameObject parent,
            string partName,
            Mesh mesh,
            Material material,
            Vector3 localPosition,
            Quaternion localRotation,
            Vector3 localScale)
        {
            GameObject part = new GameObject(partName);
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = localRotation;
            part.transform.localScale = localScale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part;
        }

        private static void PrepareImportedModel(GameObject knifeInstance, KnifeDataInfo knifeInfo)
        {
            foreach (Collider modelCollider in knifeInstance.GetComponentsInChildren<Collider>(true))
            {
                Destroy(modelCollider);
            }

            // Asset Store prefabs already contain authored textures and material colors.
            // Keep them instead of replacing every material with one flat skin color.
            foreach (Renderer modelRenderer in knifeInstance.GetComponentsInChildren<Renderer>(true))
            {
                modelRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                modelRenderer.receiveShadows = false;

                Material[] sourceMaterials = modelRenderer.sharedMaterials;
                Material[] urpMaterials = new Material[sourceMaterials.Length];
                for (int i = 0; i < sourceMaterials.Length; i++)
                {
                    bool authoredAssetFinish =
                        knifeInfo.id.StartsWith("knife_special_dagger_") ||
                        knifeInfo.id.StartsWith("knife_battle_knife_");
                    urpMaterials[i] = GetMaterialVariant(sourceMaterials[i], knifeInfo.skin, !authoredAssetFinish);
                }
                modelRenderer.sharedMaterials = urpMaterials;
            }
        }

        private static Material GetMaterialVariant(Material source, KnifeSkin skin, bool applySkin)
        {
            Material baseMaterial = ConvertMaterialToURP(source);
            if (!applySkin || skin == KnifeSkin.Default || baseMaterial == null) return baseMaterial;

            if (!skinnedMaterials.TryGetValue(source, out Dictionary<KnifeSkin, Material> variants))
            {
                variants = new Dictionary<KnifeSkin, Material>();
                skinnedMaterials[source] = variants;
            }
            if (variants.TryGetValue(skin, out Material cachedVariant)) return cachedVariant;

            Material variant = new Material(baseMaterial);
            variant.name = baseMaterial.name + "_" + skin;
            Color tint = GetSkinTint(skin);
            if (variant.HasProperty("_BaseColor")) variant.SetColor("_BaseColor", tint);
            if (variant.HasProperty("_Metallic")) variant.SetFloat("_Metallic", skin == KnifeSkin.CrimsonWeb ? 0.65f : 0.92f);
            if (variant.HasProperty("_Smoothness")) variant.SetFloat("_Smoothness", 0.88f);
            variants[skin] = variant;
            return variant;
        }

        private static Color GetSkinTint(KnifeSkin skin)
        {
            switch (skin)
            {
                case KnifeSkin.Gold: return new Color(1f, 0.67f, 0.08f, 1f);
                case KnifeSkin.Fade: return new Color(1f, 0.24f, 0.7f, 1f);
                case KnifeSkin.CrimsonWeb: return new Color(0.72f, 0.035f, 0.045f, 1f);
                case KnifeSkin.Doppler: return new Color(0.22f, 0.12f, 0.92f, 1f);
                case KnifeSkin.CaseHardened: return new Color(0.12f, 0.46f, 1f, 1f);
                case KnifeSkin.Lore: return new Color(0.86f, 0.62f, 0.08f, 1f);
                default: return Color.white;
            }
        }

        private static Material ConvertMaterialToURP(Material source)
        {
            if (source == null) return null;
            if (source.shader != null && source.shader.name.Contains("Universal Render Pipeline"))
            {
                return source;
            }

            if (convertedMaterials.TryGetValue(source, out Material cached))
            {
                return cached;
            }

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) return source;

            Material result = new Material(litShader);
            result.name = source.name + "_URP_Runtime";

            if (source.HasProperty("_Color"))
            {
                result.SetColor("_BaseColor", source.GetColor("_Color"));
            }
            CopyTexture(source, result, "_MainTex", "_BaseMap");
            CopyTexture(source, result, "_BumpMap", "_BumpMap");
            CopyTexture(source, result, "_MetallicGlossMap", "_MetallicGlossMap");
            CopyTexture(source, result, "_OcclusionMap", "_OcclusionMap");
            CopyTexture(source, result, "_EmissionMap", "_EmissionMap");

            if (result.GetTexture("_BumpMap") != null)
            {
                result.EnableKeyword("_NORMALMAP");
            }
            if (result.GetTexture("_MetallicGlossMap") != null)
            {
                result.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            if (result.GetTexture("_EmissionMap") != null)
            {
                result.EnableKeyword("_EMISSION");
            }

            if (source.HasProperty("_Metallic"))
                result.SetFloat("_Metallic", source.GetFloat("_Metallic"));
            if (source.HasProperty("_Glossiness"))
                result.SetFloat("_Smoothness", source.GetFloat("_Glossiness"));
            if (source.HasProperty("_BumpScale"))
                result.SetFloat("_BumpScale", source.GetFloat("_BumpScale"));
            if (source.HasProperty("_OcclusionStrength"))
                result.SetFloat("_OcclusionStrength", source.GetFloat("_OcclusionStrength"));

            convertedMaterials[source] = result;
            return result;
        }

        private static void CopyTexture(Material source, Material target, string sourceName, string targetName)
        {
            if (!source.HasProperty(sourceName) || !target.HasProperty(targetName)) return;

            Texture texture = source.GetTexture(sourceName);
            if (texture == null) return;

            target.SetTexture(targetName, texture);
            target.SetTextureScale(targetName, source.GetTextureScale(sourceName));
            target.SetTextureOffset(targetName, source.GetTextureOffset(sourceName));
        }

        private GameObject TryLoadImportedPrefab(KnifeDataInfo knifeInfo)
        {
            string sourceItemId = GetSourcePrefabItemId(knifeInfo.id);
            if (prefabLibrary == null) prefabLibrary = Resources.Load<KnifePrefabLibrary>("KnifePrefabLibrary");
            GameObject runtimePrefab = prefabLibrary != null ? prefabLibrary.GetPrefab(sourceItemId) : null;
            if (runtimePrefab != null) return runtimePrefab;

#if UNITY_EDITOR
            if (sourceItemId.Contains("battle_knife_wood"))
            {
                if (sourceItemId.Contains("wood_used"))
                {
                    return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Polyland/Battle_Knife/Prefabs/2K/2K_Knife_Wood_Used.prefab");
                }
                return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Polyland/Battle_Knife/Prefabs/2K/2K_Knife_Wood.prefab");
            }
            if (sourceItemId.Contains("battle_knife_polymer"))
            {
                return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Polyland/Battle_Knife/Prefabs/2K/2K_Knife_Polymer.prefab");
            }

            const string daggerPrefix = "knife_special_dagger_";
            if (sourceItemId.StartsWith(daggerPrefix))
            {
                string daggerNumber = sourceItemId.Substring(daggerPrefix.Length);
                return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Special Dagger Pack/Prefabs/Dagger_" + daggerNumber + ".prefab");
            }
#endif
            return null;
        }

        public static string GetSourcePrefabItemId(string itemId)
        {
            switch (itemId)
            {
                case "knife_classic_default": return "knife_battle_knife_polymer";
                case "knife_classic_gold": return "knife_special_dagger_12";
                case "knife_bayonet_fade": return "knife_special_dagger_14";
                case "knife_butterfly_gold": return "knife_special_dagger_18";
                case "knife_m9_doppler": return "knife_special_dagger_20";
                default: return itemId;
            }
        }

        public Material CreateSkinMaterial(KnifeDataInfo knifeInfo)
        {
            switch (knifeInfo.skin)
            {
                case KnifeSkin.Gold:
                    return BhopMapBuilder.CreateURPMaterial(new Color(1.0f, 0.85f, 0.1f), 0.95f, 0.9f);

                case KnifeSkin.Fade:
                    return BhopMapBuilder.CreateURPMaterial(new Color(0.95f, 0.2f, 0.75f), 0.85f, 0.85f, new Color(1.0f, 0.7f, 0.2f));

                case KnifeSkin.CrimsonWeb:
                    return BhopMapBuilder.CreateURPMaterial(new Color(0.75f, 0.05f, 0.05f), 0.6f, 0.7f, new Color(0.1f, 0.0f, 0.0f));

                case KnifeSkin.Doppler:
                    return BhopMapBuilder.CreateURPMaterial(new Color(0.85f, 0.1f, 0.65f), 0.9f, 0.95f, new Color(0.2f, 0.05f, 0.4f));

                case KnifeSkin.CaseHardened:
                    return BhopMapBuilder.CreateURPMaterial(new Color(0.2f, 0.5f, 0.95f), 0.9f, 0.85f, new Color(0.6f, 0.5f, 0.2f));

                case KnifeSkin.Default:
                default:
                    return BhopMapBuilder.CreateURPMaterial(new Color(0.82f, 0.84f, 0.88f), 0.9f, 0.8f);
            }
        }

        private Material CreateHandleMaterial()
        {
            return BhopMapBuilder.CreateURPMaterial(new Color(0.12f, 0.12f, 0.15f), 0.2f, 0.3f);
        }

        private Mesh GetClassicTacticalBladeMesh()
        {
            if (cachedClassicBladeMesh != null) return cachedClassicBladeMesh;

            Mesh mesh = new Mesh();
            mesh.name = "ClassicTacticalBlade";

            Vector3[] vertices = new Vector3[]
            {
                new Vector3(-0.012f, 0f, -0.01f),     new Vector3(0.012f, 0f, -0.01f),
                new Vector3(-0.012f, 0f, 0.04f),      new Vector3(0.012f, 0f, 0.04f),
                new Vector3(-0.010f, 0.35f, -0.008f), new Vector3(0.010f, 0.35f, -0.008f),
                new Vector3(-0.005f, 0.35f, 0.045f),  new Vector3(0.005f, 0.35f, 0.045f),
                new Vector3(0f, 0.46f, 0.02f)
            };

            int[] triangles = new int[]
            {
                0, 2, 1,  1, 2, 3,
                2, 6, 3,  3, 6, 7,
                0, 4, 2,  2, 4, 6,
                1, 3, 5,  3, 7, 5,
                4, 8, 6,  6, 8, 7,
                5, 7, 8,  4, 5, 8,
                0, 1, 4,  1, 5, 4
            };

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            cachedClassicBladeMesh = mesh;
            return cachedClassicBladeMesh;
        }

        private Mesh GetKarambitBladeMesh()
        {
            if (cachedKarambitBladeMesh != null) return cachedKarambitBladeMesh;

            Mesh mesh = new Mesh();
            mesh.name = "KarambitBladeClean";

            Vector3[] vertices = new Vector3[]
            {
                new Vector3(-0.01f, 0f, 0.01f),    new Vector3(0.01f, 0f, 0.01f),
                new Vector3(-0.01f, 0.18f, 0.10f),  new Vector3(0.01f, 0.18f, 0.10f),
                new Vector3(-0.006f, 0.28f, 0.06f), new Vector3(0.006f, 0.28f, 0.06f),
                new Vector3(0f, 0.34f, -0.02f)
            };

            int[] triangles = new int[]
            {
                0, 2, 1,  1, 2, 3,
                2, 4, 3,  3, 4, 5,
                4, 6, 5,  2, 6, 4,
                0, 6, 2,  1, 3, 6
            };

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            cachedKarambitBladeMesh = mesh;
            return cachedKarambitBladeMesh;
        }

        private Mesh GetKarambitRingMesh()
        {
            if (cachedKarambitRingMesh != null) return cachedKarambitRingMesh;

            const int ringSegments = 24;
            const int tubeSegments = 8;
            const float ringRadius = 0.046f;
            const float tubeRadius = 0.009f;

            Vector3[] vertices = new Vector3[ringSegments * tubeSegments];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[ringSegments * tubeSegments * 6];

            for (int ring = 0; ring < ringSegments; ring++)
            {
                float ringAngle = ring * Mathf.PI * 2f / ringSegments;
                float cosRing = Mathf.Cos(ringAngle);
                float sinRing = Mathf.Sin(ringAngle);

                for (int tube = 0; tube < tubeSegments; tube++)
                {
                    float tubeAngle = tube * Mathf.PI * 2f / tubeSegments;
                    float radial = ringRadius + tubeRadius * Mathf.Cos(tubeAngle);
                    int vertexIndex = ring * tubeSegments + tube;
                    vertices[vertexIndex] = new Vector3(
                        radial * cosRing,
                        tubeRadius * Mathf.Sin(tubeAngle),
                        radial * sinRing);
                    uv[vertexIndex] = new Vector2(
                        (float)ring / ringSegments,
                        (float)tube / tubeSegments);

                    int nextRing = (ring + 1) % ringSegments;
                    int nextTube = (tube + 1) % tubeSegments;
                    int triangleIndex = vertexIndex * 6;
                    triangles[triangleIndex] = vertexIndex;
                    triangles[triangleIndex + 1] = nextRing * tubeSegments + tube;
                    triangles[triangleIndex + 2] = nextRing * tubeSegments + nextTube;
                    triangles[triangleIndex + 3] = vertexIndex;
                    triangles[triangleIndex + 4] = nextRing * tubeSegments + nextTube;
                    triangles[triangleIndex + 5] = ring * tubeSegments + nextTube;
                }
            }

            Mesh mesh = new Mesh { name = "KarambitFingerRing" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            cachedKarambitRingMesh = mesh;
            return cachedKarambitRingMesh;
        }

        private Mesh GetStraightHandleMesh()
        {
            if (cachedHandleMesh != null) return cachedHandleMesh;

            Mesh mesh = new Mesh();
            mesh.name = "TacticalHandle";

            Vector3[] vertices = new Vector3[]
            {
                new Vector3(-0.02f, -0.20f, -0.02f), new Vector3(0.02f, -0.20f, -0.02f),
                new Vector3(-0.02f, 0.01f, -0.02f),  new Vector3(0.02f, 0.01f, -0.02f),
                new Vector3(-0.02f, -0.20f, 0.02f),  new Vector3(0.02f, -0.20f, 0.02f),
                new Vector3(-0.02f, 0.01f, 0.02f),   new Vector3(0.02f, 0.01f, 0.02f)
            };

            int[] triangles = new int[]
            {
                0, 2, 1,  1, 2, 3,
                4, 5, 6,  5, 7, 6,
                0, 1, 4,  1, 5, 4,
                1, 3, 5,  3, 7, 5,
                3, 2, 7,  2, 6, 7,
                2, 0, 6,  0, 4, 6
            };

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            cachedHandleMesh = mesh;
            return cachedHandleMesh;
        }
    }
}
