using System;

namespace LieGame.Core
{
    public sealed class ShakeModel
    {
        private float trauma;

        public ShakeModel(float decayPerSecond, float maxTrauma = 1f)
        {
            DecayPerSecond = Math.Max(0f, decayPerSecond);
            MaxTrauma = Math.Max(0f, maxTrauma);
        }

        public float DecayPerSecond { get; set; }
        public float MaxTrauma { get; set; }
        public float Trauma => trauma;
        public float Intensity => trauma * trauma;
        public bool IsActive => trauma > 0f;

        public void AddImpulse(float amount)
        {
            if (float.IsNaN(amount) || amount <= 0f)
            {
                return;
            }
            trauma = Math.Min(MaxTrauma, trauma + amount);
        }

        public void Update(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }
            trauma = Math.Max(0f, trauma - DecayPerSecond * deltaTime);
        }

        public void Reset()
        {
            trauma = 0f;
        }
    }
}
