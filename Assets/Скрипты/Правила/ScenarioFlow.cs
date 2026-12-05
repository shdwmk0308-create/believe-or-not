using System;
using System.Collections;
using System.Collections.Generic;
using LieGame.Core;

namespace LieGame.Game
{
    public sealed class ScenarioFlow
    {
        private readonly DialogueHub dialogues;
        private readonly DialogueBox box;
        private readonly GirlController girl;
        private readonly GameRules rules;
        private readonly RemarkSchedule schedule;
        private readonly List<LineRange> remarkEntries;
        private readonly List<LineRange> lateEntries;

        public ScenarioFlow(DialogueHub dialogues, DialogueBox box, GirlController girl, GameRules rules, IRandom random)
        {
            this.dialogues = dialogues;
            this.box = box;
            this.girl = girl;
            this.rules = rules;
            Scenario scenario = Scenario;
            remarkEntries = Scenario.Entries(scenario.Remarks);
            lateEntries = Scenario.Entries(scenario.LateRemarks);
            schedule = new RemarkSchedule(remarkEntries.Count, lateEntries.Count, scenario.RemarkChance, scenario.RemarkGap, scenario.LateRemarkChance, random);
        }

        public bool HasFinale => Scenario.Finale.Count > 0;
        public bool HasIntro => Scenario.Intro.Count > 0;
        public bool IsLateGame => ScenarioStage.IsLateGame(rules.Match.GetWins(PlayerId.Human), rules.MatchConfig.RoundsToWin);
        public bool IsPersonalUnlocked => ScenarioStage.IsPersonalUnlocked(rules.Match.RoundNumber, Scenario.PersonalFromRound);
        public int MaxPersonalOptions => Scenario.MaxPersonalOptions;

        private Scenario Scenario => dialogues.Scenario;

        public IEnumerator PlayIntro()
        {
            yield return PlayLines(Scenario.Intro, Scenario.IntroGroup, 0, Scenario.Intro.Count, DialogueWait.Click);
            box.Hide();
        }

        public IEnumerator PlayFinale()
        {
            yield return PlayLines(Scenario.Finale, Scenario.FinaleGroup, 0, Scenario.Finale.Count, DialogueWait.Click);
            box.Hide();
        }

        public IEnumerator AfterTurn(bool wasQuestionAsked)
        {
            RemarkPick pick = schedule.AfterTurn(IsLateGame, wasQuestionAsked);
            if (pick.Kind == RemarkKind.None)
            {
                yield break;
            }
            bool isLate = pick.Kind == RemarkKind.Late;
            List<LineRange> entries = isLate ? lateEntries : remarkEntries;
            if (pick.Index < 0 || pick.Index >= entries.Count)
            {
                yield break;
            }
            LineRange range = entries[pick.Index];
            DialogueWait wait = (isLate ? Scenario.LateWaitForClick : Scenario.RemarksWaitForClick) ? DialogueWait.Click : DialogueWait.Auto;
            yield return PlayLines(isLate ? Scenario.LateRemarks : Scenario.Remarks, isLate ? Scenario.LateGroup : Scenario.RemarksGroup, range.Start, range.Count, wait);
            box.Hide();
        }

        public IEnumerator Say(Speaker speaker, Func<string> text, DialogueWait wait)
        {
            girl.HideBubble();
            yield return box.Say(Name(speaker), text, wait);
        }

        public void Hide()
        {
            box.Hide();
        }

        public Func<string> Name(Speaker speaker)
        {
            switch (speaker)
            {
                case Speaker.Girl: return () => dialogues.Ui(UiTextIds.GirlName);
                case Speaker.Player: return () => dialogues.Ui(UiTextIds.PlayerName);
                default: return () => string.Empty;
            }
        }

        private IEnumerator PlayLines(IReadOnlyList<ScriptLine> lines, string group, int start, int count, DialogueWait wait)
        {
            Scenario scenario = Scenario;
            for (int i = start; i < start + count && i < lines.Count; i++)
            {
                int index = i;
                yield return Say(lines[index].Speaker, () => scenario.Text(lines, group, index, dialogues.CurrentLanguage), wait);
            }
        }
    }
}
