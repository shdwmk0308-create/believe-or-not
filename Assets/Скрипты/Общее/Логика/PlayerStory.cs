using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public interface IProgressStorage
    {
        int LoadUnlockedFragments();
        void SaveUnlockedFragments(int count);
    }

    public sealed class MemoryProgressStorage : IProgressStorage
    {
        private int unlocked;

        public MemoryProgressStorage(int unlocked = 0)
        {
            this.unlocked = Math.Max(0, unlocked);
        }

        public int SaveCount { get; private set; }

        public int LoadUnlockedFragments()
        {
            return unlocked;
        }

        public void SaveUnlockedFragments(int count)
        {
            unlocked = Math.Max(0, count);
            SaveCount++;
        }
    }

    public sealed class PlayerStory
    {
        private readonly IProgressStorage storage;

        public PlayerStory(int total, IProgressStorage storage)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
            Total = Math.Max(0, total);
        }

        public int Total { get; }
        public int UnlockedCount => Math.Min(Total, Math.Max(0, storage.LoadUnlockedFragments()));
        public bool IsComplete => UnlockedCount >= Total;

        public List<int> GetUnlocked()
        {
            return Range(0, UnlockedCount);
        }

        public List<int> UnlockNext(int count)
        {
            int start = UnlockedCount;
            int end = Math.Min(Total, start + Math.Max(0, count));
            if (end != start)
            {
                storage.SaveUnlockedFragments(end);
            }
            return Range(start, end);
        }

        private static List<int> Range(int start, int end)
        {
            List<int> result = new List<int>(Math.Max(0, end - start));
            for (int i = start; i < end; i++)
            {
                result.Add(i);
            }
            return result;
        }
    }
}
