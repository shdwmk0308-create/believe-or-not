using UnityEngine;

namespace LieGame.Game
{
    public sealed class TableDropZone : MonoBehaviour
    {
        [Tooltip("Размер невидимой зоны стола, куда можно бросить карту, в единицах мира.")]
        [SerializeField] private Vector2 size = new Vector2(8.2f, 3f);

        public bool Contains(Vector3 worldPoint)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.y) <= size.y * 0.5f;
        }
    }
}
