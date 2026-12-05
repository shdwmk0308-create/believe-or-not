using LieGame.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LieGame.EditorTools
{
    public static class ViewTool
    {
        public const float BackgroundWidth = 1280f / RoomTool.RoomPixelsPerUnit;
        public const float BackgroundHeight = 806f / RoomTool.RoomPixelsPerUnit;
        public const float HalfHeight = BackgroundHeight * 0.5f;
        public const int CanvasOrder = 1000;
        public const int PauseOrder = 1100;
        public const int TransitionOrder = 1200;

        public static void Apply(Scene scene)
        {
            GameObject cameraObject = SceneEdit.Find(scene, SceneGroups.MainCamera);
            if (cameraObject == null)
            {
                Debug.LogWarning("ViewTool: main camera not found in " + scene.name);
                return;
            }
            Camera camera = cameraObject.GetComponent<Camera>();
            if (camera.orthographicSize != HalfHeight || camera.backgroundColor != Color.black || camera.depth != 0f)
            {
                Undo.RecordObject(camera, "View");
                camera.orthographic = true;
                camera.orthographicSize = HalfHeight;
                camera.backgroundColor = Color.black;
                camera.depth = 0f;
                EditorUtility.SetDirty(camera);
            }
            ViewportFit fit = SceneEdit.Get<ViewportFit>(cameraObject);
            SceneEdit.Ref(fit, "targetCamera", camera);
            SceneEdit.Value(fit, "targetAspect", BackgroundWidth / BackgroundHeight);
            EnsureBars(scene, cameraObject);
            GameObject ui = SceneEdit.Find(scene, SceneGroups.Interface);
            if (ui != null)
            {
                AttachCanvas(scene, ui.GetComponent<Canvas>(), camera);
            }
        }

        private static void EnsureBars(Scene scene, GameObject cameraObject)
        {
            GameObject bars = SceneEdit.EnsurePath(scene, SceneGroups.Bars, out bool wasCreated);
            Camera barsCamera = SceneEdit.Get<Camera>(bars);
            if (!wasCreated)
            {
                return;
            }
            bars.transform.SetSiblingIndex(cameraObject.transform.GetSiblingIndex() + 1);
            bars.transform.position = new Vector3(0f, 0f, -10f);
            barsCamera.orthographic = true;
            barsCamera.clearFlags = CameraClearFlags.SolidColor;
            barsCamera.backgroundColor = Color.black;
            barsCamera.cullingMask = 0;
            barsCamera.depth = -10f;
            EditorUtility.SetDirty(barsCamera);
        }

        private static void AttachCanvas(Scene scene, Canvas canvas, Camera camera)
        {
            if (canvas.renderMode != RenderMode.ScreenSpaceCamera || canvas.worldCamera != camera || canvas.sortingOrder != CanvasOrder)
            {
                Undo.RecordObject(canvas, "Canvas");
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5f;
                canvas.sortingOrder = CanvasOrder;
                EditorUtility.SetDirty(canvas);
                Debug.Log("ViewTool: canvas of " + scene.name + " drawn by the camera inside the background area");
            }
        }
    }
}
