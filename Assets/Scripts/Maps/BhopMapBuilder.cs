using UnityEngine;
using BhopGame.Maps;
using BhopGame.Core;
using System.Collections.Generic;

namespace BhopGame.Maps
{
    public class BhopMapBuilder : MonoBehaviour
    {
        public static BhopMapBuilder Instance { get; private set; }

        private GameObject currentMapRoot;
        private readonly List<Material> currentMapMaterials = new List<Material>();
        private static Texture2D gridTexAztec;
        private static Texture2D gridTexCyber;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            GenerateTextures();
        }

        private static void GenerateTextures()
        {
            if (gridTexAztec != null && gridTexCyber != null) return;

            gridTexAztec = new Texture2D(128, 128);
            Color baseAztec = new Color(0.28f, 0.36f, 0.26f);
            Color borderAztec = new Color(0.18f, 0.24f, 0.16f);
            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    bool isBorder = (x < 6 || x > 122 || y < 6 || y > 122 || x % 32 < 2 || y % 32 < 2);
                    gridTexAztec.SetPixel(x, y, isBorder ? borderAztec : baseAztec);
                }
            }
            gridTexAztec.Apply(false, true);

            gridTexCyber = new Texture2D(128, 128);
            Color baseCyber = new Color(0.08f, 0.12f, 0.22f);
            Color borderCyber = new Color(0.0f, 0.85f, 1.0f);
            for (int y = 0; y < 128; y++)
            {
                for (int x = 0; x < 128; x++)
                {
                    bool isBorder = (x < 4 || x > 123 || y < 4 || y > 123);
                    bool isGrid = (x % 32 < 2 || y % 32 < 2);
                    gridTexCyber.SetPixel(x, y, isBorder ? borderCyber : (isGrid ? new Color(0.0f, 0.4f, 0.6f) : baseCyber));
                }
            }
            gridTexCyber.Apply(false, true);
        }

        public static Material CreateURPMaterial(Color color, float metallic = 0.0f, float smoothness = 0.5f, Color? emission = null, Texture2D tex = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = new Material(shader);
            mat.color = color;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

            if (tex != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
            }
            else if (tex != null && mat.HasProperty("_MainTex"))
            {
                mat.SetTexture("_MainTex", tex);
            }

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }

            return mat;
        }

        public void BuildMap(string mapId)
        {
            if (currentMapRoot != null)
            {
                Destroy(currentMapRoot);
            }
            for (int i = 0; i < currentMapMaterials.Count; i++)
            {
                if (currentMapMaterials[i] != null) Destroy(currentMapMaterials[i]);
            }
            currentMapMaterials.Clear();

            currentMapRoot = new GameObject("MapRoot_" + mapId);

            if (mapId == "bhop_cyber_sky")
            {
                ApplySkybox("Space_AnotherPlanet/AllSky_Space_AnotherPlanet");
                BuildCyberSkyMapExpanded(currentMapRoot);
            }
            else if (mapId == "bhop_aztec_classic")
            {
                ApplySkybox("Cold Night/Cold Night");
                BuildAztecClassicMapExpanded(currentMapRoot);
            }
            else if (mapId == "bhop_freeplay_arena")
            {
                ApplySkybox("Cold Sunset/Cold Sunset");
                BuildFreeplayArena(currentMapRoot);
            }
            else
            {
                BuildGeneratedCourse(currentMapRoot, GetCourseSpec(mapId));
            }
        }

        private Material CreateMapMaterial(Color color, float metallic = 0f, float smoothness = 0.5f,
            Color? emission = null, Texture2D texture = null)
        {
            Material material = CreateURPMaterial(color, metallic, smoothness, emission, texture);
            currentMapMaterials.Add(material);
            return material;
        }

        private void ApplySkybox(string subPath)
        {
            Material runtimeSky = Resources.Load<Material>("AllSkyFree/" + subPath);
            if (runtimeSky != null)
            {
                RenderSettings.skybox = runtimeSky;
                DynamicGI.UpdateEnvironment();
                return;
            }

#if UNITY_EDITOR
            string assetPath = "Assets/AllSkyFree/" + subPath + ".mat";
            Material skyMat = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (skyMat != null)
            {
                RenderSettings.skybox = skyMat;
                DynamicGI.UpdateEnvironment();
                return;
            }
#endif
            // Fallback dynamically search material if in build or runtime
            Material[] allMats = Resources.FindObjectsOfTypeAll<Material>();
            foreach (var m in allMats)
            {
                if (m.name.Contains("AllSky_Space") || m.name.Contains("AllSky_ColdNight"))
                {
                    RenderSettings.skybox = m;
                    DynamicGI.UpdateEnvironment();
                    break;
                }
            }
        }

        private void BuildAztecClassicMapExpanded(GameObject root)
        {
            GameManager.Instance?.ConfigureCourse(2);
            RenderSettings.fogColor = new Color(0.12f, 0.16f, 0.1f);
            RenderSettings.fogDensity = 0.0055f;
            RenderSettings.ambientLight = new Color(0.32f, 0.38f, 0.28f);
            Material stoneMat = CreateMapMaterial(new Color(0.45f, 0.55f, 0.42f), 0.15f, 0.35f, null, gridTexAztec);
            Material startMat = CreateMapMaterial(new Color(0.2f, 0.7f, 0.3f), 0.3f, 0.5f, new Color(0.1f, 0.3f, 0.1f));
            Material finishMat = CreateMapMaterial(new Color(1.0f, 0.8f, 0.1f), 0.9f, 0.9f, new Color(0.8f, 0.5f, 0.0f));
            Material voidMat = CreateMapMaterial(new Color(0.06f, 0.12f, 0.06f), 0.0f, 0.1f);

            CreateBlock(root, "StartPlatform", new Vector3(0, 0, 0), new Vector3(9, 1, 9), startMat);

            CreateKillZone(root, new Vector3(0, -25, 250), new Vector3(600, 2, 800), voidMat);

            Vector3 currentPos = new Vector3(0, 0, 9);

            // STAGE 1: Ancient Ruins (12 Blocks)
            for (int i = 1; i <= 12; i++)
            {
                currentPos += new Vector3(0, (i % 2 == 0 ? 0.35f : -0.25f), 6.0f + (i * 0.3f));
                CreateBlock(root, "Aztec_S1_Block_" + i, currentPos, new Vector3(3.6f, 0.8f, 3.6f), stoneMat);
                if (i == 6) CreateCollectible(root, currentPos + Vector3.up * 1.4f, finishMat);
            }

            CreateCheckpoint(root, currentPos + Vector3.up * 0.5f, 1);

            // STAGE 2: Elevated S-Turn Snake Run (10 Blocks)
            for (int i = 1; i <= 10; i++)
            {
                float angle = i * 0.5f;
                currentPos += new Vector3(Mathf.Sin(angle) * 5.0f, 0.2f, Mathf.Cos(angle) * 5.5f + 3.0f);
                GameObject block = CreateBlock(root, "Aztec_S2_Block_" + i, currentPos, new Vector3(3.2f, 0.8f, 3.2f), stoneMat);
                if (i == 5)
                {
                    OscillatingPlatform mover = block.AddComponent<OscillatingPlatform>();
                    mover.localTravel = new Vector3(2.2f, 0f, 0f);
                    mover.cycleSpeed = 0.8f;
                }
            }

            CreateCheckpoint(root, currentPos + Vector3.up * 0.5f, 2);

            // STAGE 3: High Precision Long Gaps (8 Blocks)
            for (int i = 1; i <= 8; i++)
            {
                currentPos += new Vector3((i % 2 == 0 ? 3.5f : -3.5f), 0.3f, 7.5f + (i * 0.5f));
                CreateBlock(root, "Aztec_S3_Block_" + i, currentPos, new Vector3(2.8f, 0.8f, 2.8f), stoneMat);
                if (i == 2 || i == 6)
                    CreateBoostPad(root, currentPos, Vector3.forward, new Vector3(2.8f, 0.8f, 2.8f), finishMat);
            }

            currentPos += new Vector3(0, 0.8f, 12.0f);
            GameObject finishPad = CreateBlock(root, "FinishPlatform", currentPos, new Vector3(9, 1, 9), finishMat);
            CreateFinishTrigger(finishPad, "bhop_aztec_classic");
            CreateFinishBeacon(root, currentPos + Vector3.up * 2f, new Color(1f, 0.75f, 0.1f));
        }

        private void BuildCyberSkyMapExpanded(GameObject root)
        {
            GameManager.Instance?.ConfigureCourse(2);
            RenderSettings.fogColor = new Color(0.025f, 0.04f, 0.1f);
            RenderSettings.fogDensity = 0.006f;
            RenderSettings.ambientLight = new Color(0.18f, 0.26f, 0.42f);
            Material cyberMat = CreateMapMaterial(new Color(0.12f, 0.18f, 0.35f), 0.9f, 0.85f, null, gridTexCyber);
            Material neonPinkMat = CreateMapMaterial(new Color(0.95f, 0.1f, 0.6f), 0.5f, 0.9f, new Color(0.95f, 0.1f, 0.6f));
            Material neonCyanMat = CreateMapMaterial(new Color(0.0f, 0.85f, 1.0f), 0.5f, 0.9f, new Color(0.0f, 0.85f, 1.0f));

            CreateBlock(root, "CyberStart", new Vector3(0, 0, 0), new Vector3(8, 1, 8), neonCyanMat);

            CreateKillZone(root, new Vector3(0, -30, 300), new Vector3(700, 2, 900), cyberMat);

            Vector3 currentPos = new Vector3(0, 0, 8);

            // STAGE 1: Cyber Grid Blocks (14 Blocks)
            for (int i = 1; i <= 14; i++)
            {
                float xOffset = Mathf.Sin(i * 0.7f) * 4.0f;
                currentPos += new Vector3(xOffset, (i % 3 == 0 ? 0.6f : -0.3f), 6.5f);
                Material blockMat = (i % 2 == 0) ? neonPinkMat : cyberMat;
                CreateBlock(root, "Cyber_S1_Block_" + i, currentPos, new Vector3(3.0f, 0.6f, 3.0f), blockMat);
                if (i == 7 || i == 14)
                    CreateBoostPad(root, currentPos, Vector3.forward, new Vector3(3f, 0.6f, 3f), neonCyanMat);
            }

            CreateCheckpoint(root, currentPos + Vector3.up * 0.5f, 1);

            // STAGE 2: Height Ascent & Moving Gaps (10 Blocks)
            for (int i = 1; i <= 10; i++)
            {
                currentPos += new Vector3((i % 2 == 0 ? -4.5f : 4.5f), 0.8f, 7.0f);
                GameObject block = CreateBlock(root, "Cyber_S2_Block_" + i, currentPos, new Vector3(2.6f, 0.6f, 2.6f), neonPinkMat);
                if (i == 4 || i == 8)
                {
                    OscillatingPlatform mover = block.AddComponent<OscillatingPlatform>();
                    mover.localTravel = new Vector3(i == 4 ? 2f : -2f, 0.8f, 0f);
                    mover.phase = i;
                }
                if (i == 6) CreateSpinnerHazard(root, currentPos + Vector3.up * 1.3f, neonCyanMat, i);
            }

            CreateCheckpoint(root, currentPos + Vector3.up * 0.5f, 2);

            // STAGE 3: High-Speed Booster Run (8 Blocks)
            for (int i = 1; i <= 8; i++)
            {
                currentPos += new Vector3(0, -0.4f, 9.0f + i * 0.8f);
                CreateBlock(root, "Cyber_S3_Block_" + i, currentPos, new Vector3(2.5f, 0.6f, 2.5f), neonCyanMat);
                if (i % 3 == 0)
                    CreateBoostPad(root, currentPos, Vector3.forward, new Vector3(2.5f, 0.6f, 2.5f), neonPinkMat);
            }

            currentPos += new Vector3(0, 1.2f, 14.0f);
            GameObject finishPad = CreateBlock(root, "CyberFinish", currentPos, new Vector3(9, 1, 9), neonCyanMat);
            CreateFinishTrigger(finishPad, "bhop_cyber_sky");
            CreateFinishBeacon(root, currentPos + Vector3.up * 2f, new Color(0f, 0.9f, 1f));
        }

        private void BuildFreeplayArena(GameObject root)
        {
            GameManager.Instance?.ConfigureCourse(0);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.13f, 0.18f, 0.24f);
            RenderSettings.fogDensity = 0.0025f;
            RenderSettings.ambientLight = new Color(0.42f, 0.48f, 0.56f);

            Material floorMaterial = CreateMapMaterial(
                new Color(0.085f, 0.12f, 0.16f), 0.35f, 0.48f, null, gridTexCyber);
            Material wallMaterial = CreateMapMaterial(new Color(0.12f, 0.16f, 0.2f), 0.5f, 0.55f);
            Material cyanMaterial = CreateMapMaterial(
                new Color(0.02f, 0.82f, 1f), 0.55f, 0.86f, new Color(0f, 0.55f, 0.9f));
            Material orangeMaterial = CreateMapMaterial(
                new Color(1f, 0.38f, 0.05f), 0.45f, 0.78f, new Color(0.75f, 0.16f, 0f));
            Material limeMaterial = CreateMapMaterial(
                new Color(0.2f, 1f, 0.35f), 0.4f, 0.8f, new Color(0.08f, 0.7f, 0.16f));

            CreateBlock(root, "ArenaFloor", new Vector3(0f, -0.55f, 0f), new Vector3(132f, 1f, 132f), floorMaterial);
            CreateBlock(root, "SpawnPad", new Vector3(0f, 0.05f, 0f), new Vector3(10f, 0.18f, 10f), limeMaterial);

            CreateBlock(root, "NorthWall", new Vector3(0f, 2.5f, 66f), new Vector3(132f, 6f, 1f), wallMaterial);
            CreateBlock(root, "SouthWall", new Vector3(0f, 2.5f, -66f), new Vector3(132f, 6f, 1f), wallMaterial);
            CreateBlock(root, "EastWall", new Vector3(66f, 2.5f, 0f), new Vector3(1f, 6f, 132f), wallMaterial);
            CreateBlock(root, "WestWall", new Vector3(-66f, 2.5f, 0f), new Vector3(1f, 6f, 132f), wallMaterial);
            CreateKillZone(root, new Vector3(0f, -10f, 0f), new Vector3(180f, 1f, 180f), wallMaterial);

            // Four long acceleration lanes let players practice turns and speed control safely.
            Vector3[] boostPositions =
            {
                new Vector3(-24f, 0f, -48f), new Vector3(-24f, 0f, -25f),
                new Vector3(24f, 0f, 48f), new Vector3(24f, 0f, 25f),
                new Vector3(-48f, 0f, 24f), new Vector3(-25f, 0f, 24f),
                new Vector3(48f, 0f, -24f), new Vector3(25f, 0f, -24f)
            };
            Vector3[] boostDirections =
            {
                Vector3.forward, Vector3.forward, Vector3.back, Vector3.back,
                Vector3.right, Vector3.right, Vector3.left, Vector3.left
            };
            for (int i = 0; i < boostPositions.Length; i++)
                CreateBoostPad(root, boostPositions[i], boostDirections[i], new Vector3(7f, 0.1f, 12f), cyanMaterial);

            // Low ramps and landing decks form a forgiving trick line through the centre.
            CreateArenaRamp(root, "NorthRamp", new Vector3(0f, 1.8f, 24f), new Vector3(12f, 0.8f, 20f), -11f, orangeMaterial);
            CreateArenaRamp(root, "SouthRamp", new Vector3(0f, 1.8f, -24f), new Vector3(12f, 0.8f, 20f), 11f, orangeMaterial);
            CreateArenaRamp(root, "EastRamp", new Vector3(24f, 1.8f, 0f), new Vector3(20f, 0.8f, 12f), 0f, orangeMaterial, -11f);
            CreateArenaRamp(root, "WestRamp", new Vector3(-24f, 1.8f, 0f), new Vector3(20f, 0.8f, 12f), 0f, orangeMaterial, 11f);
            CreateBlock(root, "CentralDeck", new Vector3(0f, 3.8f, 0f), new Vector3(15f, 0.8f, 15f), wallMaterial);

            Vector3[] bouncePositions =
            {
                new Vector3(-48f, 0f, -48f), new Vector3(48f, 0f, -48f),
                new Vector3(-48f, 0f, 48f), new Vector3(48f, 0f, 48f)
            };
            foreach (Vector3 position in bouncePositions)
                CreateBouncePad(root, position, (Vector3.zero - position).normalized,
                    new Vector3(7f, 0.1f, 7f), orangeMaterial);

            // Aerial platform chain for jump, landing and direction-change practice.
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * 38f, 4f + (i % 3) * 1.4f,
                    Mathf.Sin(angle) * 38f);
                GameObject platform = CreateBlock(root, "TrickPlatform_" + i, position,
                    new Vector3(5.5f, 0.6f, 5.5f), i % 2 == 0 ? cyanMaterial : wallMaterial);
                if (i % 4 == 1)
                {
                    OscillatingPlatform mover = platform.AddComponent<OscillatingPlatform>();
                    mover.localTravel = Vector3.up * 2.2f;
                    mover.cycleSpeed = 0.65f + i * 0.03f;
                    mover.phase = i;
                }
                CreateCollectible(root, position + Vector3.up * 1.25f, limeMaterial);
            }

            // Slalom posts make the empty floor useful for mouse/air-strafe drills.
            for (int i = 0; i < 9; i++)
            {
                float x = i % 2 == 0 ? -7f : 7f;
                CreateBlock(root, "SlalomPost_" + i, new Vector3(x, 1.5f, -48f + i * 6f),
                    new Vector3(1.1f, 4f, 1.1f), i % 2 == 0 ? cyanMaterial : orangeMaterial);
            }
        }

        private GameObject CreateArenaRamp(GameObject root, string name, Vector3 position,
            Vector3 scale, float xRotation, Material material, float zRotation = 0f)
        {
            GameObject ramp = CreateBlock(root, name, position, scale, material);
            ramp.transform.rotation = Quaternion.Euler(xRotation, 0f, zRotation);
            return ramp;
        }

        private enum CoursePattern
        {
            Temple,
            NeonSpiral,
            IceSlalom,
            LavaStairs,
            VoidPrecision,
            SakuraRoofs,
            IndustrialLanes,
            FinalAscent
        }

        private class CourseSpec
        {
            public string id;
            public CoursePattern pattern;
            public Color baseColor;
            public Color accentColor;
            public Color hazardColor;
            public Color fogColor;
            public int blockCount;
            public float gap;
            public Vector3 blockSize;
            public int movingEvery;
            public int boostEvery;
            public int bounceEvery;
            public int hazardEvery;
        }

        private static CourseSpec GetCourseSpec(string mapId)
        {
            switch (mapId)
            {
                case "bhop_neon_nights":
                    return new CourseSpec
                    {
                        id = mapId, pattern = CoursePattern.NeonSpiral,
                        baseColor = new Color(0.035f, 0.07f, 0.16f),
                        accentColor = new Color(0f, 0.95f, 1f),
                        hazardColor = new Color(1f, 0.05f, 0.55f),
                        fogColor = new Color(0.015f, 0.025f, 0.08f),
                        blockCount = 32, gap = 6.8f, blockSize = new Vector3(3.15f, 0.65f, 3.15f),
                        movingEvery = 7, boostEvery = 8, bounceEvery = 0, hazardEvery = 10
                    };
                case "bhop_icebound":
                    return new CourseSpec
                    {
                        id = mapId, pattern = CoursePattern.IceSlalom,
                        baseColor = new Color(0.48f, 0.72f, 0.9f),
                        accentColor = new Color(0.8f, 0.96f, 1f),
                        hazardColor = new Color(0.05f, 0.35f, 0.7f),
                        fogColor = new Color(0.58f, 0.72f, 0.82f),
                        blockCount = 29, gap = 7.1f, blockSize = new Vector3(3.3f, 0.55f, 3.3f),
                        movingEvery = 6, boostEvery = 9, bounceEvery = 0, hazardEvery = 0
                    };
                case "bhop_lava_core":
                    return new CourseSpec
                    {
                        id = mapId, pattern = CoursePattern.LavaStairs,
                        baseColor = new Color(0.12f, 0.08f, 0.065f),
                        accentColor = new Color(1f, 0.28f, 0.02f),
                        hazardColor = new Color(1f, 0.04f, 0f),
                        fogColor = new Color(0.13f, 0.025f, 0.01f),
                        blockCount = 31, gap = 6.6f, blockSize = new Vector3(3f, 0.7f, 3f),
                        movingEvery = 0, boostEvery = 10, bounceEvery = 7, hazardEvery = 8
                    };
                case "bhop_void_runner":
                    return new CourseSpec
                    {
                        id = mapId, pattern = CoursePattern.VoidPrecision,
                        baseColor = new Color(0.045f, 0.035f, 0.08f),
                        accentColor = new Color(0.55f, 0.15f, 1f),
                        hazardColor = new Color(0.95f, 0.05f, 0.85f),
                        fogColor = new Color(0.008f, 0.005f, 0.018f),
                        blockCount = 34, gap = 7.8f, blockSize = new Vector3(2.55f, 0.5f, 2.55f),
                        movingEvery = 5, boostEvery = 11, bounceEvery = 0, hazardEvery = 9
                    };
                case "bhop_sakura_rooftops":
                    return new CourseSpec
                    {
                        id = mapId, pattern = CoursePattern.SakuraRoofs,
                        baseColor = new Color(0.22f, 0.12f, 0.24f),
                        accentColor = new Color(1f, 0.48f, 0.72f),
                        hazardColor = new Color(0.55f, 0.08f, 0.22f),
                        fogColor = new Color(0.28f, 0.18f, 0.32f),
                        blockCount = 28, gap = 7f, blockSize = new Vector3(3.6f, 0.65f, 3.6f),
                        movingEvery = 0, boostEvery = 9, bounceEvery = 8, hazardEvery = 0
                    };
                case "bhop_industrial_rush":
                    return new CourseSpec
                    {
                        id = mapId, pattern = CoursePattern.IndustrialLanes,
                        baseColor = new Color(0.19f, 0.21f, 0.22f),
                        accentColor = new Color(1f, 0.72f, 0.05f),
                        hazardColor = new Color(0.85f, 0.08f, 0.04f),
                        fogColor = new Color(0.11f, 0.13f, 0.14f),
                        blockCount = 33, gap = 6.9f, blockSize = new Vector3(3.15f, 0.7f, 3.15f),
                        movingEvery = 6, boostEvery = 7, bounceEvery = 0, hazardEvery = 8
                    };
                case "bhop_final_ascent":
                    return new CourseSpec
                    {
                        id = mapId, pattern = CoursePattern.FinalAscent,
                        baseColor = new Color(0.055f, 0.06f, 0.075f),
                        accentColor = new Color(1f, 0.76f, 0.12f),
                        hazardColor = new Color(1f, 0.16f, 0.05f),
                        fogColor = new Color(0.018f, 0.02f, 0.035f),
                        blockCount = 36, gap = 7.5f, blockSize = new Vector3(2.7f, 0.55f, 2.7f),
                        movingEvery = 4, boostEvery = 9, bounceEvery = 6, hazardEvery = 7
                    };
                case "bhop_dust_temple":
                default:
                    return new CourseSpec
                    {
                        id = "bhop_dust_temple", pattern = CoursePattern.Temple,
                        baseColor = new Color(0.52f, 0.37f, 0.2f),
                        accentColor = new Color(0.95f, 0.68f, 0.25f),
                        hazardColor = new Color(0.36f, 0.12f, 0.03f),
                        fogColor = new Color(0.42f, 0.31f, 0.22f),
                        blockCount = 27, gap = 6.3f, blockSize = new Vector3(3.7f, 0.75f, 3.7f),
                        movingEvery = 0, boostEvery = 10, bounceEvery = 0, hazardEvery = 0
                    };
            }
        }

        private void BuildGeneratedCourse(GameObject root, CourseSpec spec)
        {
            GameManager.Instance?.ConfigureCourse(3);
            switch (spec.pattern)
            {
                case CoursePattern.NeonSpiral:
                case CoursePattern.VoidPrecision:
                case CoursePattern.FinalAscent:
                    ApplySkybox("Space_AnotherPlanet/AllSky_Space_AnotherPlanet");
                    break;
                case CoursePattern.SakuraRoofs:
                    ApplySkybox("Epic_GloriousPink/Epic_GloriousPink");
                    break;
                case CoursePattern.LavaStairs:
                    ApplySkybox("Deep Dusk/Deep Dusk");
                    break;
                case CoursePattern.IceSlalom:
                    ApplySkybox("Overcast Low/AllSky_Overcast4_Low");
                    break;
                default:
                    ApplySkybox("Cold Sunset/Cold Sunset");
                    break;
            }
            ConfigureAtmosphere(spec);

            Material baseMaterial = CreateMapMaterial(spec.baseColor, 0.35f, 0.48f);
            Material accentMaterial = CreateMapMaterial(spec.accentColor, 0.6f, 0.78f, spec.accentColor * 0.65f);
            Material hazardMaterial = CreateMapMaterial(spec.hazardColor, 0.25f, 0.55f, spec.hazardColor * 0.85f);
            Material darkMaterial = CreateMapMaterial(spec.baseColor * 0.3f, 0.1f, 0.25f);

            CreateBlock(root, "StartPlatform", Vector3.zero, new Vector3(9f, 1f, 9f), accentMaterial);
            CreateKillZone(root, new Vector3(0f, -11f, 260f), new Vector3(800f, 2f, 1200f), darkMaterial);

            int firstCheckpoint = spec.blockCount / 3;
            int secondCheckpoint = spec.blockCount * 2 / 3;
            int thirdCheckpoint = spec.blockCount - 2;
            Vector3 lastPosition = Vector3.zero;

            for (int i = 1; i <= spec.blockCount; i++)
            {
                Vector3 position = GetCoursePoint(spec, i);
                Material material = i % 4 == 0 ? accentMaterial : baseMaterial;
                GameObject block = CreateBlock(root, "Route_Block_" + i, position, spec.blockSize, material);

                if (spec.movingEvery > 0 && i % spec.movingEvery == 0)
                {
                    OscillatingPlatform mover = block.AddComponent<OscillatingPlatform>();
                    mover.localTravel = new Vector3(i % 2 == 0 ? 2.4f : -2.4f, spec.pattern == CoursePattern.FinalAscent ? 1.2f : 0f, 0f);
                    mover.cycleSpeed = 0.85f + (i % 3) * 0.17f;
                    mover.phase = i * 0.7f;
                }

                Vector3 nextPosition = GetCoursePoint(spec, Mathf.Min(i + 1, spec.blockCount));
                Vector3 routeDirection = (nextPosition - position).normalized;

                if (spec.boostEvery > 0 && i % spec.boostEvery == 0)
                    CreateBoostPad(root, position, routeDirection, spec.blockSize, accentMaterial);
                if (spec.bounceEvery > 0 && i % spec.bounceEvery == 0)
                    CreateBouncePad(root, position, routeDirection, spec.blockSize, accentMaterial);
                if (spec.hazardEvery > 0 && i % spec.hazardEvery == 0)
                    CreateSpinnerHazard(root, position + Vector3.up * 1.35f, hazardMaterial, i);
                if (i % 5 == 0)
                    CreateCollectible(root, Vector3.Lerp(lastPosition, position, 0.58f) + Vector3.up * 1.2f, accentMaterial);
                if (i % 6 == 0)
                    CreateRouteDecoration(root, position, spec, baseMaterial, accentMaterial);

                if (i == firstCheckpoint) CreateCheckpoint(root, position + Vector3.up * 0.55f, 1);
                if (i == secondCheckpoint) CreateCheckpoint(root, position + Vector3.up * 0.55f, 2);
                if (i == thirdCheckpoint) CreateCheckpoint(root, position + Vector3.up * 0.55f, 3);

                lastPosition = position;
            }

            Vector3 finishPosition = GetCoursePoint(spec, spec.blockCount) + new Vector3(0f, 0.8f, 11f);
            GameObject finish = CreateBlock(root, "FinishPlatform", finishPosition, new Vector3(9f, 1f, 9f), accentMaterial);
            CreateFinishTrigger(finish, spec.id);
            CreateFinishBeacon(root, finishPosition + Vector3.up * 2f, spec.accentColor);
        }

        private static Vector3 GetCoursePoint(CourseSpec spec, int index)
        {
            float z = 9f + index * spec.gap;
            float x;
            float y;

            switch (spec.pattern)
            {
                case CoursePattern.NeonSpiral:
                    x = Mathf.Sin(index * 0.52f) * (5f + index * 0.08f);
                    y = Mathf.Sin(index * 0.34f) * 1.1f + index * 0.09f;
                    break;
                case CoursePattern.IceSlalom:
                    x = Mathf.Sin(index * 0.82f) * 6.4f;
                    y = Mathf.Cos(index * 0.43f) * 0.65f;
                    break;
                case CoursePattern.LavaStairs:
                    x = (index % 4 - 1.5f) * 2.8f;
                    y = index * 0.2f + Mathf.Sin(index) * 0.35f;
                    break;
                case CoursePattern.VoidPrecision:
                    x = (index % 2 == 0 ? 1f : -1f) * (3.5f + (index % 5) * 0.75f);
                    y = Mathf.Sin(index * 0.7f) * 1.4f + index * 0.08f;
                    break;
                case CoursePattern.SakuraRoofs:
                    x = Mathf.Sin(index * 0.46f) * 8f;
                    y = Mathf.Floor(index / 4f) * 0.5f - (index % 4) * 0.18f;
                    break;
                case CoursePattern.IndustrialLanes:
                    x = ((index / 3) % 2 == 0 ? -4.2f : 4.2f) + (index % 3 - 1) * 1.1f;
                    y = (index % 6 == 0 ? 1.1f : 0f) + index * 0.06f;
                    break;
                case CoursePattern.FinalAscent:
                    x = Mathf.Sin(index * 0.78f) * 5.5f;
                    y = index * 0.42f + Mathf.Sin(index * 0.35f) * 0.8f;
                    break;
                case CoursePattern.Temple:
                default:
                    x = Mathf.Sin(index * 0.48f) * 4.2f;
                    y = Mathf.Sin(index * 0.28f) * 0.55f + index * 0.05f;
                    break;
            }

            return new Vector3(x, y, z);
        }

        private static void ConfigureAtmosphere(CourseSpec spec)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = spec.fogColor;
            RenderSettings.fogDensity = spec.pattern == CoursePattern.VoidPrecision ? 0.012f : 0.0065f;
            RenderSettings.ambientLight = Color.Lerp(spec.baseColor, Color.white, 0.28f);
        }

        private void CreateBoostPad(GameObject parent, Vector3 position, Vector3 direction, Vector3 blockSize, Material material)
        {
            GameObject pad = CreateBlock(parent, "SpeedBoost", position + Vector3.up * (blockSize.y * 0.5f + 0.08f),
                new Vector3(blockSize.x * 0.72f, 0.08f, blockSize.z * 0.72f), material);
            pad.transform.rotation = Quaternion.LookRotation(direction.sqrMagnitude > 0.01f ? direction : Vector3.forward);
            pad.GetComponent<BoxCollider>().isTrigger = true;
            SpeedBoostPad boost = pad.AddComponent<SpeedBoostPad>();
            boost.forwardImpulse = 7.5f;
            boost.upwardImpulse = 1.2f;
        }

        private void CreateBouncePad(GameObject parent, Vector3 position, Vector3 direction, Vector3 blockSize, Material material)
        {
            GameObject pad = CreateBlock(parent, "BouncePad", position + Vector3.up * (blockSize.y * 0.5f + 0.1f),
                new Vector3(blockSize.x * 0.65f, 0.1f, blockSize.z * 0.65f), material);
            pad.transform.rotation = Quaternion.LookRotation(direction.sqrMagnitude > 0.01f ? direction : Vector3.forward);
            pad.GetComponent<BoxCollider>().isTrigger = true;
            BouncePad bounce = pad.AddComponent<BouncePad>();
            bounce.verticalSpeed = 9.5f;
            bounce.forwardSpeed = 7f;
        }

        private void CreateSpinnerHazard(GameObject parent, Vector3 position, Material material, int index)
        {
            GameObject pivot = new GameObject("SpinnerHazard_" + index);
            pivot.transform.SetParent(parent.transform, false);
            pivot.transform.position = position;
            RotatingObstacle spinner = pivot.AddComponent<RotatingObstacle>();
            spinner.degreesPerSecond = 72f + index % 4 * 18f;

            GameObject beam = CreateBlock(pivot, "HazardBeam", position, new Vector3(5.8f, 0.16f, 0.22f), material);
            beam.transform.localPosition = Vector3.zero;
            beam.GetComponent<BoxCollider>().isTrigger = true;
            beam.AddComponent<HazardVolume>();
        }

        private void CreateCollectible(GameObject parent, Vector3 position, Material material)
        {
            GameObject coin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coin.name = "RouteCoin";
            coin.transform.SetParent(parent.transform, false);
            coin.transform.position = position;
            coin.transform.localScale = Vector3.one * 0.32f;
            coin.GetComponent<Collider>().isTrigger = true;
            coin.GetComponent<Renderer>().sharedMaterial = material;
            coin.AddComponent<BhopCollectible>();
        }

        private void CreateRouteDecoration(GameObject parent, Vector3 position, CourseSpec spec, Material baseMaterial, Material accentMaterial)
        {
            float side = 7.5f;
            float height = spec.pattern == CoursePattern.FinalAscent ? 5.5f : 3.4f;
            CreateBlock(parent, "Decoration_Left", position + new Vector3(-side, height * 0.5f - 0.5f, 0f),
                new Vector3(0.7f, height, 0.7f), baseMaterial);
            CreateBlock(parent, "Decoration_Right", position + new Vector3(side, height * 0.5f - 0.5f, 0f),
                new Vector3(0.7f, height, 0.7f), baseMaterial);

            GameObject lightObject = new GameObject("RouteLight");
            lightObject.transform.SetParent(parent.transform, false);
            lightObject.transform.position = position + Vector3.up * 3f;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = spec.accentColor;
            light.range = 12f;
            light.intensity = 2.2f;
        }

        private void CreateFinishBeacon(GameObject parent, Vector3 position, Color color)
        {
            GameObject beacon = new GameObject("FinishBeacon");
            beacon.transform.SetParent(parent.transform, false);
            beacon.transform.position = position;
            Light light = beacon.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 22f;
            light.intensity = 4f;
            AddBeaconParticles(beacon, color, 2.4f);
        }

        private void AddBeaconParticles(GameObject parent, Color color, float radius)
        {
            GameObject particleObject = new GameObject("BeaconParticles");
            particleObject.transform.SetParent(parent.transform, false);
            ParticleSystem particles = particleObject.AddComponent<ParticleSystem>();

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.startLifetime = 1.25f;
            main.startSpeed = 0.55f;
            main.startSize = 0.09f;
            main.startColor = new Color(color.r, color.g, color.b, 0.85f);
            main.maxParticles = 80;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 16f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.radiusThickness = 0.15f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            ParticleSystemRenderer particleRenderer = particleObject.GetComponent<ParticleSystemRenderer>();
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.sharedMaterial = CreateMapMaterial(color, 0f, 0.2f, color * 1.6f);
        }

        private GameObject CreateBlock(GameObject parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent.transform, false);
            cube.transform.position = pos;
            cube.transform.localScale = scale;
            if (mat != null)
                cube.GetComponent<Renderer>().sharedMaterial = mat;
            return cube;
        }

        private GameObject CreateKillZone(GameObject parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject killObj = CreateBlock(parent, "KillZoneFloor", pos, scale, mat);
            killObj.GetComponent<BoxCollider>().isTrigger = true;
            killObj.AddComponent<KillZone>();
            return killObj;
        }

        private GameObject CreateCheckpoint(GameObject parent, Vector3 pos, int stageIndex)
        {
            GameObject cp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cp.name = "CheckpointRing";
            cp.transform.SetParent(parent.transform, false);
            cp.transform.position = pos;
            cp.transform.localScale = new Vector3(2.8f, 0.12f, 2.8f);
            cp.GetComponent<Collider>().isTrigger = true;
            Checkpoint checkpoint = cp.AddComponent<Checkpoint>();
            checkpoint.stageIndex = stageIndex;

            Material cpMat = CreateMapMaterial(new Color(0.2f, 0.85f, 1.0f), 0.5f, 0.9f, new Color(0.1f, 0.6f, 0.9f));
            cp.GetComponent<Renderer>().sharedMaterial = cpMat;
            AddBeaconParticles(cp, new Color(0.15f, 0.85f, 1f), 1.2f);
            return cp;
        }

        private void CreateFinishTrigger(GameObject finishPlatform, string mapId)
        {
            GameObject triggerObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            triggerObj.name = "FinishTrigger";
            triggerObj.transform.SetParent(finishPlatform.transform, false);
            triggerObj.transform.localPosition = new Vector3(0, 1.5f, 0);
            triggerObj.transform.localScale = new Vector3(0.8f, 2.0f, 0.8f);
            triggerObj.GetComponent<Collider>().isTrigger = true;
            Destroy(triggerObj.GetComponent<MeshRenderer>());

            FinishZone finish = triggerObj.AddComponent<FinishZone>();
            finish.mapId = mapId;
        }
    }
}
