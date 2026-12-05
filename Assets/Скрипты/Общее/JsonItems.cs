using System;
using System.Collections.Generic;
using UnityEngine;

namespace LieGame.Game
{
    [Serializable]
    public sealed class JsonItems<T>
    {
        [SerializeField] private List<T> items = new List<T>();

        public JsonItems()
        {
        }

        public JsonItems(IEnumerable<T> source)
        {
            items = source != null ? new List<T>(source) : new List<T>();
        }

        public List<T> Items => items ?? new List<T>();

        public static string ToJson(IEnumerable<T> source)
        {
            return JsonUtility.ToJson(new JsonItems<T>(source), true);
        }

        public static List<T> Parse(string json, UnityEngine.Object context)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<T>();
            }
            try
            {
                JsonItems<T> parsed = JsonUtility.FromJson<JsonItems<T>>(json);
                return parsed != null ? parsed.Items : new List<T>();
            }
            catch (ArgumentException exception)
            {
                Debug.LogError($"Cannot parse JSON for '{(context != null ? context.name : typeof(T).Name)}': {exception.Message}", context);
                return new List<T>();
            }
        }
    }

    public static class AssetProblems
    {
        public static void Report(UnityEngine.Object asset, List<string> problems)
        {
            if (asset == null || problems == null)
            {
                return;
            }
            for (int i = 0; i < problems.Count; i++)
            {
                Debug.LogWarning($"'{asset.name}': {problems[i]}", asset);
            }
        }

        public static void MarkDirty(UnityEngine.Object asset)
        {
#if UNITY_EDITOR
            if (asset != null)
            {
                UnityEditor.EditorUtility.SetDirty(asset);
            }
#endif
        }
    }
}
