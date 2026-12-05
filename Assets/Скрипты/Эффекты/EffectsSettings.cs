using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [CreateAssetMenu(fileName = "НастройкиЭффектов", menuName = "Верю-Не верю/Настройки эффектов")]
    public sealed class EffectsSettings : ScriptableObject
    {
        [Header("Общее")]
        [Tooltip("Общий выключатель всех визуальных эффектов (анимации интерфейса и карт остаются).")]
        [SerializeField] private bool effectsEnabled = true;
        [Tooltip("Снижение вспышек по умолчанию: отключает вспышки экрана и карт, тряска становится мягкой. Игрок меняет это в «Настройках», выбор хранится в PlayerPrefs.")]
        [SerializeField] private bool reduceFlashes;

        [Header("Интенсивность")]
        [Tooltip("Множитель силы тряски камеры по умолчанию. Игрок меняет его в «Настройках», выбор хранится в PlayerPrefs.")]
        [SerializeField, Range(0f, 2f)] private float shakeIntensity = 0.7f;
        [Tooltip("Множитель количества частиц.")]
        [SerializeField, Range(0f, 2f)] private float particleIntensity = 0.7f;
        [Tooltip("Множитель длительности остановки времени (hit-stop).")]
        [SerializeField, Range(0f, 2f)] private float hitStopIntensity = 0.8f;
        [Tooltip("Множитель яркости вспышек.")]
        [SerializeField, Range(0f, 2f)] private float flashIntensity = 0.6f;

        [Header("Сильный момент")]
        [Tooltip("Поимка на лжи с таким числом карт и больше — сильный момент: hit-stop, тряска, крупное красное число. Обычный ход — только всплывающее число и звук.")]
        [SerializeField, Range(1, 4)] private int strongMomentCards = 3;

        [Header("Остановка времени")]
        [Tooltip("Базовая длительность hit-stop при уроне, секунды реального времени.")]
        [SerializeField, Range(0f, 0.3f)] private float hitStopDuration = 0.06f;
        [Tooltip("Добавка к hit-stop за каждую карту заявления.")]
        [SerializeField, Range(0f, 0.1f)] private float hitStopPerCard = 0.015f;
        [Tooltip("Масштаб времени при замедлении в конце раунда и при поражении.")]
        [SerializeField, Range(0.05f, 1f)] private float slowMotionScale = 0.5f;
        [Tooltip("Длительность замедления, секунды реального времени.")]
        [SerializeField, Range(0f, 2f)] private float slowMotionDuration = 0.5f;

        [Header("Тряска камеры")]
        [Tooltip("Максимальное смещение камеры при полной тряске, единицы мира.")]
        [SerializeField, Range(0f, 1f)] private float shakeAmplitude = 0.22f;
        [Tooltip("Максимальный поворот камеры при полной тряске, градусы.")]
        [SerializeField, Range(0f, 10f)] private float shakeRotation = 1.2f;
        [Tooltip("Частота шума Перлина для тряски.")]
        [SerializeField, Range(1f, 60f)] private float shakeFrequency = 22f;
        [Tooltip("Затухание тряски: сколько «силы» уходит за секунду.")]
        [SerializeField, Range(0.1f, 5f)] private float shakeDecay = 1.8f;
        [Tooltip("Сила толчка в сильный момент (0–1). Обычный урон камеру не трясёт.")]
        [SerializeField, Range(0f, 1f)] private float damageShake = 0.25f;
        [Tooltip("Добавка силы толчка за каждую карту сверх порога сильного момента.")]
        [SerializeField, Range(0f, 0.5f)] private float damageShakePerCard = 0.05f;

        [Header("Вспышки и частицы")]
        [Tooltip("Количество искр при совпадении карты.")]
        [SerializeField, Range(0, 80)] private int matchSparks = 14;
        [Tooltip("Количество красных искр при несовпадении.")]
        [SerializeField, Range(0, 80)] private int mismatchSparks = 10;
        [Tooltip("Количество частиц лечения возле полоски.")]
        [SerializeField, Range(0, 40)] private int healSparkles = 8;

        [Header("Здоровье")]
        [Tooltip("Доля здоровья, ниже которой полоска пульсирует и появляется красная виньетка.")]
        [SerializeField, Range(0f, 1f)] private float lowHealthThreshold = 0.3f;
        [Tooltip("Задержка перед тем, как призрачная полоска начнёт догонять, секунды.")]
        [SerializeField, Range(0f, 2f)] private float ghostDelay = 0.45f;
        [Tooltip("Скорость призрачной полоски, доля максимума в секунду.")]
        [SerializeField, Range(0.1f, 5f)] private float ghostSpeed = 0.8f;

        [Header("Карты")]
        [Tooltip("Наклон карты к курсору, градусы.")]
        [SerializeField, Range(0f, 30f)] private float cardTilt = 8f;
        [Tooltip("Жёсткость пружины подъёма карты: выше — быстрее.")]
        [SerializeField, Range(10f, 400f)] private float liftStiffness = 180f;
        [Tooltip("Затухание пружины подъёма: меньше — сильнее перелёт.")]
        [SerializeField, Range(1f, 40f)] private float liftDamping = 14f;
        [Tooltip("Наклон карты в полёте по ходу движения, градусы.")]
        [SerializeField, Range(0f, 40f)] private float flightLean = 10f;
        [Tooltip("Показывать след за летящей картой.")]
        [SerializeField] private bool cardTrails = true;

        [Header("Перетаскивание карт")]
        [Tooltip("Насколько плотно карта следует за курсором: выше — быстрее.")]
        [SerializeField, Range(5f, 80f)] private float dragFollow = 30f;
        [Tooltip("Увеличение карты, пока её держат.")]
        [SerializeField, Range(1f, 1.5f)] private float dragScale = 1.12f;
        [Tooltip("Покачивание карты при движении: градусы на единицу скорости.")]
        [SerializeField, Range(0f, 10f)] private float dragSwayPerSpeed = 2.4f;
        [Tooltip("Максимальное покачивание карты при перетаскивании, градусы.")]
        [SerializeField, Range(0f, 45f)] private float dragMaxSway = 12f;
        [Tooltip("Скорость возврата покачивания: выше — резче.")]
        [SerializeField, Range(1f, 40f)] private float dragSwaySharpness = 12f;
        [Tooltip("Объёмный наклон карты по ходу движения, градусы.")]
        [SerializeField, Range(0f, 30f)] private float dragTilt = 14f;

        [Header("Текст")]
        [Tooltip("Скорость печати реплик, символов в секунду.")]
        [SerializeField, Range(5f, 120f)] private float charactersPerSecond = 40f;
        [Tooltip("Пауза после знаков препинания, секунды.")]
        [SerializeField, Range(0f, 1f)] private float punctuationPause = 0.18f;
        [Tooltip("Блип звучит каждые N символов.")]
        [SerializeField, Range(1, 8)] private int blipEvery = 2;
        [Tooltip("Громкость блипов текста.")]
        [SerializeField, Range(0f, 1f)] private float blipVolume = 0.5f;

        [Header("Атмосфера")]
        [Tooltip("Пылинки в луче лампы.")]
        [SerializeField] private bool dust = true;
        [Tooltip("Мерцание света лампы.")]
        [SerializeField] private bool lampFlicker = true;
        [Tooltip("Мягкое покачивание камеры.")]
        [SerializeField] private bool cameraSway = true;
        [Tooltip("Тёмная виньетка по краям экрана.")]
        [SerializeField] private bool vignette = true;
        [Tooltip("Амплитуда покачивания камеры, единицы мира.")]
        [SerializeField, Range(0f, 0.2f)] private float swayAmplitude = 0.02f;
        [Tooltip("Скорость покачивания камеры.")]
        [SerializeField, Range(0f, 2f)] private float swaySpeed = 0.15f;
        [Tooltip("Сила мерцания лампы (доля прозрачности).")]
        [SerializeField, Range(0f, 1f)] private float flickerAmount = 0.1f;
        [Tooltip("Скорость мерцания лампы.")]
        [SerializeField, Range(0f, 10f)] private float flickerSpeed = 2.5f;

        [Header("Звук")]
        [Tooltip("Громкость музыки по умолчанию. Игрок меняет её в «Настройках», выбор хранится в PlayerPrefs.")]
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.6f;
        [Tooltip("Громкость звуковых эффектов. В «Настройках» игрока её нет.")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
        [Tooltip("Доля громкости музыки во время реплик и экранов (ducking).")]
        [SerializeField, Range(0f, 1f)] private float duckedMusic = 0.45f;
        [Tooltip("Время приглушения и возврата музыки, секунды.")]
        [SerializeField, Range(0f, 2f)] private float duckFade = 0.35f;
        [Tooltip("Время появления музыки в начале, секунды.")]
        [SerializeField, Range(0f, 5f)] private float musicFadeIn = 2f;
        [Tooltip("Частота среза фильтра музыки на низком здоровье, Гц.")]
        [SerializeField, Range(200f, 5000f)] private float lowHealthCutoff = 900f;

        private const float ReducedFlashesShakeScale = 0.35f;
        private static readonly List<EffectsSettings> instances = new List<EffectsSettings>();

        [NonSerialized] private PlayerOptions options;

        public bool IsEnabled => effectsEnabled;

        public int StrongMomentCards => Mathf.Max(1, strongMomentCards);

        public PlayerOptions Options
        {
            get
            {
                if (options == null)
                {
                    options = new PlayerOptions(new PlayerPrefsOptionsStorage(), musicVolume, reduceFlashes, shakeIntensity);
                }
                return options;
            }
        }

        public bool AreFlashesReduced => Options.AreFlashesReduced;

        public float ShakeScale => effectsEnabled ? Options.ShakeIntensity * (AreFlashesReduced ? ReducedFlashesShakeScale : 1f) : 0f;

        public float ParticleScale => effectsEnabled ? particleIntensity : 0f;

        public float HitStopScale => effectsEnabled && !AreFlashesReduced ? hitStopIntensity : 0f;

        public float FlashScale => effectsEnabled && !AreFlashesReduced ? flashIntensity : 0f;

        public float HitStopDuration => hitStopDuration;

        public float HitStopPerCard => hitStopPerCard;

        public float SlowMotionScale => slowMotionScale;

        public float SlowMotionDuration => effectsEnabled ? slowMotionDuration : 0f;

        public float ShakeAmplitude => shakeAmplitude;

        public float ShakeRotation => shakeRotation;

        public float ShakeFrequency => shakeFrequency;

        public float ShakeDecay => shakeDecay;

        public float DamageShake => damageShake;

        public float DamageShakePerCard => damageShakePerCard;

        public int MatchSparks => matchSparks;

        public int MismatchSparks => mismatchSparks;

        public int HealSparkles => healSparkles;

        public float LowHealthThreshold => lowHealthThreshold;

        public float GhostDelay => ghostDelay;

        public float GhostSpeed => ghostSpeed;

        public float CardTilt => effectsEnabled ? cardTilt : 0f;

        public float LiftStiffness => liftStiffness;

        public float LiftDamping => liftDamping;

        public float FlightLean => effectsEnabled ? flightLean : 0f;

        public bool ShowsCardTrails => effectsEnabled && cardTrails;

        public float DragFollow => dragFollow;

        public float DragScale => effectsEnabled ? dragScale : 1f;

        public float DragSwayPerSpeed => effectsEnabled ? dragSwayPerSpeed : 0f;

        public float DragMaxSway => effectsEnabled ? dragMaxSway : 0f;

        public float DragSwaySharpness => dragSwaySharpness;

        public float DragTilt => effectsEnabled ? dragTilt : 0f;

        public float CharactersPerSecond => charactersPerSecond;

        public float PunctuationPause => punctuationPause;

        public int BlipEvery => blipEvery;

        public float BlipVolume => blipVolume;

        public bool ShowsDust => effectsEnabled && dust;

        public bool FlickersLamp => effectsEnabled && lampFlicker && !AreFlashesReduced;

        public bool SwaysCamera => effectsEnabled && cameraSway;

        public bool ShowsVignette => effectsEnabled && vignette;

        public float SwayAmplitude => swayAmplitude;

        public float SwaySpeed => swaySpeed;

        public float FlickerAmount => flickerAmount;

        public float FlickerSpeed => flickerSpeed;

        public float MusicVolume => Options.MusicVolume;

        public float SfxVolume => sfxVolume;

        public float DuckedMusic => duckedMusic;

        public float DuckFade => duckFade;

        public float MusicFadeIn => musicFadeIn;

        public float LowHealthCutoff => lowHealthCutoff;

        private void OnEnable()
        {
            if (!instances.Contains(this))
            {
                instances.Add(this);
            }
        }

        private void OnDisable()
        {
            instances.Remove(this);
        }

        public int ScaleCount(int count)
        {
            return Mathf.Max(0, Mathf.RoundToInt(count * ParticleScale));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            for (int i = 0; i < instances.Count; i++)
            {
                if (instances[i] != null)
                {
                    instances[i].options = null;
                }
            }
        }
    }
}
