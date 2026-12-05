using System;

namespace LieGame.Core
{
    public interface IRandom
    {
        double NextDouble();
        int Next(int maxExclusive);
    }

    public sealed class SystemRandom : IRandom
    {
        private readonly Random random;

        public SystemRandom()
        {
            random = new Random();
        }

        public SystemRandom(int seed)
        {
            random = new Random(seed);
        }

        public double NextDouble()
        {
            return random.NextDouble();
        }

        public int Next(int maxExclusive)
        {
            return maxExclusive <= 0 ? 0 : random.Next(maxExclusive);
        }
    }
}
