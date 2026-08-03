#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using BhopGame.Data;

namespace BhopGame.EditorTools
{
    [InitializeOnLoad]
    public static class KnifePrefabLibraryBuilder
    {
        private const string ResourceFolder = "Assets/Resources";
        private const string LibraryPath = ResourceFolder + "/KnifePrefabLibrary.asset";

        static KnifePrefabLibraryBuilder()
        {
            EditorApplication.delayCall += EnsureLibrary;
        }

        private static void EnsureLibrary()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!AssetDatabase.IsValidFolder(ResourceFolder))
                AssetDatabase.CreateFolder("Assets", "Resources");

            KnifePrefabLibrary library = AssetDatabase.LoadAssetAtPath<KnifePrefabLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<KnifePrefabLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            library.entries.Clear();
            Add(library, "knife_battle_knife_wood", "Assets/Polyland/Battle_Knife/Prefabs/2K/2K_Knife_Wood.prefab");
            Add(library, "knife_battle_knife_wood_used", "Assets/Polyland/Battle_Knife/Prefabs/2K/2K_Knife_Wood_Used.prefab");
            Add(library, "knife_battle_knife_polymer", "Assets/Polyland/Battle_Knife/Prefabs/2K/2K_Knife_Polymer.prefab");
            for (int i = 11; i <= 20; i++)
            {
                Add(library, "knife_special_dagger_" + i,
                    "Assets/Special Dagger Pack/Prefabs/Dagger_" + i + ".prefab");
            }

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }

        private static void Add(KnifePrefabLibrary library, string itemId, string assetPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return;
            library.entries.Add(new KnifePrefabLibrary.Entry { itemId = itemId, prefab = prefab });
        }
    }
}
#endif
