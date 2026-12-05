using System;

namespace LieGame.Core
{
    public interface IOptionsStorage
    {
        bool TryLoadFloat(string key, out float value);
        void SaveFloat(string key, float value);
    }

    public sealed class MemoryOptionsStorage : IOptionsStorage
    {
        private readonly System.Collections.Generic.Dictionary<string, float> values = new System.Collections.Generic.Dictionary<string, float>();

        public bool TryLoadFloat(string key, out float value)
        {
            return values.TryGetValue(key, out value);
        }

        public void SaveFloat(string key, float value)
        {
            values[key] = value;
        }
    }

    public sealed class PlayerOptions
    {
        public const string MusicKey = "options_music_volume";
        public const string ReduceFlashesKey = "options_reduce_flashes";
        public const string ShakeKey = "options_shake_intensity";
        public const float MaxShake = 2f;

        private readonly IOptionsStorage storage;

        public event Action Changed;

        public PlayerOptions(IOptionsStorage storage, float musicVolume, bool areFlashesReduced, float shakeIntensity)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
            MusicVolume = Load(MusicKey, musicVolume, 1f);
            AreFlashesReduced = Load(ReduceFlashesKey, areFlashesReduced ? 1f : 0f, 1f) > 0.5f;
            ShakeIntensity = Load(ShakeKey, shakeIntensity, MaxShake);
        }

        public float MusicVolume { get; private set; }

        public bool AreFlashesReduced { get; private set; }

        public float ShakeIntensity { get; private set; }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Clamp(value, 1f);
            Save(MusicKey, MusicVolume);
        }

        public void SetReduceFlashes(bool value)
        {
            AreFlashesReduced = value;
            Save(ReduceFlashesKey, value ? 1f : 0f);
        }

        public void SetShakeIntensity(float value)
        {
            ShakeIntensity = Clamp(value, MaxShake);
            Save(ShakeKey, ShakeIntensity);
        }

        private float Load(string key, float fallback, float max)
        {
            return storage.TryLoadFloat(key, out float value) ? Clamp(value, max) : Clamp(fallback, max);
        }

        private void Save(string key, float value)
        {
            storage.SaveFloat(key, value);
            Changed?.Invoke();
        }

        private static float Clamp(float value, float max)
        {
            if (float.IsNaN(value))
            {
                return 0f;
            }
            return Math.Min(max, Math.Max(0f, value));
        }
    }
}
