using LieGame.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LieGame.EditorTools
{
    public static class MenuRoomTool
    {
        public static void EnsureCamera(Scene menu)
        {
            GameObject gameObject = SceneEdit.EnsurePath(menu, SceneGroups.MainCamera, out bool wasCreated);
            Camera camera = SceneEdit.Get<Camera>(gameObject);
            SceneEdit.Get<AudioListener>(gameObject);
            if (wasCreated)
            {
                gameObject.tag = "MainCamera";
                gameObject.transform.position = new Vector3(0f, 0f, -10f);
                camera.orthographic = true;
                camera.orthographicSize = 5f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.035f, 0.03f, 0.045f, 1f);
                camera.nearClipPlane = 0.3f;
                camera.farClipPlane = 1000f;
            }
        }

        public static void EnsureLight(Scene game, Scene menu)
        {
            if (SceneEdit.Find(menu, SceneGroups.Light) == null)
            {
                Clone(game, menu, SceneGroups.Light).SetActive(true);
            }
        }

        public static GameObject Clone(Scene from, Scene to, string path)
        {
            GameObject existing = SceneEdit.Find(to, path);
            if (existing != null)
            {
                return existing;
            }
            GameObject clone = Object.Instantiate(SceneEdit.Find(from, path));
            SceneManager.MoveGameObjectToScene(clone, to);
            int slash = path.LastIndexOf('/');
            if (slash >= 0)
            {
                GameObject parent = SceneEdit.EnsurePath(to, path.Substring(0, slash), out _);
                clone.transform.SetParent(parent.transform, true);
            }
            clone.name = path.Substring(slash + 1);
            Undo.RegisterCreatedObjectUndo(clone, "Clone " + path);
            return clone;
        }

        public static LampFlicker EnsureRoom(Scene game, Scene menu)
        {
            GameObject room = SceneEdit.EnsurePath(menu, SceneGroups.Room, out _);
            SpriteObject(room, "СилуэтДевушки", SceneEdit.Asset<Sprite>(ToolPaths.GirlSprite), new Color(0.045f, 0.035f, 0.055f, 1f), new Vector3(-4.4f, -2.45f, 0f), Vector3.one, -30);
            EnsureNewBackground(game, room);
            GameObject lamp = CloneChild(game, SceneGroups.LampGlow, room, "СвечениеЛампы", out bool wasLampCreated);
            if (wasLampCreated)
            {
                lamp.transform.localPosition = new Vector3(-1.4f, 2.4f, 0f);
                lamp.transform.localScale = new Vector3(3.4f, 2.6f, 1f);
                lamp.GetComponent<SpriteRenderer>().sortingOrder = -22;
            }
            LampFlicker flicker = lamp.GetComponent<LampFlicker>();
            SceneEdit.Ref(flicker, "glow", lamp.GetComponent<SpriteRenderer>(), true);
            GameObject dust = CloneChild(game, SceneGroups.Dust, room, "Пылинки", out bool wasDustCreated);
            if (wasDustCreated)
            {
                dust.transform.localPosition = new Vector3(-1.4f, 1.2f, 0f);
                dust.SetActive(true);
                ParticleSystem system = dust.GetComponent<ParticleSystem>();
                ParticleSystem.MainModule main = system.main;
                main.playOnAwake = true;
            }
            return flicker;
        }

        public static GameObject CloneChild(Scene from, string sourcePath, GameObject parent, string name, out bool wasCreated)
        {
            GameObject existing = SceneEdit.Child(parent, name);
            wasCreated = existing == null;
            if (existing != null)
            {
                return existing;
            }
            GameObject clone = Object.Instantiate(SceneEdit.Find(from, sourcePath), parent.transform);
            clone.name = name;
            Undo.RegisterCreatedObjectUndo(clone, "Clone " + name);
            return clone;
        }

        private static void EnsureNewBackground(Scene game, GameObject room)
        {
            GameObject gameBackground = SceneEdit.Find(game, SceneGroups.Room + "/Фон");
            SpriteRenderer template = gameBackground != null ? gameBackground.GetComponent<SpriteRenderer>() : null;
            GameObject background = RoomTool.Layer(room, "Фон", ToolPaths.RoomBackground, -45, template, out bool wasCreated);
            GameObject front = RoomTool.Layer(room, "СтолСпереди", ToolPaths.RoomTable, -24, template, out bool wasFrontCreated);
            if (wasCreated)
            {
                Undo.RecordObject(background.transform, "Menu background");
                background.transform.position = new Vector3(0f, RoomTool.RoomBottom, 0f);
                background.transform.SetAsFirstSibling();
            }
            if (wasFrontCreated)
            {
                Undo.RecordObject(front.transform, "Menu table");
                front.transform.position = new Vector3(0f, RoomTool.RoomBottom, 0f);
            }
            if (!wasCreated)
            {
                return;
            }
            GameObject silhouette = SceneEdit.Child(room, "СилуэтДевушки");
            if (silhouette != null)
            {
                Undo.RecordObject(silhouette.transform, "Silhouette");
                silhouette.transform.position = new Vector3(0f, -3.7f, 0f);
                silhouette.transform.localScale = new Vector3(1.453f, 1.453f, 1f);
            }
            Debug.Log("MenuRoomTool: room background placed");
        }

        private static GameObject SpriteObject(GameObject parent, string name, Sprite sprite, Color color, Vector3 position, Vector3 scale, int order)
        {
            GameObject gameObject = SceneEdit.EnsureChild(parent, name, out bool wasCreated);
            SpriteRenderer renderer = SceneEdit.Get<SpriteRenderer>(gameObject);
            if (wasCreated)
            {
                renderer.sprite = sprite;
                renderer.color = color;
                renderer.sortingOrder = order;
                gameObject.transform.localPosition = position;
                gameObject.transform.localScale = scale;
            }
            return gameObject;
        }
    }
}
