using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class CardPose
    {
        private const float DefaultLiftStiffness = 180f;
        private const float DefaultLiftDamping = 14f;
        private const float DefaultDragScale = 1.12f;
        private const float DragLiftSpeed = 7f;
        private const float DragTiltSharpness = 16f;
        private const float HoverTiltSharpness = 10f;
        private const float DragTiltPerSpeed = 0.08f;
        private const float RaiseShadowGrowth = 0.3f;
        private const float DragShadowGrowth = 0.8f;
        private const float ShadowOffsetGrowth = 3f;

        private readonly Transform root;
        private readonly Transform shadow;
        private readonly CardMotion motion;
        private readonly Vector3 baseScale = Vector3.one;
        private readonly Vector3 basePosition = Vector3.zero;
        private readonly Vector3 shadowBaseScale = Vector3.one;
        private readonly Vector3 shadowOffset;
        private readonly float shadowFlightGrowth;
        private float raise;
        private float raiseVelocity;
        private float dragLift;
        private Vector2 dragTilt;
        private Vector2 tilt;
        private Vector2 tiltTarget;

        public CardPose(Transform root, Transform shadow, CardMotion motion, Vector3 shadowOffset, float shadowFlightGrowth)
        {
            this.root = root;
            this.shadow = shadow;
            this.motion = motion;
            this.shadowOffset = shadowOffset;
            this.shadowFlightGrowth = shadowFlightGrowth;
            if (root != null)
            {
                baseScale = root.localScale;
                basePosition = root.localPosition;
            }
            if (shadow != null)
            {
                shadowBaseScale = shadow.localScale;
            }
        }

        public float TargetRaise { get; set; }
        public EffectsSettings Effects { get; set; }

        public void PointAt(Transform card, Vector3 worldPoint)
        {
            float tiltAmount = Effects != null ? Effects.CardTilt : 0f;
            Vector3 local = card.InverseTransformPoint(worldPoint);
            tiltTarget = new Vector2(Mathf.Clamp(-local.y, -1f, 1f) * tiltAmount, Mathf.Clamp(local.x, -1f, 1f) * tiltAmount);
        }

        public void SetDragVelocity(Vector2 velocity)
        {
            float amount = Effects != null ? Effects.DragTilt : 0f;
            dragTilt = new Vector2(Mathf.Clamp(velocity.y * DragTiltPerSpeed, -1f, 1f) * amount, Mathf.Clamp(-velocity.x * DragTiltPerSpeed, -1f, 1f) * amount);
        }

        public void ResetDragTilt()
        {
            dragTilt = Vector2.zero;
        }

        public void Update(float delta, bool isDragging, bool isHovered)
        {
            float stiffness = Effects != null ? Effects.LiftStiffness : DefaultLiftStiffness;
            float damping = Effects != null ? Effects.LiftDamping : DefaultLiftDamping;
            raiseVelocity += (TargetRaise - raise) * stiffness * delta;
            raiseVelocity *= Mathf.Exp(-damping * delta);
            raise += raiseVelocity * delta;
            dragLift = Mathf.MoveTowards(dragLift, isDragging ? 1f : 0f, delta * DragLiftSpeed);
            Vector2 tiltGoal = isDragging ? dragTilt : isHovered ? tiltTarget : Vector2.zero;
            tilt = Vector2.Lerp(tilt, tiltGoal, 1f - Mathf.Exp(-(isDragging ? DragTiltSharpness : HoverTiltSharpness) * delta));
        }

        public void Apply(float flipAngle, float restScale, float punch)
        {
            if (root != null)
            {
                root.localPosition = basePosition + new Vector3(motion.ShakeOffset, raise, 0f);
                root.localRotation = Quaternion.Euler(tilt.x, flipAngle + tilt.y, 0f);
                float dragScale = Effects != null ? Effects.DragScale : DefaultDragScale;
                float scale = restScale * Mathf.Lerp(1f, dragScale, Easing.Evaluate(EaseType.OutBack, dragLift)) + punch;
                root.localScale = baseScale * scale;
            }
            if (shadow != null)
            {
                float lift = motion.Flight * shadowFlightGrowth + Mathf.Max(0f, raise) * RaiseShadowGrowth + dragLift * DragShadowGrowth;
                shadow.localPosition = shadowOffset * (1f + lift * ShadowOffsetGrowth);
                shadow.localScale = shadowBaseScale * (1f + lift);
            }
        }
    }
}
