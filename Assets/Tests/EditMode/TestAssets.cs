using System.Collections.Generic;
using UnityEngine;

namespace SRPG.Tests
{
    // Creates ScriptableObjects for a test and destroys them afterwards.
    // New instances use the code defaults, which match Project Context v1.4.
    public sealed class TestAssets
    {
        private readonly List<Object> created = new();

        public T Create<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            created.Add(asset);
            return asset;
        }

        public void DestroyAll()
        {
            foreach (Object asset in created)
            {
                if (asset != null)
                    Object.DestroyImmediate(asset);
            }

            created.Clear();
        }
    }
}
