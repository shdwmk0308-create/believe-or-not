using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class UiSparkles : MonoBehaviour
    {
        private sealed class Sparkle
        {
            public Image Image;
            public Vector2 Velocity;
            public float Life;
            public float MaxLife;
            public float Size;
            public float Spin;
        }

        [Tooltip("Образец частицы (Image), выключенный. Копии берутся из пула.")]
        [SerializeField] private Image template;
        [Tooltip("Область появления частиц.")]
        [SerializeField] private RectTransform area;
        [SerializeField] private Color color = Color.white;
        [SerializeField] private Vector2 speedRange = new Vector2(40f, 160f);
        [SerializeField] private Vector2 lifeRange = new Vector2(0.7f, 1.6f);
        [SerializeField] private Vector2 sizeRange = new Vector2(10f, 26f);
        [SerializeField] private float gravity = -30f;
        [Tooltip("Частицы летят вверх (true) или во все стороны (false).")]
        [SerializeField] private bool upward = true;

        private const float MinSizeShare = 0.4f;
        private const float SizeGrowthShare = 0.6f;
        private const float UpwardSpread = 0.4f;

        private readonly List<Sparkle> active = new List<Sparkle>();
        private ObjectPool<Image> pool;

        private void Awake()
        {
            if (area == null)
            {
                area = (RectTransform)transform;
            }
            pool = new ObjectPool<Image>(template, area, 0);
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Sparkle sparkle = active[i];
                sparkle.Life += delta;
                if (sparkle.Life >= sparkle.MaxLife || sparkle.Image == null)
                {
                    pool.Release(sparkle.Image);
                    active.RemoveAt(i);
                    continue;
                }
                float t = sparkle.Life / sparkle.MaxLife;
                sparkle.Velocity.y += gravity * delta;
                RectTransform rect = sparkle.Image.rectTransform;
                rect.anchoredPosition += sparkle.Velocity * delta;
                rect.localRotation = Quaternion.Euler(0f, 0f, sparkle.Spin * sparkle.Life);
                float scale = Mathf.Sin(t * Mathf.PI);
                rect.sizeDelta = Vector2.one * sparkle.Size * (MinSizeShare + SizeGrowthShare * scale);
                Color tinted = color;
                tinted.a *= 1f - t * t;
                sparkle.Image.color = tinted;
            }
        }

        public void Burst(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Spawn();
            }
        }

        public void Clear()
        {
            for (int i = 0; i < active.Count; i++)
            {
                pool.Release(active[i].Image);
            }
            active.Clear();
        }

        private void Spawn()
        {
            if (pool == null || !pool.IsValid)
            {
                return;
            }
            Image image = pool.Get();
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            Rect bounds = area.rect;
            rect.anchoredPosition = new Vector2(Random.Range(bounds.xMin, bounds.xMax), Random.Range(bounds.yMin, bounds.yMax)) - bounds.center;
            float speed = Random.Range(speedRange.x, speedRange.y);
            Vector2 direction = upward ? new Vector2(Random.Range(-UpwardSpread, UpwardSpread), 1f).normalized : Random.insideUnitCircle.normalized;
            active.Add(new Sparkle
            {
                Image = image,
                Velocity = direction * speed,
                Life = 0f,
                MaxLife = Random.Range(lifeRange.x, lifeRange.y),
                Size = Random.Range(sizeRange.x, sizeRange.y),
                Spin = Random.Range(-180f, 180f)
            });
            image.color = color;
        }
    }
}
