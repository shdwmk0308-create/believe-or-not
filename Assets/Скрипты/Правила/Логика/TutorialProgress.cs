using System;

namespace LieGame.Core
{
    public enum TutorialStep
    {
        Goal,
        YourTurn,
        Verdict,
        PlayerQuestion,
        GirlQuestion
    }

    public sealed class TutorialProgress
    {
        public const string Key = "tutorial_steps_shown";

        private readonly IOptionsStorage storage;
        private int shown;

        public TutorialProgress(IOptionsStorage storage)
        {
            this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
            shown = storage.TryLoadFloat(Key, out float value) ? (int)value : 0;
        }

        public static int StepCount => Enum.GetValues(typeof(TutorialStep)).Length;

        public bool IsComplete
        {
            get
            {
                for (int i = 0; i < StepCount; i++)
                {
                    if (!WasShown((TutorialStep)i))
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        public bool WasShown(TutorialStep step)
        {
            return (shown & Bit(step)) != 0;
        }

        public bool TryBegin(TutorialStep step)
        {
            if (WasShown(step))
            {
                return false;
            }
            shown |= Bit(step);
            storage.SaveFloat(Key, shown);
            return true;
        }

        public void Reset()
        {
            shown = 0;
            storage.SaveFloat(Key, 0f);
        }

        private static int Bit(TutorialStep step)
        {
            return 1 << (int)step;
        }
    }
}
