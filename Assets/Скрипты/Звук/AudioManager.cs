using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LieGame.Game
{
    public sealed class AudioManager : MonoBehaviour
    {
        [Tooltip("Источник музыки (зациклен). На том же объекте — AudioLowPassFilter.")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioLowPassFilter lowPass;
        [Tooltip("Отдельный объект для источников эффектов, без фильтра: фильтр низкого здоровья глушит только музыку.")]
        [SerializeField] private GameObject effectsHost;
        [Tooltip("Сколько эффектов может звучать одновременно.")]
        [SerializeField, Range(1, 32)] private int poolSize = 12;
        [Tooltip("Частота среза фильтра при нормальном здоровье, Гц.")]
        [SerializeField, Range(1000f, 22000f)] private float normalCutoff = 22000f;

        private const float MinDuckFade = 0.01f;
        private const float DefaultDuckFade = 0.3f;

        private readonly List<AudioSource> pool = new List<AudioSource>();
        private SoundLibrary library;
        private EffectsSettings settings;
        private int next;
        private float duckWeight;
        private bool isDucked;
        private float fadeIn = 1f;
        private float cutoffTarget;
        private Coroutine fadeRoutine;
        private AudioClip pendingMusic;
        private static bool isAudioUnlocked = !IsBrowser;

#if UNITY_WEBGL && !UNITY_EDITOR
        private const bool IsBrowser = true;
#else
        private const bool IsBrowser = false;
#endif

        private void Awake()
        {
            for (int i = 0; i < poolSize; i++)
            {
                AudioSource source = (effectsHost != null ? effectsHost : gameObject).AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0f;
                pool.Add(source);
            }
            cutoffTarget = normalCutoff;
            if (lowPass != null)
            {
                lowPass.cutoffFrequency = normalCutoff;
            }
        }

        private void Update()
        {
            if (!isAudioUnlocked && HasUserInteracted())
            {
                isAudioUnlocked = true;
                StartMusic(pendingMusic);
                pendingMusic = null;
            }
            if (musicSource == null)
            {
                return;
            }
            float fade = settings != null ? Mathf.Max(MinDuckFade, settings.DuckFade) : DefaultDuckFade;
            duckWeight = Mathf.MoveTowards(duckWeight, isDucked ? 1f : 0f, Time.unscaledDeltaTime / fade);
            float baseVolume = settings != null ? settings.MusicVolume : 1f;
            float duckedVolume = settings != null ? settings.DuckedMusic : 0.5f;
            musicSource.volume = baseVolume * fadeIn * Mathf.Lerp(1f, duckedVolume, duckWeight);
            if (lowPass != null)
            {
                lowPass.cutoffFrequency = Mathf.Lerp(lowPass.cutoffFrequency, cutoffTarget, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
            }
        }

        public void Initialize(SoundLibrary sounds, EffectsSettings effects)
        {
            library = sounds;
            settings = effects;
        }

        public void Play(SoundEvent soundEvent, float volumeScale = 1f)
        {
            if (!isAudioUnlocked || library == null || pool.Count == 0)
            {
                return;
            }
            SoundEntry entry = library.Get(soundEvent);
            if (!entry.HasClips)
            {
                return;
            }
            AudioClip clip = entry.Clips[Random.Range(0, entry.Clips.Length)];
            if (clip == null)
            {
                return;
            }
            AudioSource source = pool[next];
            next = (next + 1) % pool.Count;
            float master = settings != null ? settings.SfxVolume : 1f;
            source.pitch = 1f + Random.Range(-entry.PitchVariance, entry.PitchVariance);
            source.volume = entry.Volume * master * volumeScale;
            source.clip = clip;
            source.Play();
        }

        public void StartMusic(AudioClip clip)
        {
            if (musicSource == null || clip == null)
            {
                return;
            }
            if (!isAudioUnlocked)
            {
                pendingMusic = clip;
                return;
            }
            if (musicSource.clip != clip || !musicSource.isPlaying)
            {
                musicSource.clip = clip;
                musicSource.loop = true;
                musicSource.Play();
                fadeIn = 0f;
                Tween.Restart(this, ref fadeRoutine, Tween.Run(0f, 1f, settings != null ? settings.MusicFadeIn : 1f, EaseType.InOutQuad, value => fadeIn = value, () => fadeRoutine = null));
            }
        }

        private static bool HasUserInteracted()
        {
            Pointer pointer = Pointer.current;
            Keyboard keyboard = Keyboard.current;
            return (pointer != null && pointer.press.wasPressedThisFrame) || (keyboard != null && keyboard.anyKey.wasPressedThisFrame);
        }

        public void SetDucked(bool value)
        {
            isDucked = value;
        }

        public void SetLowHealth(bool value)
        {
            cutoffTarget = value && settings != null ? settings.LowHealthCutoff : normalCutoff;
        }
    }
}
