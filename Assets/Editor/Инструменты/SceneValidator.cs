using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using LieGame.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LieGame.EditorTools
{
    public static class SceneValidator
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const int MaxNestingDepth = 4;

        [MenuItem("Верю-Не верю/Инструменты/Проверить сцены")]
        public static void ValidateBuildScenesMenu()
        {
            List<string> problems = ValidateBuildScenes();
            if (problems.Count == 0)
            {
                Debug.Log("SceneValidator: all build scenes are valid");
            }
            else
            {
                Debug.LogError("SceneValidator:\n" + string.Join("\n", problems));
            }
        }

        public static List<string> ValidateBuildScenes()
        {
            List<string> problems = new List<string>();
            foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            {
                if (!buildScene.enabled)
                {
                    continue;
                }
                Scene scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);
                problems.AddRange(Validate(scene));
            }
            return problems;
        }

        public static List<string> Validate(Scene scene)
        {
            List<string> problems = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                {
                    string path = scene.name + ": " + PathOf(transform);
                    Component[] components = transform.GetComponents<Component>();
                    for (int i = 0; i < components.Length; i++)
                    {
                        Component component = components[i];
                        if (component == null)
                        {
                            problems.Add($"{path}: missing script");
                            continue;
                        }
                        Type type = component.GetType();
                        if (type.Namespace == null || !type.Namespace.StartsWith("LieGame"))
                        {
                            continue;
                        }
                        CheckObject(component, type, type.Name, path, problems, 0);
                        if (component is LocalizedLabel label)
                        {
                            CheckLabel(label, path, problems);
                        }
                    }
                }
            }
            return problems;
        }

        public static string PathOf(Transform transform)
        {
            string path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }
            return path;
        }

        private static void CheckLabel(LocalizedLabel label, string path, List<string> problems)
        {
            if (string.IsNullOrEmpty(label.TextId))
            {
                problems.Add($"{path}: LocalizedLabel has empty text id");
                return;
            }
            UiTexts texts = label.Hub != null ? label.Hub.Texts : null;
            if (texts != null && !texts.Contains(label.TextId))
            {
                problems.Add($"{path}: LocalizedLabel id '{label.TextId}' does not exist in '{texts.name}'");
            }
        }

        private static void CheckObject(object owner, Type type, string ownerName, string path, List<string> problems, int depth)
        {
            if (owner == null || depth > MaxNestingDepth)
            {
                return;
            }
            foreach (FieldInfo field in type.GetFields(Fields))
            {
                if (!IsSerialized(field) || field.IsDefined(typeof(OptionalReferenceAttribute), true))
                {
                    continue;
                }
                object value = field.GetValue(owner);
                Type fieldType = field.FieldType;
                string label = $"{ownerName}.{field.Name}";
                if (typeof(UnityEngine.Object).IsAssignableFrom(fieldType))
                {
                    if (value as UnityEngine.Object == null)
                    {
                        problems.Add($"{path}: {label} is not assigned");
                    }
                    continue;
                }
                Type element = ElementType(fieldType);
                if (element != null && value is IList list)
                {
                    CheckList(list, element, label, path, problems, depth);
                    continue;
                }
                if (IsOwnSerializable(fieldType))
                {
                    CheckObject(value, fieldType, label, path, problems, depth + 1);
                }
            }
        }

        private static void CheckList(IList list, Type element, string label, string path, List<string> problems, int depth)
        {
            for (int i = 0; i < list.Count; i++)
            {
                object item = list[i];
                if (typeof(UnityEngine.Object).IsAssignableFrom(element))
                {
                    if (item as UnityEngine.Object == null)
                    {
                        problems.Add($"{path}: {label}[{i}] is not assigned");
                    }
                }
                else if (IsOwnSerializable(element))
                {
                    CheckObject(item, element, $"{label}[{i}]", path, problems, depth + 1);
                }
            }
        }

        private static bool IsSerialized(FieldInfo field)
        {
            if (field.IsNotSerialized || field.IsStatic)
            {
                return false;
            }
            return field.IsPublic || field.IsDefined(typeof(SerializeField), true);
        }

        private static Type ElementType(Type type)
        {
            if (type.IsArray)
            {
                return type.GetElementType();
            }
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                return type.GetGenericArguments()[0];
            }
            return null;
        }

        private static bool IsOwnSerializable(Type type)
        {
            return type != null && type.Namespace != null && type.Namespace.StartsWith("LieGame") && type.IsDefined(typeof(SerializableAttribute), false) && !type.IsEnum;
        }
    }
}
