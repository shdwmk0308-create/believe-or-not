using UnityEngine;

namespace LieGame.Game
{
    public sealed class ViewportFit : MonoBehaviour
    {
        [SerializeField] private Camera targetCamera;
        [Tooltip("Ширина / высота фона. Камера рисует только эту область, остальное — чёрные полосы.")]
        [SerializeField] private float targetAspect = 1280f / 806f;

        private int lastWidth = -1;
        private int lastHeight = -1;

        private void OnEnable()
        {
            lastWidth = -1;
            Apply();
        }

        private void Update()
        {
            if (Screen.width != lastWidth || Screen.height != lastHeight)
            {
                Apply();
            }
        }

        private void Apply()
        {
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            if (targetCamera == null || lastWidth <= 0 || lastHeight <= 0 || targetAspect <= 0f)
            {
                return;
            }
            float screenAspect = (float)lastWidth / lastHeight;
            if (screenAspect > targetAspect)
            {
                float width = targetAspect / screenAspect;
                targetCamera.rect = new Rect((1f - width) * 0.5f, 0f, width, 1f);
            }
            else
            {
                float height = screenAspect / targetAspect;
                targetCamera.rect = new Rect(0f, (1f - height) * 0.5f, 1f, height);
            }
        }
    }
}
