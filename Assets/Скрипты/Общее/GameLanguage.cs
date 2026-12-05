using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class PlayerPrefsLanguageStorage : ILanguageStorage
    {
        public const string Key = "game_language";

        public bool TryLoad(out Language language)
        {
            return Languages.TryParse(PlayerPrefs.GetString(Key, string.Empty), out language);
        }

        public void Save(Language language)
        {
            PlayerPrefs.SetString(Key, Languages.Code(language));
            PlayerPrefs.Save();
        }
    }

    [CreateAssetMenu(fileName = "ЯзыкИгры", menuName = "Верю-Не верю/Язык игры")]
    public sealed class GameLanguage : ScriptableObject
    {
        private static readonly List<GameLanguage> instances = new List<GameLanguage>();

        [NonSerialized] private LanguageSelection selection;
        [NonSerialized] private ILanguageStorage storage;

        public event Action<Language> OnLanguageChanged;

        public Language Current => Selection.Current;

        public bool IsChosen => Selection.IsChosen;

        private LanguageSelection Selection
        {
            get
            {
                if (selection == null)
                {
                    selection = new LanguageSelection(storage ?? new PlayerPrefsLanguageStorage(), SystemLanguage());
                    selection.Changed += Raise;
                }
                return selection;
            }
        }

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

        public static Language SystemLanguage()
        {
            return Languages.FromSystemLanguage(Application.systemLanguage.ToString());
        }

        public void UseStorage(ILanguageStorage languageStorage)
        {
            storage = languageStorage;
            ResetSelection();
        }

        public void Choose(Language language)
        {
            Selection.Choose(language);
        }

        public void Preview(Language language)
        {
            Selection.Preview(language);
        }

        public void ResetSelection()
        {
            if (selection != null)
            {
                selection.Changed -= Raise;
            }
            selection = null;
        }

        private void Raise(Language language)
        {
            OnLanguageChanged?.Invoke(language);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState()
        {
            for (int i = 0; i < instances.Count; i++)
            {
                if (instances[i] != null)
                {
                    instances[i].ResetSelection();
                    instances[i].storage = null;
                    instances[i].OnLanguageChanged = null;
                }
            }
        }
    }
}
