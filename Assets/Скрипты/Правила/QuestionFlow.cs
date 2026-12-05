using System;
using System.Collections;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class QuestionFlow
    {
        private const float AnswerPause = 0.2f;

        private readonly DialogueHub dialogues;
        private readonly GirlController girl;
        private readonly ScenarioFlow scenario;
        private readonly TutorialFlow tutorial;
        private readonly PlayerQuestionPanel playerPanel;
        private readonly GirlQuestionPanel girlPanel;
        private readonly GameRules rules;
        private readonly IRandom random;
        private readonly QuestionDeck playerDeck;
        private readonly QuestionDeck girlDeck;
        private readonly int choices;
        private readonly float resultPause;
        private int? chosenOption;
        private bool isWaiting;

        public event Action<PlayerId> QuestionStarted;
        public event Action<bool> AnswerShown;

        public QuestionFlow(DialogueHub dialogues, GirlController girl, ScenarioFlow scenario, PlayerQuestionPanel playerPanel, GirlQuestionPanel girlPanel, GameRules rules, IRandom random, int choices, float resultPause, TutorialFlow tutorial)
        {
            this.tutorial = tutorial;
            this.dialogues = dialogues;
            this.girl = girl;
            this.scenario = scenario;
            this.playerPanel = playerPanel;
            this.girlPanel = girlPanel;
            this.rules = rules;
            this.random = random;
            this.choices = choices;
            this.resultPause = resultPause;
            playerDeck = new QuestionDeck(dialogues.PlayerQuestions.PersonalFlags(), random);
            girlDeck = new QuestionDeck(dialogues.GirlQuestions.PersonalFlags(), random);
        }

        private Language CurrentLanguage => dialogues.CurrentLanguage;

        public void Choose(int index)
        {
            if (isWaiting)
            {
                chosenOption = index;
            }
        }

        public IEnumerator PlayerAsks()
        {
            int count = Mathf.Min(choices, playerPanel.ButtonCount);
            List<int> options = playerDeck.Offer(count, scenario.IsPersonalUnlocked, scenario.MaxPersonalOptions);
            if (options.Count == 0)
            {
                rules.CompleteQuestion();
                yield break;
            }
            QuestionStarted?.Invoke(PlayerId.Human);
            if (tutorial != null)
            {
                yield return tutorial.Show(TutorialStep.PlayerQuestion);
            }
            girl.HideBubble();
            PlayerQuestionBank bank = dialogues.PlayerQuestions;
            List<Func<string>> texts = new List<Func<string>>(options.Count);
            for (int i = 0; i < options.Count; i++)
            {
                int index = options[i];
                texts.Add(() => PlayerText(bank, index, false));
            }
            int choice = -1;
            yield return WaitForOption(() => playerPanel.Show(texts), value => choice = value);
            yield return new WaitForSeconds(AnswerPause);
            playerPanel.Hide();
            int chosen = options[Mathf.Clamp(choice, 0, options.Count - 1)];
            playerDeck.MarkAsked(chosen);
            yield return scenario.Say(Speaker.Player, () => PlayerText(bank, chosen, false), DialogueWait.Auto);
            yield return scenario.Say(Speaker.Girl, () => PlayerText(bank, chosen, true), DialogueWait.Click);
            scenario.Hide();
            rules.CompleteQuestion();
        }

        public IEnumerator GirlAsks(Func<string, int, Func<string>> resultText, Action showTrust, Func<IEnumerator> showHealth)
        {
            GirlQuestionBank bank = dialogues.GirlQuestions;
            int entryIndex = girlDeck.Next(scenario.IsPersonalUnlocked);
            if (entryIndex < 0 || entryIndex >= bank.Count || bank.Items[entryIndex] == null)
            {
                rules.CompleteQuestion();
                yield break;
            }
            girlDeck.MarkAsked(entryIndex);
            if (tutorial != null)
            {
                yield return tutorial.Show(TutorialStep.GirlQuestion);
            }
            GirlQuestionEntry entry = bank.Items[entryIndex];
            int optionCount = Mathf.Min(entry.Options.Count, girlPanel.ButtonCount);
            if (optionCount == 0)
            {
                rules.CompleteQuestion();
                yield break;
            }
            List<int> order = OptionOrder(entry, optionCount, out int correctIndex);
            QuestionStarted?.Invoke(PlayerId.Girl);
            girl.SetTilt(true);
            yield return scenario.Say(Speaker.Girl, () => GirlText(bank, entryIndex, -1), DialogueWait.Stay);
            List<Func<string>> optionTexts = GirlOptionTexts(bank, entryIndex, order);
            int choice = -1;
            yield return WaitForOption(() => girlPanel.Show(optionTexts), value => choice = value);
            girl.SetTilt(false);
            Func<string> comment = entry.Comment.IsEmpty ? null : (Func<string>)(() => GirlText(bank, entryIndex, -2));
            if (correctIndex < 0)
            {
                rules.CompleteQuestion();
                girlPanel.ShowChoice(choice, null);
                yield return SayComment(comment);
                girlPanel.Hide();
                yield break;
            }
            yield return ShowGirlAnswerResult(entry, choice == correctIndex, choice, correctIndex, comment, resultText, showTrust, showHealth);
        }

        private List<Func<string>> GirlOptionTexts(GirlQuestionBank bank, int entryIndex, List<int> order)
        {
            List<Func<string>> optionTexts = new List<Func<string>>(order.Count);
            for (int i = 0; i < order.Count; i++)
            {
                int original = order[i];
                optionTexts.Add(() => GirlText(bank, entryIndex, original));
            }
            return optionTexts;
        }

        private List<int> OptionOrder(GirlQuestionEntry entry, int optionCount, out int correctIndex)
        {
            List<int> order = new List<int>(optionCount);
            correctIndex = -1;
            ShuffledQuestion shuffled = entry.HasCorrect ? ShuffledQuestion.Shuffle(entry.Text.Ru, OptionKeys(entry, optionCount), entry.Correct, entry.Comment.Ru, random) : null;
            if (shuffled != null)
            {
                order.AddRange(shuffled.Order);
                correctIndex = shuffled.CorrectIndex;
                return order;
            }
            for (int i = 0; i < optionCount; i++)
            {
                order.Add(i);
            }
            return order;
        }

        private IEnumerator ShowGirlAnswerResult(GirlQuestionEntry entry, bool isCorrect, int choice, int correctIndex, Func<string> comment, Func<string, int, Func<string>> resultText, Action showTrust, Func<IEnumerator> showHealth)
        {
            rules.AnswerGirlQuestion(isCorrect, isCorrect ? entry.TrustOnCorrect : entry.TrustOnWrong);
            int amount = isCorrect ? rules.MatchConfig.CorrectAnswerHeal : rules.MatchConfig.WrongAnswerDamage;
            girlPanel.ShowResult(choice, correctIndex, null, resultText(isCorrect ? UiTextIds.CorrectAnswerResult : UiTextIds.WrongAnswerResult, rules.Toggles.Health ? amount : 0));
            AnswerShown?.Invoke(isCorrect);
            showTrust();
            yield return SayComment(comment);
            yield return girl.Say(isCorrect ? GirlSituation.CorrectAnswer : GirlSituation.WrongAnswer);
            yield return showHealth();
            yield return new WaitForSeconds(resultPause);
            girlPanel.Hide();
        }

        private IEnumerator SayComment(Func<string> comment)
        {
            if (comment != null)
            {
                yield return scenario.Say(Speaker.Girl, comment, DialogueWait.Click);
            }
            scenario.Hide();
        }

        private IEnumerator WaitForOption(Action show, Action<int> onChosen)
        {
            chosenOption = null;
            isWaiting = true;
            show();
            while (!chosenOption.HasValue)
            {
                yield return null;
            }
            isWaiting = false;
            onChosen(chosenOption.Value);
        }

        private static List<string> OptionKeys(GirlQuestionEntry entry, int count)
        {
            List<string> keys = new List<string>(count);
            for (int i = 0; i < count; i++)
            {
                keys.Add(entry.Options[i].Ru);
            }
            return keys;
        }

        private string PlayerText(PlayerQuestionBank bank, int index, bool isAnswer)
        {
            if (bank == null || index < 0 || index >= bank.Count)
            {
                return string.Empty;
            }
            PlayerQuestionEntry entry = bank.Items[index];
            return isAnswer ? entry.Answer.Get(CurrentLanguage, bank, "item " + index + " answer") : entry.Text.Get(CurrentLanguage, bank, "item " + index + " text");
        }

        private string GirlText(GirlQuestionBank bank, int entryIndex, int option)
        {
            if (bank == null || entryIndex < 0 || entryIndex >= bank.Count)
            {
                return string.Empty;
            }
            GirlQuestionEntry entry = bank.Items[entryIndex];
            Language language = CurrentLanguage;
            if (option == -1)
            {
                return entry.Text.Get(language, bank, "item " + entryIndex + " text");
            }
            if (option == -2)
            {
                return entry.Comment.Get(language, bank, "item " + entryIndex + " comment");
            }
            return option < entry.Options.Count ? entry.Options[option].Get(language, bank, "item " + entryIndex + " option " + option) : string.Empty;
        }
    }
}
