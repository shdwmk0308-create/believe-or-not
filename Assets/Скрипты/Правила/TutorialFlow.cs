using System;
using System.Collections;
using LieGame.Core;

namespace LieGame.Game
{
    public sealed class TutorialFlow
    {
        private readonly DialogueHub dialogues;
        private readonly DialogueBox box;
        private readonly GirlController girl;
        private readonly TutorialProgress progress;
        private readonly GameRules rules;

        public TutorialFlow(DialogueHub dialogues, DialogueBox box, GirlController girl, TutorialProgress progress, GameRules rules)
        {
            this.dialogues = dialogues;
            this.box = box;
            this.girl = girl;
            this.progress = progress;
            this.rules = rules;
        }

        public IEnumerator Show(TutorialStep step)
        {
            if (box == null || dialogues == null || progress == null || !progress.TryBegin(step))
            {
                yield break;
            }
            if (girl != null)
            {
                girl.HideBubble();
            }
            Func<string> text = Text(step);
            yield return box.Say(() => dialogues.Ui(UiTextIds.TutorialName), text, DialogueWait.Click);
            box.Hide();
        }

        private Func<string> Text(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Goal: return () => dialogues.UiFormat(UiTextIds.TutorialGoal, rules.MatchConfig.RoundsToWin);
                case TutorialStep.YourTurn: return () => dialogues.UiFormat(UiTextIds.TutorialYourTurn, rules.Config.MaxCardsPerPlay);
                case TutorialStep.Verdict: return () => dialogues.Ui(UiTextIds.TutorialVerdict);
                case TutorialStep.PlayerQuestion: return () => dialogues.Ui(UiTextIds.TutorialPlayerQuestion);
                default: return () => dialogues.Ui(UiTextIds.TutorialGirlQuestion);
            }
        }
    }
}
