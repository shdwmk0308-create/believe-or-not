using System;
using LieGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private MenuPanel panel;
        [Tooltip("«НастройкиЭффектов»: значения по умолчанию. Выбор игрока хранится в PlayerPrefs.")]
        [SerializeField] private EffectsSettings effects;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Toggle reduceFlashesToggle;
        [SerializeField] private Slider shakeSlider;

        public event Action Closed;

        public bool IsOpen => panel != null && panel.IsOpen;

        private PlayerOptions Options => effects != null ? effects.Options : null;

        private void Awake()
        {
            if (musicSlider != null)
            {
                musicSlider.onValueChanged.AddListener(value => Options?.SetMusicVolume(value));
            }
            if (reduceFlashesToggle != null)
            {
                reduceFlashesToggle.onValueChanged.AddListener(value => Options?.SetReduceFlashes(value));
            }
            if (shakeSlider != null)
            {
                shakeSlider.maxValue = PlayerOptions.MaxShake;
                shakeSlider.onValueChanged.AddListener(value => Options?.SetShakeIntensity(value));
            }
            if (panel != null)
            {
                panel.BackRequested += Back;
            }
        }

        public void Open()
        {
            PlayerOptions options = Options;
            if (options != null)
            {
                if (musicSlider != null)
                {
                    musicSlider.SetValueWithoutNotify(options.MusicVolume);
                }
                if (reduceFlashesToggle != null)
                {
                    reduceFlashesToggle.SetIsOnWithoutNotify(options.AreFlashesReduced);
                }
                if (shakeSlider != null)
                {
                    shakeSlider.SetValueWithoutNotify(options.ShakeIntensity);
                }
            }
            if (panel != null)
            {
                panel.Open();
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
    }
}
