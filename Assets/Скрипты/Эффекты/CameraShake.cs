using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class CameraShake : MonoBehaviour
    {
        [Tooltip("Что трясти: обычно сама камера.")]
        [SerializeField] private Transform target;

        private const float TraumaDecayPerSecond = 1.8f;
        private const float ShakeNoiseOffsetY = 10f;
        private const float ShakeNoiseOffsetAngle = 20f;
        private const float SwayNoiseOffsetX = 30f;
        private const float SwayNoiseOffsetY = 40f;

        private readonly ShakeModel model = new ShakeModel(TraumaDecayPerSecond);
        private EffectsSettings settings;
        private Vector3 basePosition;
        private Quaternion baseRotation;
        private float seed;
        private bool isInitialized;

        public float Trauma => model.Trauma;

        private void Awake()
        {
            if (target == null)
            {
                target = transform;
            }
            basePosition = target.localPosition;
            baseRotation = target.localRotation;
            seed = Random.Range(0f, 100f);
            isInitialized = true;
        }

        private void LateUpdate()
        {
            if (!isInitialized || target == null)
            {
                return;
            }
            float delta = Time.unscaledDeltaTime;
            float time = Time.unscaledTime;
            Vector3 offset = Vector3.zero;
            float angle = 0f;
            if (settings != null)
            {
                model.DecayPerSecond = settings.ShakeDecay;
                model.Update(delta);
                float intensity = model.Intensity;
                if (intensity > 0f)
                {
                    float shakeTime = time * settings.ShakeFrequency;
                    offset.x = (Mathf.PerlinNoise(seed, shakeTime) * 2f - 1f) * settings.ShakeAmplitude * intensity;
                    offset.y = (Mathf.PerlinNoise(seed + ShakeNoiseOffsetY, shakeTime) * 2f - 1f) * settings.ShakeAmplitude * intensity;
                    angle = (Mathf.PerlinNoise(seed + ShakeNoiseOffsetAngle, shakeTime) * 2f - 1f) * settings.ShakeRotation * intensity;
                }
                if (settings.SwaysCamera)
                {
                    float swayTime = time * settings.SwaySpeed;
                    offset.x += (Mathf.PerlinNoise(seed + SwayNoiseOffsetX, swayTime) * 2f - 1f) * settings.SwayAmplitude;
                    offset.y += (Mathf.PerlinNoise(seed + SwayNoiseOffsetY, swayTime) * 2f - 1f) * settings.SwayAmplitude;
                }
            }
            target.localPosition = basePosition + offset;
            target.localRotation = baseRotation * Quaternion.Euler(0f, 0f, angle);
        }

        private void OnDisable()
        {
            if (target != null && isInitialized)
            {
                target.localPosition = basePosition;
                target.localRotation = baseRotation;
            }
        }

        public void Initialize(EffectsSettings effects)
        {
            settings = effects;
        }

        public void AddImpulse(float amount)
        {
            if (settings == null || settings.ShakeScale <= 0f)
            {
                return;
            }
            model.AddImpulse(amount * settings.ShakeScale);
        }

        public void Stop()
        {
            model.Reset();
        }
    }
}
