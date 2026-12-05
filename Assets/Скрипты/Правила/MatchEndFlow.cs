using System;
using System.Collections;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class MatchEndFlow
    {
        private readonly DialogueHub dialogues;
        private readonly GirlController girl;
        private readonly RoundSummaryView summary;
        private readonly MatchEndScreen defeatScreen;
        private readonly Func<string, object[], Func<string>> uiText;

        public event Action StoryStarted;

        public MatchEndFlow(DialogueHub dialogues, GirlController girl, RoundSummaryView summary, MatchEndScreen defeatScreen, Func<string, object[], Func<string>> uiText)
        {
            this.dialogues = dialogues;
            this.girl = girl;
            this.summary = summary;
            this.defeatScreen = defeatScreen;
            this.uiText = uiText;
        }

        public IEnumerator ShowSummary(RoundStats stats)
        {
            yield return summary.Show(Text(UiTextIds.SummaryTitle), SummaryTexts(stats.Build(summary.LineCount)));
        }

        public List<Func<string>> SummaryTexts(List<SummaryLine> lines)
        {
            List<Func<string>> texts = new List<Func<string>>(lines.Count);
            foreach (SummaryLine line in lines)
            {
                switch (line.Fact)
                {
                    case SummaryFact.GirlCaughtPlayer: texts.Add(Text(UiTextIds.SummaryGirlCaught, line.Count)); break;
                    case SummaryFact.PlayerWrongAccusation: texts.Add(Text(UiTextIds.SummaryWrongAccusation, line.Count)); break;
                    case SummaryFact.NoticedSignal: texts.Add(Text(UiTextIds.SummaryNoticedSignal, Text(UiTextIds.Signal(line.Signal)), line.Count)); break;
                    case SummaryFact.MissedTell: texts.Add(Text(UiTextIds.SummaryMissedTell, Text(UiTextIds.Tell(line.Tell)), line.Count)); break;
                    case SummaryFact.PlayerCaughtGirl: texts.Add(Text(UiTextIds.SummaryPlayerCaught, line.Count)); break;
                    case SummaryFact.GirlWrongAccusation: texts.Add(Text(UiTextIds.SummaryGirlWrong, line.Count)); break;
                    default: texts.Add(Text(UiTextIds.SummaryQuiet)); break;
                }
            }
            return texts;
        }

        public IEnumerator Play(MatchState match, PlayerStory story, ScenarioFlow scenario, EpilogueScreen epilogue)
        {
            PlayerId winner = match.MatchWinner.Value;
            int playerWins = match.GetWins(PlayerId.Human);
            int girlWins = match.GetWins(PlayerId.Girl);
            if (winner == PlayerId.Girl)
            {
                yield return girl.Say(GirlSituation.MatchWon);
                defeatScreen.Show(Text(UiTextIds.DefeatTitle, girlWins, playerWins), true);
                yield break;
            }
            if (scenario.HasFinale)
            {
                yield return scenario.PlayFinale();
            }
            else
            {
                yield return girl.Say(GirlSituation.MatchLost);
            }
            girl.HideBubble();
            story.UnlockNext(story.Total);
            StoryFragments fragments = dialogues.Story;
            List<Func<string>> pages = new List<Func<string>>(fragments.Count);
            for (int i = 0; i < fragments.Count; i++)
            {
                int index = i;
                pages.Add(() => fragments.Get(index, dialogues.CurrentLanguage));
            }
            StoryStarted?.Invoke();
            yield return epilogue.Play(pages);
        }

        private Func<string> Text(string id, params object[] args)
        {
            return uiText(id, args);
        }
    }
}
