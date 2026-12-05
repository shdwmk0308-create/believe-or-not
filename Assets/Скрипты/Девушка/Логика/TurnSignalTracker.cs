using System.Collections.Generic;

namespace LieGame.Core
{
    public sealed class TurnSignalTracker
    {
        private readonly int recentWindow;
        private readonly List<CardKind> recentClaims = new List<CardKind>();
        private double startTime;
        private double playTime;
        private int changes;
        private int selected;
        private bool isRunning;

        public TurnSignalTracker(int recentWindow = 3)
        {
            this.recentWindow = recentWindow < 1 ? 1 : recentWindow;
        }

        public PlayerSignals Last { get; private set; }

        public void Begin(double now)
        {
            startTime = now;
            playTime = now;
            changes = 0;
            selected = 0;
            isRunning = true;
        }

        public void SelectionChanged(int count)
        {
            if (!isRunning)
            {
                return;
            }
            if (count < selected)
            {
                changes += selected - count;
            }
            selected = count;
        }

        public void Played(double now)
        {
            if (isRunning)
            {
                playTime = now;
            }
        }

        public void WentBack()
        {
            if (isRunning)
            {
                changes++;
            }
        }

        public PlayerSignals Finish(int cardCount, CardKind claimed)
        {
            isRunning = false;
            Last = new PlayerSignals(playTime - startTime, changes, cardCount, recentClaims.Contains(claimed));
            return Last;
        }

        public void RememberClaim(CardKind kind)
        {
            recentClaims.Add(kind);
            while (recentClaims.Count > recentWindow)
            {
                recentClaims.RemoveAt(0);
            }
        }

        public void ResetRound()
        {
            recentClaims.Clear();
            isRunning = false;
            Last = null;
        }
    }
}
