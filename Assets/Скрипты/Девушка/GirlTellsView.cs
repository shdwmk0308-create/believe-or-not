using System.Collections;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class GirlTellsView : MonoBehaviour
    {
        [SerializeField] private GirlController girl;

        [Header("Отводит взгляд")]
        [Tooltip("Смещение спрайта в сторону, единицы мира.")]
        [SerializeField] private Vector2 lookAwayOffset = new Vector2(-0.12f, 0f);
        [Tooltip("Поворот головы в сторону, градусы.")]
        [SerializeField, Range(-15f, 15f)] private float lookAwayAngle = 4f;
        [SerializeField, Range(0.1f, 2f)] private float lookAwayHold = 0.6f;

        [Header("Трогает ленту (временно: подъём и наклон всего спрайта)")]
        [SerializeField] private Vector2 ribbonLift = new Vector2(0.04f, 0.06f);
        [SerializeField, Range(-15f, 15f)] private float ribbonAngle = -3f;
        [SerializeField, Range(1, 4)] private int ribbonTouches = 2;

        [Header("Тайминг реплики")]
        [Tooltip("Пауза перед её заявлением, секунды.")]
        [SerializeField, Range(0.2f, 3f)] private float pauseBeforeLine = 1.2f;
        [Tooltip("Во сколько раз быстрее печатается «слишком быстрая» реплика.")]
        [SerializeField, Range(1f, 4f)] private float fastLineSpeed = 2.2f;

        [Header("Моргание и улыбка")]
        [SerializeField, Range(2, 6)] private int rapidBlinks = 3;
        [SerializeField, Range(0.05f, 0.5f)] private float blinkGap = 0.16f;
        [SerializeField, Range(0.2f, 2f)] private float smileHold = 0.7f;

        [Header("Плавность")]
        [SerializeField, Range(0.05f, 1f)] private float moveDuration = 0.22f;

        public float PauseBeforeLine => pauseBeforeLine;
        public float FastLineSpeed => fastLineSpeed;

        public static bool Has(IReadOnlyList<TellDefinition> tells, TellKind kind)
        {
            if (tells == null)
            {
                return false;
            }
            for (int i = 0; i < tells.Count; i++)
            {
                if (tells[i].Kind == kind)
                {
                    return true;
                }
            }
            return false;
        }

        public IEnumerator PerformAfterLine(IReadOnlyList<TellDefinition> tells)
        {
            if (tells == null)
            {
                yield break;
            }
            for (int i = 0; i < tells.Count; i++)
            {
                yield return Perform(tells[i].Kind);
            }
        }

        public IEnumerator Perform(TellKind kind)
        {
            switch (kind)
            {
                case TellKind.LookAway:
                    yield return Pose(lookAwayOffset, lookAwayAngle);
                    yield return new WaitForSeconds(lookAwayHold);
                    yield return Pose(Vector2.zero, 0f);
                    break;
                case TellKind.TouchRibbon:
                    for (int i = 0; i < ribbonTouches; i++)
                    {
                        yield return Pose(ribbonLift, ribbonAngle);
                        yield return Pose(Vector2.zero, 0f);
                    }
                    break;
                case TellKind.RapidBlink:
                    for (int i = 0; i < rapidBlinks; i++)
                    {
                        girl.Blink();
                        yield return new WaitForSeconds(blinkGap);
                    }
                    break;
                case TellKind.SlightSmile:
                    GirlExpression previous = girl.Expression;
                    girl.SetExpression(GirlExpression.Smile);
                    yield return new WaitForSeconds(smileHold);
                    girl.SetExpression(previous);
                    break;
            }
        }

        private IEnumerator Pose(Vector2 offset, float angle)
        {
            Vector2 fromOffset = girl.TellOffset;
            float fromAngle = girl.TellAngle;
            yield return Tween.Run(0f, 1f, moveDuration, EaseType.OutQuad, t => girl.SetTellPose(Vector2.Lerp(fromOffset, offset, t), Mathf.Lerp(fromAngle, angle, t)));
        }
    }
}
