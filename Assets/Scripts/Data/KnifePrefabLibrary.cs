using System;
using System.Collections.Generic;
using UnityEngine;

namespace BhopGame.Data
{
    [CreateAssetMenu(menuName = "Bhop Game/Knife Prefab Library")]
    public class KnifePrefabLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string itemId;
            public GameObject prefab;
        }

        public List<Entry> entries = new List<Entry>();

        public GameObject GetPrefab(string itemId)
        {
            Entry entry = entries.Find(candidate => candidate.itemId == itemId);
            return entry != null ? entry.prefab : null;
        }
    }
}
