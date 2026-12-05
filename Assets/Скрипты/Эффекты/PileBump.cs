using System.Collections;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class PileBump : MonoBehaviour
    {
        [Tooltip("Что вздрагивает: обычно сама стопка.")]
        [SerializeField] private Transform target;
        [SerializeField, Range(0f, 0.5f)] private float scalePunch = 0.08f;
        [SerializeField, Range(0f, 0.5f)] private float hop = 0.06f;
        [SerializeField, Range(0.05f, 1f)] private float duration = 0.25f;

        private Vector3 baseScale;
        private Vector3 basePosition;
        private Coroutine routine;

        private void Awake()
        {
            if (target == null)
            {
                target = transform;
            }
            baseScale = target.localScale;
            basePosition = target.localPosition;
        }

        public void Bump(float strength)
        {
            if (!isActiveAndEnabled || strength <= 0f)
            {
                return;
            }
            Tween.Restart(this, ref routine, BumpRoutine(strength));
        }

        private IEnumerator BumpRoutine(float strength)
        {
            yield return Tween.Punch(duration, value =>
            {
                target.localScale = baseScale * (1f + value * scalePunch * strength);
                target.localPosition = basePosition + new Vector3(0f, value * hop * strength, 0f);
            });
            target.localScale = baseScale;
            target.localPosition = basePosition;
            routine = null;
        }
    }
}
