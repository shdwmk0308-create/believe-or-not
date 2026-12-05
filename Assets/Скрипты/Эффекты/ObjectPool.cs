using System.Collections.Generic;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class ObjectPool<T> where T : Component
    {
        private readonly T template;
        private readonly Transform parent;
        private readonly Stack<T> free = new Stack<T>();

        public ObjectPool(T template, Transform parent, int prewarm)
        {
            this.template = template;
            this.parent = parent;
            if (template != null)
            {
                template.gameObject.SetActive(false);
                for (int i = 0; i < prewarm; i++)
                {
                    Release(Create());
                }
            }
        }

        public bool IsValid => template != null;

        public T Get()
        {
            if (template == null)
            {
                return null;
            }
            T item = null;
            while (free.Count > 0 && item == null)
            {
                item = free.Pop();
            }
            if (item == null)
            {
                item = Create();
            }
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            if (item == null)
            {
                return;
            }
            item.gameObject.SetActive(false);
            free.Push(item);
        }

        private T Create()
        {
            T item = Object.Instantiate(template, parent);
            item.name = template.name;
            return item;
        }
    }
}
