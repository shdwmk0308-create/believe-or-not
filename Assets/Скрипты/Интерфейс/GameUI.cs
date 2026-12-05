using System;
using System.Collections;
using LieGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LieGame.Game
{
    public sealed class GameUI : MonoBehaviour
    {
        [Serializable]
        private struct KindButton
        {
            [SerializeField] private CardKind kind;
            [SerializeField] private Button button;
            [SerializeField] private TMP_Text label;

            public CardKind Kind => kind;
            public Button Button => button;
            public TMP_Text Label => label;
        }

        [Header("Выбор карт")]
        [SerializeField] private CanvasGroup selectionGroup;
        [SerializeField] private TMP_Text selectionCounterLabel;
        [SerializeField] private Button playButton;
        [SerializeField] private Button cancelSelectionButton;
        [SerializeField] private Button discardSetButton;
        [SerializeField] private TMP_Text discardSetLabel;

        [Header("Заявление")]
        [SerializeField] private CanvasGroup claimGroup;
        [SerializeField] private KindButton[] claimButtons;
        [SerializeField] private Button backButton;

        [Header("Вердикт")]
        [SerializeField] private CanvasGroup verdictGroup;
        [SerializeField] private Button believeButton;
        [SerializeField] private Button disbelieveButton;
        [SerializeField] private TMP_Text believeLabel;
        [SerializeField] private TMP_Text disbelieveLabel;

        [Header("Баннер")]
        [SerializeField] private CanvasGroup bannerGroup;
        [SerializeField] private RectTransform bannerRect;
        [SerializeField] private TMP_Text bannerLabel;
        [Tooltip("Откуда въезжает баннер, смещение по X в пикселях.")]
        [SerializeField] private float bannerSlideFrom = -900f;
        [SerializeField, Range(0.05f, 2f)] private float bannerSlideDuration = 0.45f;
        [SerializeField, Range(0.05f, 2f)] private float bannerFade = 0.3f;

        private DialogueHub hub;
        private Func<CardKind, string> kindName;
        private Func<string> bannerText;
        private Func<string> discardKindName;
        private Func<string> verdictClaim;
        private int selectionCount;
        private int selectionMax = 1;
        private Coroutine bannerRoutine;
        private Vector2 bannerBase;

        public event Action OnPlayRequested;
        public event Action OnCancelSelectionRequested;
        public event Action OnDiscardSetRequested;
        public event Action OnBackRequested;
        public event Action<CardKind> OnKindChosen;
        public event Action<Verdict> OnVerdictChosen;

        private void Awake()
        {
            if (bannerRect != null)
            {
                bannerBase = bannerRect.anchoredPosition;
            }
            Listen(playButton, () => OnPlayRequested?.Invoke());
            Listen(cancelSelectionButton, () => OnCancelSelectionRequested?.Invoke());
            Listen(discardSetButton, () => OnDiscardSetRequested?.Invoke());
            Listen(backButton, () => OnBackRequested?.Invoke());
            Listen(believeButton, () => OnVerdictChosen?.Invoke(Verdict.Believe));
            Listen(disbelieveButton, () => OnVerdictChosen?.Invoke(Verdict.Disbelieve));
            if (claimButtons != null)
            {
                for (int i = 0; i < claimButtons.Length; i++)
                {
                    CardKind kind = claimButtons[i].Kind;
                    if (claimButtons[i].Button != null)
                    {
                        claimButtons[i].Button.onClick.AddListener(() => OnKindChosen?.Invoke(kind));
                    }
                }
            }
            HideAll();
        }

        public static void SetVisible(CanvasGroup group, bool isVisible)
        {
            if (group == null)
            {
                return;
            }
            group.alpha = isVisible ? 1f : 0f;
            group.interactable = isVisible;
            group.blocksRaycasts = isVisible;
        }

        public void Initialize(DialogueHub dialogueHub)
        {
            hub = dialogueHub;
        }

        public void RefreshTexts()
        {
            if (bannerLabel != null && bannerText != null && bannerRoutine != null)
            {
                bannerLabel.text = bannerText();
            }
            ApplySelectionText();
            ApplyDiscardText();
            ApplyVerdictText();
            ApplyKindNames();
        }

        public void HideAll()
        {
            SetSelectionVisible(false);
            SetClaimVisible(false);
            SetVerdictVisible(false);
            HideBanner();
        }

        public void ConfigureKindButtons(Func<CardKind, bool> isAvailable, Func<CardKind, string> getName)
        {
            kindName = getName;
            if (claimButtons == null)
            {
                return;
            }
            for (int i = 0; i < claimButtons.Length; i++)
            {
                bool isKindAvailable = isAvailable == null || isAvailable(claimButtons[i].Kind);
                if (claimButtons[i].Button != null)
                {
                    claimButtons[i].Button.gameObject.SetActive(isKindAvailable);
                }
            }
            ApplyKindNames();
        }

        public void SetSelectionVisible(bool isVisible)
        {
            SetVisible(selectionGroup, isVisible);
        }

        public void SetSelectionCount(int count, int max)
        {
            selectionCount = count;
            selectionMax = max;
            ApplySelectionText();
            if (playButton != null)
            {
                playButton.interactable = count > 0;
            }
            if (cancelSelectionButton != null)
            {
                cancelSelectionButton.interactable = count > 0;
            }
        }

        public void SetDiscardSet(Func<string> kind)
        {
            discardKindName = kind;
            if (discardSetButton == null)
            {
                return;
            }
            discardSetButton.gameObject.SetActive(kind != null);
            ApplyDiscardText();
        }

        public void SetClaimVisible(bool isVisible)
        {
            SetVisible(claimGroup, isVisible);
        }

        public void ShowVerdict(Func<string> claimText)
        {
            verdictClaim = claimText;
            ApplyVerdictText();
            SetVerdictVisible(true);
        }

        public void SetVerdictVisible(bool isVisible)
        {
            SetVisible(verdictGroup, isVisible);
        }

        public Coroutine ShowBanner(Func<string> text, float duration)
        {
            if (bannerRoutine != null)
            {
                StopCoroutine(bannerRoutine);
            }
            bannerText = text;
            bannerRoutine = StartCoroutine(BannerRoutine(duration));
            return bannerRoutine;
        }

        public void HideBanner()
        {
            if (bannerRoutine != null)
            {
                StopCoroutine(bannerRoutine);
                bannerRoutine = null;
            }
            SetVisible(bannerGroup, false);
            if (bannerRect != null)
            {
                bannerRect.anchoredPosition = bannerBase;
            }
        }

        private void ApplySelectionText()
        {
            if (selectionCounterLabel == null || hub == null)
            {
                return;
            }
            string hint = hub.Ui(UiTextIds.DragHint);
            selectionCounterLabel.text = selectionCount == 0 && !string.IsNullOrEmpty(hint) ? hint : hub.UiFormat(UiTextIds.SelectionCounter, selectionCount, selectionMax);
        }

        private void ApplyDiscardText()
        {
            if (discardSetLabel != null && hub != null && discardKindName != null)
            {
                discardSetLabel.text = hub.UiFormat(UiTextIds.DiscardSetButton, discardKindName());
            }
        }

        private void ApplyVerdictText()
        {
            if (hub == null || verdictClaim == null)
            {
                return;
            }
            string claim = verdictClaim();
            if (believeLabel != null)
            {
                believeLabel.text = hub.UiFormat(UiTextIds.BelieveButton, claim);
            }
            if (disbelieveLabel != null)
            {
                disbelieveLabel.text = hub.UiFormat(UiTextIds.DisbelieveButton, claim);
            }
        }

        private void ApplyKindNames()
        {
            if (claimButtons == null || kindName == null)
            {
                return;
            }
            for (int i = 0; i < claimButtons.Length; i++)
            {
                if (claimButtons[i].Label != null)
                {
                    claimButtons[i].Label.text = kindName(claimButtons[i].Kind);
                }
            }
        }

        private IEnumerator BannerRoutine(float duration)
        {
            if (bannerLabel != null)
            {
                bannerLabel.text = bannerText != null ? bannerText() : string.Empty;
            }
            if (bannerGroup == null)
            {
                bannerRoutine = null;
                yield break;
            }
            bannerGroup.interactable = false;
            bannerGroup.blocksRaycasts = false;
            bannerGroup.alpha = 1f;
            if (bannerRect != null)
            {
                yield return Tween.Run(0f, 1f, bannerSlideDuration, EaseType.OutBack, value => bannerRect.anchoredPosition = bannerBase + new Vector2(bannerSlideFrom * (1f - value), 0f));
            }
            yield return new WaitForSeconds(duration);
            yield return Tween.Run(1f, 0f, bannerFade, EaseType.InQuad, value => bannerGroup.alpha = value);
            if (bannerRect != null)
            {
                bannerRect.anchoredPosition = bannerBase;
            }
            bannerRoutine = null;
        }

        private static void Listen(Button button, UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }
    }
}
