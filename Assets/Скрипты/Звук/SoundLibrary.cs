using System;
using UnityEngine;

namespace LieGame.Game
{
    public enum SoundEvent
    {
        Deal,
        Draw,
        Select,
        Deselect,
        Place,
        Flip,
        Land,
        Discard,
        ButtonHover,
        ButtonClick,
        Believe,
        Disbelieve,
        Match,
        Mismatch,
        Damage,
        Heal,
        Question,
        CorrectAnswer,
        WrongAnswer,
        TextBlip,
        RoundStart,
        RoundEnd,
        Victory,
        Defeat,
        PickUp,
        TrustUp,
        TrustDown,
        MenuOpen
    }

    [Serializable]
    public struct SoundEntry
    {
        [Tooltip("Клипы события, при воспроизведении выбирается случайный. Пусто — событие молча пропускается.")]
        [SerializeField] private AudioClip[] clips;
        [Tooltip("Громкость события.")]
        [SerializeField, Range(0f, 1f)] private float volume;
        [Tooltip("Случайный разброс высоты тона (±).")]
        [SerializeField, Range(0f, 0.5f)] private float pitchVariance;

        public SoundEntry(float volume, float pitchVariance)
        {
            clips = Array.Empty<AudioClip>();
            this.volume = volume;
            this.pitchVariance = pitchVariance;
        }

        public AudioClip[] Clips => clips ?? Array.Empty<AudioClip>();
        public float Volume => volume;
        public float PitchVariance => pitchVariance;
        public bool HasClips => clips != null && clips.Length > 0;
    }

    [CreateAssetMenu(fileName = "БиблиотекаЗвуков", menuName = "Верю-Не верю/Библиотека звуков")]
    public sealed class SoundLibrary : ScriptableObject
    {
        [Header("Карты")]
        [SerializeField] private SoundEntry deal = new SoundEntry(0.6f, 0.08f);
        [SerializeField] private SoundEntry draw = new SoundEntry(0.6f, 0.08f);
        [SerializeField] private SoundEntry select = new SoundEntry(0.7f, 0.05f);
        [SerializeField] private SoundEntry deselect = new SoundEntry(0.5f, 0.05f);
        [SerializeField] private SoundEntry place = new SoundEntry(0.8f, 0.06f);
        [SerializeField] private SoundEntry flip = new SoundEntry(0.7f, 0.08f);
        [SerializeField] private SoundEntry land = new SoundEntry(0.6f, 0.1f);
        [SerializeField] private SoundEntry discard = new SoundEntry(0.6f, 0.1f);
        [Tooltip("Карту взяли из руки.")]
        [SerializeField] private SoundEntry pickUp = new SoundEntry(0.5f, 0.1f);

        [Header("Интерфейс")]
        [SerializeField] private SoundEntry buttonHover = new SoundEntry(0.35f, 0.05f);
        [SerializeField] private SoundEntry buttonClick = new SoundEntry(0.7f, 0.04f);

        [Header("Решения и вскрытие")]
        [SerializeField] private SoundEntry believe = new SoundEntry(0.8f, 0f);
        [SerializeField] private SoundEntry disbelieve = new SoundEntry(0.8f, 0f);
        [SerializeField] private SoundEntry match = new SoundEntry(0.8f, 0.04f);
        [SerializeField] private SoundEntry mismatch = new SoundEntry(0.9f, 0.04f);

        [Header("Здоровье")]
        [SerializeField] private SoundEntry damage = new SoundEntry(0.9f, 0.08f);
        [SerializeField] private SoundEntry heal = new SoundEntry(0.7f, 0.04f);

        [Header("Вопросы")]
        [SerializeField] private SoundEntry question = new SoundEntry(0.7f, 0f);
        [SerializeField] private SoundEntry correctAnswer = new SoundEntry(0.8f, 0f);
        [SerializeField] private SoundEntry wrongAnswer = new SoundEntry(0.8f, 0f);

        [Header("Текст")]
        [SerializeField] private SoundEntry textBlip = new SoundEntry(0.4f, 0.12f);

        [Header("Доверие")]
        [Tooltip("Доверие девушки выросло.")]
        [SerializeField] private SoundEntry trustUp = new SoundEntry(0.6f, 0.03f);
        [Tooltip("Доверие девушки упало.")]
        [SerializeField] private SoundEntry trustDown = new SoundEntry(0.6f, 0.03f);

        [Header("Меню")]
        [Tooltip("Открылась панель меню или пауза.")]
        [SerializeField] private SoundEntry menuOpen = new SoundEntry(0.5f, 0.02f);

        [Header("Раунды и матч")]
        [SerializeField] private SoundEntry roundStart = new SoundEntry(0.8f, 0f);
        [SerializeField] private SoundEntry roundEnd = new SoundEntry(0.8f, 0f);
        [SerializeField] private SoundEntry victory = new SoundEntry(0.9f, 0f);
        [SerializeField] private SoundEntry defeat = new SoundEntry(0.9f, 0f);

        [Header("Музыка")]
        [Tooltip("Фоновая музыка партии, играет по кругу.")]
        [SerializeField] private AudioClip music;
        [Tooltip("Музыка главного меню, играет по кругу.")]
        [SerializeField] private AudioClip menuMusic;

        public AudioClip Music => music;
        public AudioClip MenuMusic => menuMusic;

        public SoundEntry Get(SoundEvent soundEvent)
        {
            switch (soundEvent)
            {
                case SoundEvent.Deal: return deal;
                case SoundEvent.Draw: return draw;
                case SoundEvent.Select: return select;
                case SoundEvent.Deselect: return deselect;
                case SoundEvent.Place: return place;
                case SoundEvent.Flip: return flip;
                case SoundEvent.Land: return land;
                case SoundEvent.Discard: return discard;
                case SoundEvent.ButtonHover: return buttonHover;
                case SoundEvent.ButtonClick: return buttonClick;
                case SoundEvent.Believe: return believe;
                case SoundEvent.Disbelieve: return disbelieve;
                case SoundEvent.Match: return match;
                case SoundEvent.Mismatch: return mismatch;
                case SoundEvent.Damage: return damage;
                case SoundEvent.Heal: return heal;
                case SoundEvent.Question: return question;
                case SoundEvent.CorrectAnswer: return correctAnswer;
                case SoundEvent.WrongAnswer: return wrongAnswer;
                case SoundEvent.TextBlip: return textBlip;
                case SoundEvent.RoundStart: return roundStart;
                case SoundEvent.RoundEnd: return roundEnd;
                case SoundEvent.Victory: return victory;
                case SoundEvent.Defeat: return defeat;
                case SoundEvent.PickUp: return pickUp;
                case SoundEvent.TrustUp: return trustUp;
                case SoundEvent.TrustDown: return trustDown;
                case SoundEvent.MenuOpen: return menuOpen;
                default: return default;
            }
        }
    }
}
