using System.Collections;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class EffectsDirector : MonoBehaviour
    {
        [Header("Источники событий")]
        [SerializeField] private GameController controller;
        [SerializeField] private TableController table;
        [SerializeField] private GirlController girl;
        [SerializeField] private HealthBarView playerHealth;
        [SerializeField] private HealthBarView girlHealth;

        [Header("Исполнители")]
        [SerializeField] private CameraShake cameraShake;
        [SerializeField] private HitStop hitStop;
        [SerializeField] private ScreenOverlays overlays;
        [SerializeField] private PileBump deckBump;
        [SerializeField] private PileBump discardBump;
        [SerializeField] private LampFlicker lamp;

        [Header("Частицы на столе (образцы, выключены)")]
        [SerializeField] private ParticleSystem matchSparks;
        [SerializeField] private ParticleSystem mismatchSparks;
        [Tooltip("Пылинки в луче лампы, играют постоянно.")]
        [SerializeField] private ParticleSystem dustMotes;

        [Header("Интерфейс")]
        [Tooltip("Образец всплывающего числа, выключен. Копии берутся из пула.")]
        [SerializeField] private DamagePopupView popupTemplate;
        [SerializeField] private UiSparkles playerHealSparkles;
        [Tooltip("Индикатор доверия: откуда всплывают изменения доверия.")]
        [SerializeField] private TrustIndicatorView trustIndicator;

        [Header("Тайминги")]
        [SerializeField, Range(0f, 3f)] private float roundFadeDelay = 0.9f;
        [SerializeField, Range(0f, 2f)] private float roundFadeOut = 0.5f;
        [SerializeField, Range(0f, 2f)] private float roundFadeIn = 0.6f;
        [SerializeField, Range(0f, 3f)] private float particleLifetime = 2f;

        private const float InstantFade = 0.01f;
        private const float CriticalSlowMotionStretch = 1.5f;
        private const float CriticalDesaturateDuration = 1.2f;
        private const float DeckBumpStrength = 0.6f;

        private GameSettings settings;
        private GameRules rules;
        private ObjectPool<DamagePopupView> popups;
        private ObjectPool<ParticleSystem> matchPool;
        private ObjectPool<ParticleSystem> mismatchPool;
        private Coroutine fadeRoutine;

        private EffectsSettings Effects => settings != null ? settings.Effects : null;

        private DialogueHub Hub => controller != null ? controller.Dialogues : null;

        private void Awake()
        {
            popups = new ObjectPool<DamagePopupView>(popupTemplate, popupTemplate != null ? popupTemplate.transform.parent : transform, 4);
            matchPool = new ObjectPool<ParticleSystem>(matchSparks, matchSparks != null ? matchSparks.transform.parent : transform, 3);
            mismatchPool = new ObjectPool<ParticleSystem>(mismatchSparks, mismatchSparks != null ? mismatchSparks.transform.parent : transform, 3);
        }

        private void OnEnable()
        {
            Subscribe(true);
        }

        private void OnDisable()
        {
            Subscribe(false);
        }

        private void Subscribe(bool isSubscribing)
        {
            if (controller != null)
            {
                controller.OnMatchStarted -= HandleMatchStarted;
                controller.OnIntroStarted -= HandleIntroStarted;
                controller.OnRoundStarting -= HandleRoundStarting;
                controller.OnRoundFinished -= HandleRoundFinished;
                controller.OnMatchFinished -= HandleMatchFinished;
                controller.OnHealthShown -= HandleHealthShown;
                controller.OnRevealResolved -= HandleRevealResolved;
                controller.OnTrustShown -= HandleTrustShown;
                if (isSubscribing)
                {
                    controller.OnMatchStarted += HandleMatchStarted;
                    controller.OnIntroStarted += HandleIntroStarted;
                    controller.OnRoundStarting += HandleRoundStarting;
                    controller.OnRoundFinished += HandleRoundFinished;
                    controller.OnMatchFinished += HandleMatchFinished;
                    controller.OnHealthShown += HandleHealthShown;
                    controller.OnRevealResolved += HandleRevealResolved;
                    controller.OnTrustShown += HandleTrustShown;
                }
            }
            if (table != null)
            {
                table.OnCardDrawn -= HandleCardDrawn;
                table.OnCardRevealed -= HandleCardRevealed;
                table.OnCardDiscarded -= HandleCardDiscarded;
                if (isSubscribing)
                {
                    table.OnCardDrawn += HandleCardDrawn;
                    table.OnCardRevealed += HandleCardRevealed;
                    table.OnCardDiscarded += HandleCardDiscarded;
                }
            }
        }

        private void HandleMatchStarted(GameRules newRules)
        {
            rules = newRules;
            settings = controller.Settings;
            EffectsSettings effects = Effects;
            if (cameraShake != null)
            {
                cameraShake.Initialize(effects);
                cameraShake.Stop();
            }
            if (lamp != null)
            {
                lamp.Initialize(effects);
            }
            if (hitStop != null)
            {
                hitStop.Cancel();
            }
            if (overlays != null)
            {
                overlays.SetVignette(effects != null && effects.ShowsVignette);
                overlays.SetLowHealth(false);
                overlays.Desaturate(false, InstantFade);
                overlays.SetFade(1f);
            }
            if (dustMotes != null)
            {
                if (effects != null && effects.ShowsDust)
                {
                    dustMotes.Play();
                }
                else
                {
                    dustMotes.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
        }

        private void HandleIntroStarted()
        {
            HandleRoundStarting(0);
        }

        private void HandleRoundStarting(int round)
        {
            if (overlays == null)
            {
                return;
            }
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }
            overlays.FadeTo(0f, roundFadeIn);
            overlays.SetLowHealth(false);
        }

        private void HandleRoundFinished(PlayerId? winner)
        {
            EffectsSettings effects = Effects;
            if (hitStop != null && effects != null)
            {
                hitStop.SlowMotion(effects.SlowMotionScale, effects.SlowMotionDuration);
            }
            if (rules != null && !rules.IsGameOver && overlays != null)
            {
                Tween.Restart(this, ref fadeRoutine, FadeOutLater());
            }
        }

        private IEnumerator FadeOutLater()
        {
            yield return Tween.Delay(roundFadeDelay);
            yield return overlays.FadeTo(1f, roundFadeOut);
            fadeRoutine = null;
        }

        private void HandleMatchFinished(PlayerId winner)
        {
            EffectsSettings effects = Effects;
            if (overlays != null)
            {
                overlays.SetLowHealth(false);
            }
            if (winner == PlayerId.Girl)
            {
                if (hitStop != null && effects != null)
                {
                    hitStop.SlowMotion(effects.SlowMotionScale, effects.SlowMotionDuration * CriticalSlowMotionStretch);
                }
                if (overlays != null)
                {
                    overlays.Desaturate(true, CriticalDesaturateDuration);
                }
            }
        }

        private void HandleHealthShown(HealthChange change, int cardCount)
        {
            EffectsSettings effects = Effects;
            HealthBarView bar = change.Player == PlayerId.Human ? playerHealth : girlHealth;
            int amount = Mathf.Abs(change.Delta);
            if (change.Delta < 0)
            {
                bool isStrong = effects != null && change.Reason == HealthChangeReason.CaughtLying && cardCount >= effects.StrongMomentCards;
                ShowPopup(bar != null ? bar.PopupAnchor : null, Format(UiTextIds.DamagePopup, amount), isStrong ? PopupStyle.Critical : PopupStyle.Damage);
            }
            else if (change.Delta > 0)
            {
                ShowPopup(bar != null ? bar.PopupAnchor : null, Format(UiTextIds.HealPopup, amount), PopupStyle.Heal);
                if (change.Player == PlayerId.Human && playerHealSparkles != null && effects != null)
                {
                    playerHealSparkles.Burst(effects.ScaleCount(effects.HealSparkles));
                }
            }
            if (overlays != null)
            {
                overlays.SetLowHealth(playerHealth != null && playerHealth.IsLow && effects != null && effects.IsEnabled);
            }
        }

        private void HandleRevealResolved(RoundResult result)
        {
            EffectsSettings effects = Effects;
            if (effects == null || result.ClaimWasTrue != false || result.Count < effects.StrongMomentCards)
            {
                return;
            }
            int extra = result.Count - effects.StrongMomentCards;
            if (hitStop != null)
            {
                hitStop.Freeze((effects.HitStopDuration + effects.HitStopPerCard * result.Count) * effects.HitStopScale);
            }
            if (cameraShake != null)
            {
                cameraShake.AddImpulse(effects.DamageShake + effects.DamageShakePerCard * extra);
            }
            if (result.Claimant == PlayerId.Girl && girl != null)
            {
                girl.Flinch();
            }
        }

        private void HandleTrustShown(TrustChange change)
        {
            if (change.Reason == TrustChangeReason.Drift || change.Delta == 0 || trustIndicator == null)
            {
                return;
            }
            bool isGain = change.Delta > 0;
            ShowPopup(trustIndicator.PopupAnchor, Format(isGain ? UiTextIds.TrustGainPopup : UiTextIds.TrustLossPopup, Mathf.Abs(change.Delta)), isGain ? PopupStyle.TrustUp : PopupStyle.TrustDown);
        }

        private string Format(string id, int amount)
        {
            DialogueHub hub = Hub;
            return hub != null ? hub.UiFormat(id, amount) : amount.ToString();
        }

        private void ShowPopup(RectTransform anchor, string text, PopupStyle style)
        {
            if (anchor == null || popups == null || !popups.IsValid)
            {
                return;
            }
            popups.Get().Show(anchor, text, style, popups.Release);
        }

        private void HandleCardDrawn(PlayerId player, CardView card)
        {
            if (deckBump != null)
            {
                deckBump.Bump(DeckBumpStrength);
            }
        }

        private void HandleCardRevealed(CardView card, bool matched)
        {
            EffectsSettings effects = Effects;
            if (effects != null)
            {
                Burst(matched ? matchPool : mismatchPool, card.transform.position, effects.ScaleCount(matched ? effects.MatchSparks : effects.MismatchSparks));
            }
        }

        private void HandleCardDiscarded(CardView card)
        {
            if (discardBump != null)
            {
                discardBump.Bump(1f);
            }
        }

        private void Burst(ObjectPool<ParticleSystem> pool, Vector3 position, int count)
        {
            if (pool == null || !pool.IsValid || count <= 0)
            {
                return;
            }
            ParticleSystem system = pool.Get();
            system.transform.position = new Vector3(position.x, position.y, system.transform.position.z);
            system.Emit(count);
            StartCoroutine(ReleaseLater(pool, system));
        }

        private IEnumerator ReleaseLater(ObjectPool<ParticleSystem> pool, ParticleSystem system)
        {
            yield return Tween.Delay(particleLifetime);
            system.Clear();
            pool.Release(system);
        }
    }
}
