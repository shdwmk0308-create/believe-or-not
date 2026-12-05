using System;

namespace LieGame.Core
{
    public enum Language
    {
        Russian,
        English
    }

    public interface ILanguageStorage
    {
        bool TryLoad(out Language language);
        void Save(Language language);
    }

    public sealed class MemoryLanguageStorage : ILanguageStorage
    {
        private Language? saved;

        public MemoryLanguageStorage(Language? saved = null)
        {
            this.saved = saved;
        }

        public int SaveCount { get; private set; }
        public Language? Saved => saved;

        public bool TryLoad(out Language language)
        {
            language = saved ?? Language.Russian;
            return saved.HasValue;
        }

        public void Save(Language language)
        {
            saved = language;
            SaveCount++;
        }
    }

    public sealed class LanguageSelection
    {
        private readonly ILanguageStorage storage;

        public event Action<Language> Changed;

        public LanguageSelection(ILanguageStorage storage, Language fallback)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
            if (storage.TryLoad(out Language saved))
            {
                Current = saved;
                IsChosen = true;
            }
            else
            {
                Current = fallback;
                IsChosen = false;
            }
        }

        public Language Current { get; private set; }

        public bool IsChosen { get; private set; }

        public void Choose(Language language)
        {
            bool hasChanged = language != Current;
            Current = language;
            IsChosen = true;
            storage.Save(language);
            if (hasChanged)
            {
                Changed?.Invoke(language);
            }
        }

        public void Preview(Language language)
        {
            if (language == Current)
            {
                return;
            }
            Current = language;
            Changed?.Invoke(language);
        }
    }

    public static class Languages
    {
        public static readonly Language[] All = { Language.Russian, Language.English };

        public static Language FromSystemLanguage(string systemLanguageName)
        {
            switch (systemLanguageName)
            {
                case "Russian":
                case "Ukrainian":
                case "Belarusian":
                    return Language.Russian;
                default:
                    return Language.English;
            }
        }

        public static string Code(Language language)
        {
            return language == Language.English ? "en" : "ru";
        }

        public static bool TryParse(string code, out Language language)
        {
            switch (code)
            {
                case "ru":
                    language = Language.Russian;
                    return true;
                case "en":
                    language = Language.English;
                    return true;
                default:
                    language = Language.Russian;
                    return false;
            }
        }

        public static string Pick(string ru, string en, Language language, out bool hasFallenBack)
        {
            string wanted = language == Language.English ? en : ru;
            string other = language == Language.English ? ru : en;
            if (!string.IsNullOrWhiteSpace(wanted))
            {
                hasFallenBack = false;
                return wanted;
            }
            hasFallenBack = !string.IsNullOrWhiteSpace(other);
            return hasFallenBack ? other : wanted ?? string.Empty;
        }
    }
}
