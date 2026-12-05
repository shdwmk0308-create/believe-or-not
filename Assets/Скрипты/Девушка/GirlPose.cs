using System.Collections;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class GirlPose
    {
        private const float BreathWidthShare = 0.3f;
        private const float TwitchDecaySpeed = 12f;
        private const float TwitchSquash = 0.025f;
        private const float FlinchSideShare = 0.4f;
        private const float FlinchAngle = 3f;
        private const float TiltDuration = 0.4f;

        private readonly MonoBehaviour host;
        private readonly Transform root;
        private readonly Vector3 basePosition;
        private readonly Quaternion baseRotation;
        private readonly Vector3 baseScale;
        private readonly float breathScale;
        private readonly float breathSpeed;
        private readonly float swayAngle;
        private readonly float flinchDistance;
        private readonly float flinchDuration;
        private readonly float questionTilt;
        private Coroutine flinchRoutine;
        private Coroutine tiltRoutine;
        private float flinch;
        private float tiltAngle;
        private float twitch;

        public GirlPose(MonoBehaviour host, Transform root, float breathScale, float breathSpeed, float swayAngle, float flinchDistance, float flinchDuration, float questionTilt)
        {
            this.host = host;
            this.root = root;
            this.breathScale = breathScale;
            this.breathSpeed = breathSpeed;
            this.swayAngle = swayAngle;
            this.flinchDistance = flinchDistance;
            this.flinchDuration = flinchDuration;
            this.questionTilt = questionTilt;
            basePosition = root.localPosition;
            baseRotation = root.localRotation;
            baseScale = root.localScale;
        }

        public Vector2 TellOffset { get; private set; }
        public float TellAngle { get; private set; }

        public void SetTell(Vector2 offset, float angle)
        {
            TellOffset = offset;
            TellAngle = angle;
        }

        public void Twitch()
        {
            twitch = 1f;
        }

        public void Flinch()
        {
            Tween.Restart(host, ref flinchRoutine, FlinchRoutine());
        }

        public void SetTilt(bool isTilted)
        {
            if (!host.isActiveAndEnabled)
            {
                tiltAngle = 0f;
                return;
            }
            Tween.Restart(host, ref tiltRoutine, Tween.Run(tiltAngle, isTilted ? questionTilt : 0f, TiltDuration, EaseType.OutBack, value => tiltAngle = value, () => tiltRoutine = null));
        }

        public void Update()
        {
            float phase = Time.unscaledTime * breathSpeed * Mathf.PI * 2f;
            float breath = (Mathf.Sin(phase) * 0.5f + 0.5f) * breathScale;
            twitch = Mathf.MoveTowards(twitch, 0f, Time.deltaTime * TwitchDecaySpeed);
            float squash = twitch * TwitchSquash;
            root.localScale = new Vector3(baseScale.x * (1f - breath * BreathWidthShare + squash * 0.5f), baseScale.y * (1f + breath - squash), baseScale.z);
            root.localPosition = basePosition + new Vector3(flinch * flinchDistance * FlinchSideShare + TellOffset.x, -flinch * flinchDistance + TellOffset.y, 0f);
            float angle = Mathf.Sin(phase * 0.5f) * swayAngle + tiltAngle + TellAngle - flinch * FlinchAngle;
            root.localRotation = baseRotation * Quaternion.Euler(0f, 0f, angle);
        }

        private IEnumerator FlinchRoutine()
        {
            yield return Tween.Punch(flinchDuration, value => flinch = value);
            flinchRoutine = null;
        }
    }
}
