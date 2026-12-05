using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class DiscardPileView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer layerTemplate;
        [SerializeField, Min(1)] private int maxVisible = 12;
        [SerializeField] private Vector2 maxOffset = new Vector2(0.12f, 0.1f);
        [SerializeField] private float maxAngle = 12f;
        [SerializeField] private float heightStep = 0.012f;
        [SerializeField] private int baseSortingOrder = 100;
        [SerializeField] private TMP_Text countLabel;

        private readonly List<SpriteRenderer> layers = new List<SpriteRenderer>();
        private int count;

        public int Count => count;

        public Vector3 NextPosition
        {
            get
            {
                EnsureLayers();
                if (layers.Count == 0)
                {
                    return transform.position;
                }
                return layers[Mathf.Min(count, layers.Count - 1)].transform.position;
            }
        }

        public Quaternion NextRotation
        {
            get
            {
                EnsureLayers();
                if (layers.Count == 0)
                {
                    return transform.rotation;
                }
                return layers[Mathf.Min(count, layers.Count - 1)].transform.rotation;
            }
        }

        private void Awake()
        {
            EnsureLayers();
            Refresh();
        }

        public void Add(int amount)
        {
            count += Mathf.Max(0, amount);
            Refresh();
        }

        public void Clear()
        {
            count = 0;
            EnsureLayers();
            for (int i = 0; i < layers.Count; i++)
            {
                Scatter(layers[i], i);
            }
            Refresh();
        }

        private void EnsureLayers()
        {
            if (layers.Count > 0 || layerTemplate == null)
            {
                return;
            }
            layerTemplate.enabled = false;
            for (int i = 0; i < maxVisible; i++)
            {
                SpriteRenderer layer = Instantiate(layerTemplate, transform);
                layer.name = layerTemplate.name + "_" + (i + 1);
                layer.sortingOrder = baseSortingOrder + i;
                Scatter(layer, i);
                layers.Add(layer);
            }
        }

        private void Scatter(SpriteRenderer layer, int index)
        {
            Vector3 offset = new Vector3(Random.Range(-maxOffset.x, maxOffset.x), Random.Range(-maxOffset.y, maxOffset.y) + index * heightStep, 0f);
            layer.transform.localPosition = layerTemplate.transform.localPosition + offset;
            layer.transform.localRotation = layerTemplate.transform.localRotation * Quaternion.Euler(0f, 0f, Random.Range(-maxAngle, maxAngle));
            layer.transform.localScale = layerTemplate.transform.localScale;
        }

        private void Refresh()
        {
            int visible = Mathf.Min(count, layers.Count);
            for (int i = 0; i < layers.Count; i++)
            {
                layers[i].enabled = i < visible;
            }
            if (countLabel != null)
            {
                countLabel.text = count.ToString();
            }
        }
    }
}
