using TMPro;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class DeckView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] layers;
        [SerializeField] private TMP_Text countLabel;
        [SerializeField] private Transform spawnPoint;

        private int capacity;
        private int count;

        public int Count => count;

        public Vector3 SpawnPosition
        {
            get
            {
                SpriteRenderer top = GetTopLayer();
                if (top != null)
                {
                    return top.transform.position;
                }
                return spawnPoint != null ? spawnPoint.position : transform.position;
            }
        }

        public Quaternion SpawnRotation
        {
            get
            {
                SpriteRenderer top = GetTopLayer();
                if (top != null)
                {
                    return top.transform.rotation;
                }
                return spawnPoint != null ? spawnPoint.rotation : transform.rotation;
            }
        }

        public void Init(int deckCapacity, int startCount)
        {
            capacity = Mathf.Max(0, deckCapacity);
            SetCount(startCount);
        }

        public void SetCount(int value)
        {
            count = Mathf.Max(0, value);
            int visible = GetVisibleLayers();
            if (layers != null)
            {
                for (int i = 0; i < layers.Length; i++)
                {
                    if (layers[i] != null)
                    {
                        layers[i].enabled = i < visible;
                    }
                }
            }
            if (countLabel != null)
            {
                countLabel.text = count.ToString();
            }
        }

        private int GetVisibleLayers()
        {
            int total = layers != null ? layers.Length : 0;
            if (count <= 0 || capacity <= 0 || total == 0)
            {
                return 0;
            }
            return Mathf.Clamp(Mathf.CeilToInt((float)count * total / capacity), 1, total);
        }

        private SpriteRenderer GetTopLayer()
        {
            int visible = GetVisibleLayers();
            for (int i = visible - 1; i >= 0; i--)
            {
                if (layers[i] != null)
                {
                    return layers[i];
                }
            }
            return null;
        }
    }
}
