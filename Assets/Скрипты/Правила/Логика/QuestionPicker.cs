using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public sealed class ShuffledQuestion
    {
        private readonly List<string> options;
        private readonly int[] order;

        public ShuffledQuestion(string text, IEnumerable<string> options, int correctIndex, string comment, int[] order = null)
        {
            Text = text ?? string.Empty;
            this.options = new List<string>(options ?? Array.Empty<string>());
            CorrectIndex = correctIndex;
            this.order = order ?? Array.Empty<int>();
            Comment = comment ?? string.Empty;
        }

        public string Text { get; }
        public IReadOnlyList<string> Options => options;
        public IReadOnlyList<int> Order => order;
        public int CorrectIndex { get; }
        public string Comment { get; }

        public static bool IsValid(string text, IReadOnlyList<string> options, int correct)
        {
            return !string.IsNullOrEmpty(text)
                && options != null
                && options.Count > 0
                && correct >= 0
                && correct < options.Count;
        }

        public static ShuffledQuestion Shuffle(string text, IReadOnlyList<string> options, int correct, string comment, IRandom random)
        {
            if (!IsValid(text, options, correct))
            {
                return null;
            }
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            int count = options.Count;
            int[] order = new int[count];
            for (int i = 0; i < count; i++)
            {
                order[i] = i;
            }
            for (int i = count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int temp = order[i];
                order[i] = order[j];
                order[j] = temp;
            }
            List<string> shuffled = new List<string>(count);
            int correctIndex = 0;
            for (int i = 0; i < count; i++)
            {
                shuffled.Add(options[order[i]] ?? string.Empty);
                if (order[i] == correct)
                {
                    correctIndex = i;
                }
            }
            return new ShuffledQuestion(text, shuffled, correctIndex, comment, order);
        }
    }

    public sealed class QuestionPicker<T>
    {
        private readonly List<T> items = new List<T>();
        private readonly List<int> remaining = new List<int>();
        private readonly IRandom random;

        public QuestionPicker(IEnumerable<T> items, IRandom random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
            if (items != null)
            {
                foreach (T item in items)
                {
                    if (item != null)
                    {
                        this.items.Add(item);
                    }
                }
            }
            Refill(null);
        }

        public int Count => items.Count;
        public int RemainingCount => remaining.Count;
        public IReadOnlyList<T> Items => items;

        public List<T> Pick(int count)
        {
            List<T> result = new List<T>();
            if (items.Count == 0 || count <= 0)
            {
                return result;
            }
            List<int> chosen = new List<int>();
            int target = Math.Min(count, items.Count);
            while (chosen.Count < target)
            {
                if (remaining.Count == 0)
                {
                    Refill(chosen);
                    if (remaining.Count == 0)
                    {
                        break;
                    }
                }
                int position = random.Next(remaining.Count);
                int index = remaining[position];
                remaining.RemoveAt(position);
                chosen.Add(index);
                result.Add(items[index]);
            }
            return result;
        }

        public void Reset()
        {
            Refill(null);
        }

        private void Refill(List<int> exclude)
        {
            remaining.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                if (exclude == null || !exclude.Contains(i))
                {
                    remaining.Add(i);
                }
            }
        }
    }
}
