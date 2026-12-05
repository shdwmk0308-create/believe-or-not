using TMPro;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class LocalizedLabel : MonoBehaviour
    {
        [Tooltip("Идентификатор записи в «ТекстыИнтерфейса» (латиницей, например playButton).")]
        [SerializeField] private string textId;
        [Tooltip("Надпись, в которую подставляется текст.")]
        [SerializeField] private TMP_Text label;
        [Tooltip("Объект «Диалоги» этой сцены: откуда брать тексты и язык.")]
        [SerializeField] private DialogueHub hub;

        public string TextId => textId;
        public TMP_Text Label => label;
        public DialogueHub Hub => hub;

        private void OnEnable()
        {
            if (hub != null)
            {
                hub.LanguageChanged += Refresh;
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (hub != null)
            {
                hub.LanguageChanged -= Refresh;
            }
        }

        public void Refresh()
        {
            if (label == null || hub == null || string.IsNullOrEmpty(textId))
            {
                return;
            }
            label.text = hub.Ui(textId);
        }
    }
}
