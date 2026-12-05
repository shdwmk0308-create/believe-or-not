using System.Collections.Generic;
using LieGame.Game;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LieGame.EditorTools
{
    public static class SceneEdit
    {
        public static GameObject Find(Scene scene, string path)
        {
            string[] parts = path.Split('/');
            GameObject current = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == parts[0])
                {
                    current = root;
                    break;
                }
            }
            for (int i = 1; i < parts.Length && current != null; i++)
            {
                current = Child(current, parts[i]);
            }
            return current;
        }

        public static GameObject Child(GameObject parent, string name)
        {
            if (parent == null)
            {
                return null;
            }
            Transform transform = parent.transform;
            for (int i = 0; i < transform.childCount; i++)
            {
                if (transform.GetChild(i).name == name)
                {
                    return transform.GetChild(i).gameObject;
                }
            }
            return null;
        }

        public static GameObject Root(Scene scene, string name, out bool wasCreated)
        {
            GameObject found = Find(scene, name);
            wasCreated = found == null;
            if (found != null)
            {
                return found;
            }
            GameObject gameObject = new GameObject(name);
            SceneManager.MoveGameObjectToScene(gameObject, scene);
            Undo.RegisterCreatedObjectUndo(gameObject, "Create " + name);
            return gameObject;
        }

        public static GameObject EnsurePath(Scene scene, string path, out bool wasCreated)
        {
            string[] parts = path.Split('/');
            GameObject current = Root(scene, parts[0], out wasCreated);
            for (int i = 1; i < parts.Length; i++)
            {
                current = EnsureChild(current, parts[i], out wasCreated);
            }
            return current;
        }

        public static GameObject EnsureChild(GameObject parent, string name, out bool wasCreated)
        {
            GameObject found = Child(parent, name);
            wasCreated = found == null;
            if (found != null)
            {
                return found;
            }
            GameObject gameObject = parent.GetComponent<RectTransform>() != null ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
            Undo.RegisterCreatedObjectUndo(gameObject, "Create " + name);
            gameObject.transform.SetParent(parent.transform, false);
            gameObject.layer = parent.layer;
            return gameObject;
        }

        public static T Get<T>(GameObject gameObject) where T : Component
        {
            T component = gameObject.GetComponent<T>();
            return component != null ? component : Undo.AddComponent<T>(gameObject);
        }

        public static void Ref(Object target, string property, Object value, bool shouldOverwrite = false)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty serializedProperty = serialized.FindProperty(property);
            if (serializedProperty == null)
            {
                Debug.LogError($"Property '{property}' not found on {target.GetType().Name} '{target.name}'");
                return;
            }
            if (!shouldOverwrite && serializedProperty.objectReferenceValue != null && IsSameScene(target, serializedProperty.objectReferenceValue))
            {
                return;
            }
            serializedProperty.objectReferenceValue = value;
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }

        public static void Refs(Object target, string property, IReadOnlyList<Object> values, bool shouldOverwrite = false)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty serializedProperty = serialized.FindProperty(property);
            if (serializedProperty == null)
            {
                Debug.LogError($"Property '{property}' not found on {target.GetType().Name} '{target.name}'");
                return;
            }
            bool isComplete = serializedProperty.arraySize == values.Count;
            for (int i = 0; isComplete && i < serializedProperty.arraySize; i++)
            {
                Object current = serializedProperty.GetArrayElementAtIndex(i).objectReferenceValue;
                isComplete = current != null && IsSameScene(target, current);
            }
            if (isComplete && !shouldOverwrite)
            {
                return;
            }
            serializedProperty.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
            {
                serializedProperty.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }

        public static void Value(Object target, string property, object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty serializedProperty = serialized.FindProperty(property);
            if (serializedProperty == null)
            {
                Debug.LogError($"Property '{property}' not found on {target.GetType().Name} '{target.name}'");
                return;
            }
            switch (value)
            {
                case int i:
                    serializedProperty.intValue = i;
                    break;
                case float f:
                    serializedProperty.floatValue = f;
                    break;
                case bool b:
                    serializedProperty.boolValue = b;
                    break;
                case string s:
                    serializedProperty.stringValue = s;
                    break;
                case Color c:
                    serializedProperty.colorValue = c;
                    break;
                case Vector2 v:
                    serializedProperty.vector2Value = v;
                    break;
            }
            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
        }

        public static void Rect(GameObject gameObject, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = Get<RectTransform>(gameObject);
            Undo.RecordObject(rect, "Layout");
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Stretch(GameObject gameObject, float inset = 0f)
        {
            Rect(gameObject, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-inset * 2f, -inset * 2f));
        }

        public static int RemoveMissingScripts(Scene scene)
        {
            int removed = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                {
                    removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(transform.gameObject);
                }
            }
            return removed;
        }

        public static LocalizedLabel Label(GameObject gameObject, string id, DialogueHub hub)
        {
            TMP_Text text = gameObject.GetComponent<TMP_Text>();
            LocalizedLabel label = Get<LocalizedLabel>(gameObject);
            Value(label, "textId", id);
            Ref(label, "label", text, true);
            Ref(label, "hub", hub, true);
            if (text != null && hub != null && hub.Texts != null && hub.Texts.Contains(id))
            {
                string preview = hub.Texts.Get(id, LieGame.Core.Language.Russian);
                if (text.text != preview)
                {
                    Undo.RecordObject(text, "Preview text");
                    text.text = preview;
                    EditorUtility.SetDirty(text);
                }
            }
            return label;
        }

        public static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static bool ClearMissing(Object target, string property)
        {
            if (target == null)
            {
                return false;
            }
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty serializedProperty = serialized.FindProperty(property);
            if (serializedProperty == null || serializedProperty.objectReferenceValue != null)
            {
                return false;
            }
            serializedProperty.objectReferenceValue = null;
            if (!serialized.ApplyModifiedPropertiesWithoutUndo())
            {
                return false;
            }
            EditorUtility.SetDirty(target);
            return true;
        }

        public static T Asset<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                Debug.LogError("Asset not found: " + path);
            }
            return asset;
        }

        private static bool IsSameScene(Object owner, Object value)
        {
            Component ownerComponent = owner as Component;
            GameObject valueObject = value is Component c ? c.gameObject : value as GameObject;
            if (ownerComponent == null || valueObject == null)
            {
                return true;
            }
            return !valueObject.scene.IsValid() || valueObject.scene == ownerComponent.gameObject.scene;
        }
    }
}
