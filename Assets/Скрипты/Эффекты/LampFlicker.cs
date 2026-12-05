using UnityEngine;

namespace LieGame.Game
{
    public sealed class LampFlicker : MonoBehaviour
    {
        [Tooltip("Спрайт-свечение лампы, у которого меняется прозрачность.")]
        [SerializeField] private SpriteRenderer glow;

        private EffectsSettings settings;
        private float baseAlpha = 1f;
        private float seed;

        private void Awake()
        {
            if (glow != null)
            {
                baseAlpha = glow.color.a;
            }
            seed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            if (glow == null)
            {
                return;
            }
            float alpha = baseAlpha;
            if (settings != null && settings.FlickersLamp)
            {
                float noise = Mathf.PerlinNoise(seed, Time.unscaledTime * settings.FlickerSpeed);
                alpha = baseAlpha * (1f - settings.FlickerAmount * noise);
            }
            Color color = glow.color;
            color.a = alpha;
            glow.color = color;
        }

        public void Initialize(EffectsSettings effects)
        {
            settings = effects;
        }
    }
}
