using System;
using System.Collections.Generic;
using LieGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class MemoriesPanel : MonoBehaviour
    {
        [SerializeField] private MenuPanel panel;
        [Tooltip("Объект «Диалоги»: фрагменты истории и подписи.")]
        [SerializeField] private DialogueHub hub;
        [Tooltip("Контейнер строк списка (Content у ScrollRect).")]
        [SerializeField] private RectTransform content;
        [Tooltip("Образец строки (выключен): по нему список заполняется по числу фрагментов.")]
        [SerializeField] private TMP_Text entryTemplate;
        [Tooltip("Счётчик «Открыто: N / M».")]
        [SerializeField] private TMP_Text progressLabel;
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private Color unlockedColor = Color.white;
        [SerializeField] private Color lockedColor = Color.white;

        private readonly List<TMP_Text> entries = new List<TMP_Text>();

        public event Action Closed;

        public bool IsOpen => panel != null && panel.IsOpen;

        private void Awake()
        {
            if (panel != null)
            {
                panel.BackRequested += Back;
            }
            if (entryTemplate != null)
            {
                entryTemplate.gameObject.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (hub != null)
            {
                hub.LanguageChanged += Refresh;
            }
        }

        private void OnDisable()
        {
            if (hub != null)
            {
                hub.LanguageChanged -= Refresh;
            }
        }

        public void Open()
        {
            Refresh();
            if (panel != null)
            {
                panel.Open();
            }
            if (scroll != null)
            {
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        public void Close()
        {
            if (panel != null)
            {
                panel.Close();
            }
        }

        public void Back()
        {
            Close();
            Closed?.Invoke();
        }

        public void Refresh()
        {
            StoryFragments story = hub != null ? hub.Story : null;
            int total = story != null ? story.Count : 0;
            PlayerStory progress = new PlayerStory(total, new PlayerPrefsProgressStorage());
            int unlocked = progress.UnlockedCount;
            EnsureEntries(total);
            Language language = hub != null ? hub.CurrentLanguage : Language.Russian;
            string locked = hub != null ? hub.Ui(UiTextIds.MemoriesLocked) : "???";
            for (int i = 0; i < entries.Count; i++)
            {
                TMP_Text entry = entries[i];
                bool isActive = i < total;
                entry.gameObject.SetActive(isActive);
                if (!isActive)
                {
                    continue;
                }
                bool isOpen = i < unlocked;
                entry.text = isOpen ? story.Get(i, language) : locked;
                entry.color = isOpen ? unlockedColor : lockedColor;
            }
            if (progressLabel != null && hub != null)
            {
                progressLabel.text = hub.UiFormat(UiTextIds.MemoriesProgress, unlocked, total);
            }
        }

        private void EnsureEntries(int count)
        {
            if (entryTemplate == null || content == null)
            {
                return;
            }
            while (entries.Count < count)
            {
                TMP_Text entry = Instantiate(entryTemplate, content);
                entry.name = entryTemplate.name + "_" + (entries.Count + 1);
                entries.Add(entry);
            }
        }
    }
}
