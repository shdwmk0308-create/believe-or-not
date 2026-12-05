using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LieGame.EditorTools
{
    public static class HierarchyReport
    {
        public static void WriteAll()
        {
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs");
            Directory.CreateDirectory(folder);
            foreach (EditorBuildSettingsScene buildScene in EditorBuildSettings.scenes)
            {
                if (!File.Exists(buildScene.path))
                {
                    continue;
                }
                Scene scene = EditorSceneManager.OpenScene(buildScene.path, OpenSceneMode.Single);
                string file = Path.Combine(folder, "hierarchy_" + scene.name + ".txt");
                File.WriteAllText(file, Describe(scene, true), new UTF8Encoding(false));
                Debug.Log("Hierarchy written: " + file);
            }
            WritePrefab(ToolPaths.CardPrefab);
        }

        public static void WritePrefab(string path)
        {
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs");
            Directory.CreateDirectory(folder);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            StringBuilder builder = new StringBuilder();
            builder.AppendLine(Path.GetFileName(path));
            Append(builder, root.transform, "", true, true);
            PrefabUtility.UnloadPrefabContents(root);
            string file = Path.Combine(folder, "hierarchy_" + Path.GetFileNameWithoutExtension(path) + ".txt");
            File.WriteAllText(file, builder.ToString(), new UTF8Encoding(false));
            Debug.Log("Hierarchy written: " + file);
        }

        public static void WriteCardPrefab()
        {
            WritePrefab(ToolPaths.CardPrefab);
        }

        public static string Describe(Scene scene, bool isDetailed)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine(scene.name + ".unity");
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Append(builder, roots[i].transform, "", i == roots.Length - 1, isDetailed);
            }
            return builder.ToString();
        }

        private static void Append(StringBuilder builder, Transform node, string indent, bool isLast, bool isDetailed)
        {
            builder.Append(indent);
            builder.Append(isLast ? "└── " : "├── ");
            builder.Append(node.name);
            if (!node.gameObject.activeSelf)
            {
                builder.Append(" [off]");
            }
            AppendComponents(builder, node);
            if (isDetailed)
            {
                AppendLayout(builder, node);
            }
            builder.AppendLine();
            string childIndent = indent + (isLast ? "    " : "│   ");
            if (isDetailed)
            {
                AppendFields(builder, node, childIndent);
            }
            for (int i = 0; i < node.childCount; i++)
            {
                Append(builder, node.GetChild(i), childIndent, i == node.childCount - 1, isDetailed);
            }
        }

        private static void AppendComponents(StringBuilder builder, Transform node)
        {
            List<string> components = new List<string>();
            foreach (Component component in node.GetComponents<Component>())
            {
                if (component == null)
                {
                    components.Add("MISSING");
                    continue;
                }
                if (component is Transform)
                {
                    continue;
                }
                components.Add(component.GetType().Name);
            }
            if (components.Count > 0)
            {
                builder.Append("   ");
                builder.Append(string.Join(", ", components));
            }
        }

        private static void AppendLayout(StringBuilder builder, Transform node)
        {
            RectTransform rect = node as RectTransform;
            if (rect != null)
            {
                builder.Append($"   rect a=({rect.anchorMin.x:0.##},{rect.anchorMin.y:0.##})-({rect.anchorMax.x:0.##},{rect.anchorMax.y:0.##}) p=({rect.pivot.x:0.##},{rect.pivot.y:0.##}) pos=({rect.anchoredPosition.x:0.#},{rect.anchoredPosition.y:0.#}) size=({rect.sizeDelta.x:0.#},{rect.sizeDelta.y:0.#})");
            }
            else
            {
                builder.Append($"   pos=({node.localPosition.x:0.###},{node.localPosition.y:0.###},{node.localPosition.z:0.###}) scale=({node.localScale.x:0.###},{node.localScale.y:0.###})");
            }
            SpriteRenderer sprite = node.GetComponent<SpriteRenderer>();
            if (sprite != null)
            {
                builder.Append($"   sprite={(sprite.sprite != null ? sprite.sprite.name : "NULL")} order={sprite.sortingOrder}{(sprite.enabled ? "" : " [disabled]")}");
            }
        }

        private static void AppendFields(StringBuilder builder, Transform node, string childIndent)
        {
            foreach (MonoBehaviour behaviour in node.GetComponents<MonoBehaviour>())
            {
                if (behaviour == null || behaviour.GetType().Namespace == null || !behaviour.GetType().Namespace.StartsWith("LieGame"))
                {
                    continue;
                }
                SerializedObject serialized = new SerializedObject(behaviour);
                SerializedProperty property = serialized.GetIterator();
                bool shouldEnterChildren = true;
                List<string> refs = new List<string>();
                while (property.NextVisible(shouldEnterChildren))
                {
                    shouldEnterChildren = property.propertyType == SerializedPropertyType.Generic;
                    if (property.name == "m_Script")
                    {
                        continue;
                    }
                    if (property.propertyType == SerializedPropertyType.ObjectReference)
                    {
                        Object value = property.objectReferenceValue;
                        refs.Add(property.propertyPath + "=" + (value == null ? "NULL" : value.name));
                    }
                    else if (property.propertyType == SerializedPropertyType.String)
                    {
                        refs.Add(property.propertyPath + "=\"" + property.stringValue + "\"");
                    }
                }
                if (refs.Count > 0)
                {
                    builder.Append(childIndent);
                    builder.Append("  {" + behaviour.GetType().Name + ": ");
                    builder.Append(string.Join("; ", refs));
                    builder.AppendLine("}");
                }
            }
        }
    }
}
