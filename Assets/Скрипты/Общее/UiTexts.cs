using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public static class UiTextIds
    {
        public const string PlayerTurn = "playerTurn";
        public const string GirlTurn = "girlTurn";
        public const string RoundStart = "roundStart";
        public const string RoundIndicator = "roundIndicator";
        public const string PlayerRoundWin = "playerRoundWin";
        public const string GirlRoundWin = "girlRoundWin";
        public const string RoundDraw = "roundDraw";
        public const string DefeatTitle = "defeatTitle";
        public const string RestartButton = "restartButton";
        public const string NextButton = "nextButton";
        public const string ToMenuButton = "toMenuButton";
        public const string DragHint = "dragHint";
        public const string SelectionCounter = "selectionCounter";
        public const string PlayButton = "playButton";
        public const string CancelSelectionButton = "cancelSelectionButton";
        public const string DiscardSetButton = "discardSetButton";
        public const string DiscardSetCaption = "discardSetCaption";
        public const string ClaimTitle = "claimTitle";
        public const string BackButton = "backButton";
        public const string ClaimFormat = "claimFormat";
        public const string VerdictTitle = "verdictTitle";
        public const string BelieveButton = "believeButton";
        public const string DisbelieveButton = "disbelieveButton";
        public const string MatchMark = "matchMark";
        public const string MismatchMark = "mismatchMark";
        public const string PlayerQuestionTitle = "playerQuestionTitle";
        public const string GirlQuestionTitle = "girlQuestionTitle";
        public const string CorrectAnswerResult = "correctAnswerResult";
        public const string WrongAnswerResult = "wrongAnswerResult";
        public const string PlayerName = "playerName";
        public const string GirlName = "girlName";
        public const string TutorialName = "tutorialName";
        public const string TutorialGoal = "tutorialGoal";
        public const string TutorialYourTurn = "tutorialYourTurn";
        public const string TutorialVerdict = "tutorialVerdict";
        public const string TutorialPlayerQuestion = "tutorialPlayerQuestion";
        public const string TutorialGirlQuestion = "tutorialGirlQuestion";
        public const string HealthValue = "healthValue";
        public const string DamagePopup = "damagePopup";
        public const string HealPopup = "healPopup";
        public const string TrustLabel = "trustLabel";
        public const string TrustGainPopup = "trustGainPopup";
        public const string TrustLossPopup = "trustLossPopup";
        public const string MistakesValue = "mistakesValue";
        public const string SummaryTitle = "summaryTitle";
        public const string SummaryGirlCaught = "summaryGirlCaught";
        public const string SummaryWrongAccusation = "summaryWrongAccusation";
        public const string SummaryNoticedSignal = "summaryNoticedSignal";
        public const string SummaryMissedTell = "summaryMissedTell";
        public const string SummaryPlayerCaught = "summaryPlayerCaught";
        public const string SummaryGirlWrong = "summaryGirlWrong";
        public const string SummaryQuiet = "summaryQuiet";
        public const string SignalCardCount = "signalCardCount";
        public const string SignalDecisionTime = "signalDecisionTime";
        public const string SignalSelectionChanges = "signalSelectionChanges";
        public const string SignalRepeatedKind = "signalRepeatedKind";
        public const string TellLookAway = "tellLookAway";
        public const string TellTouchRibbon = "tellTouchRibbon";
        public const string TellPauseBeforeLine = "tellPauseBeforeLine";
        public const string TellRapidBlink = "tellRapidBlink";
        public const string TellFastLine = "tellFastLine";
        public const string TellSlightSmile = "tellSlightSmile";
        public const string GameTitle = "gameTitle";
        public const string MenuPlay = "menuPlay";
        public const string MenuMemories = "menuMemories";
        public const string MenuLanguage = "menuLanguage";
        public const string MenuSettings = "menuSettings";
        public const string MenuExit = "menuExit";
        public const string LanguageTitle = "languageTitle";
        public const string LanguageRussian = "languageRussian";
        public const string LanguageEnglish = "languageEnglish";
        public const string SettingsTitle = "settingsTitle";
        public const string SettingsMusic = "settingsMusic";
        public const string SettingsReduceFlashes = "settingsReduceFlashes";
        public const string SettingsShake = "settingsShake";
        public const string MemoriesTitle = "memoriesTitle";
        public const string MemoriesLocked = "memoriesLocked";
        public const string MemoriesProgress = "memoriesProgress";
        public const string PauseButton = "pauseButton";
        public const string PauseTitle = "pauseTitle";
        public const string PauseContinue = "pauseContinue";
        public const string PauseToMenu = "pauseToMenu";
        public const string ConfirmToMenu = "confirmToMenu";
        public const string ConfirmYes = "confirmYes";
        public const string ConfirmNo = "confirmNo";

        public static readonly UiTextSpec[] Required =
        {
            new UiTextSpec(PlayerTurn, 0), new UiTextSpec(GirlTurn, 0), new UiTextSpec(RoundStart, 1), new UiTextSpec(RoundIndicator, 2),
            new UiTextSpec(PlayerRoundWin, 0), new UiTextSpec(GirlRoundWin, 0), new UiTextSpec(RoundDraw, 0),
            new UiTextSpec(DefeatTitle, 2), new UiTextSpec(RestartButton, 0), new UiTextSpec(NextButton, 0), new UiTextSpec(ToMenuButton, 0),
            new UiTextSpec(DragHint, 0), new UiTextSpec(SelectionCounter, 2), new UiTextSpec(PlayButton, 0), new UiTextSpec(CancelSelectionButton, 0),
            new UiTextSpec(DiscardSetButton, 1), new UiTextSpec(DiscardSetCaption, 1), new UiTextSpec(ClaimTitle, 0), new UiTextSpec(BackButton, 0),
            new UiTextSpec(ClaimFormat, 2), new UiTextSpec(VerdictTitle, 0), new UiTextSpec(BelieveButton, 1), new UiTextSpec(DisbelieveButton, 1),
            new UiTextSpec(MatchMark, 0), new UiTextSpec(MismatchMark, 0), new UiTextSpec(PlayerQuestionTitle, 0), new UiTextSpec(GirlQuestionTitle, 0),
            new UiTextSpec(CorrectAnswerResult, 1), new UiTextSpec(WrongAnswerResult, 1), new UiTextSpec(PlayerName, 0), new UiTextSpec(GirlName, 0),
            new UiTextSpec(HealthValue, 2), new UiTextSpec(DamagePopup, 1), new UiTextSpec(HealPopup, 1),
            new UiTextSpec(TrustLabel, 0), new UiTextSpec(TrustGainPopup, 1), new UiTextSpec(TrustLossPopup, 1), new UiTextSpec(MistakesValue, 1),
            new UiTextSpec(GameTitle, 0), new UiTextSpec(MenuPlay, 0), new UiTextSpec(MenuMemories, 0), new UiTextSpec(MenuLanguage, 0),
            new UiTextSpec(MenuSettings, 0), new UiTextSpec(MenuExit, 0), new UiTextSpec(LanguageTitle, 0), new UiTextSpec(LanguageRussian, 0),
            new UiTextSpec(LanguageEnglish, 0), new UiTextSpec(SettingsTitle, 0), new UiTextSpec(SettingsMusic, 0),
            new UiTextSpec(SettingsReduceFlashes, 0), new UiTextSpec(SettingsShake, 0), new UiTextSpec(MemoriesTitle, 0), new UiTextSpec(MemoriesLocked, 0),
            new UiTextSpec(MemoriesProgress, 2), new UiTextSpec(PauseButton, 0), new UiTextSpec(PauseTitle, 0), new UiTextSpec(PauseContinue, 0),
            new UiTextSpec(PauseToMenu, 0), new UiTextSpec(ConfirmToMenu, 0), new UiTextSpec(ConfirmYes, 0), new UiTextSpec(ConfirmNo, 0),
            new UiTextSpec(SummaryTitle, 0), new UiTextSpec(SummaryGirlCaught, 1), new UiTextSpec(SummaryWrongAccusation, 1), new UiTextSpec(SummaryNoticedSignal, 2),
            new UiTextSpec(SummaryMissedTell, 2), new UiTextSpec(SummaryPlayerCaught, 1), new UiTextSpec(SummaryGirlWrong, 1), new UiTextSpec(SummaryQuiet, 0),
            new UiTextSpec(SignalCardCount, 0), new UiTextSpec(SignalDecisionTime, 0), new UiTextSpec(SignalSelectionChanges, 0), new UiTextSpec(SignalRepeatedKind, 0),
            new UiTextSpec(TellLookAway, 0), new UiTextSpec(TellTouchRibbon, 0), new UiTextSpec(TellPauseBeforeLine, 0), new UiTextSpec(TellRapidBlink, 0),
            new UiTextSpec(TellFastLine, 0), new UiTextSpec(TellSlightSmile, 0),
            new UiTextSpec(TutorialName, 0), new UiTextSpec(TutorialGoal, 1), new UiTextSpec(TutorialYourTurn, 1), new UiTextSpec(TutorialVerdict, 0),
            new UiTextSpec(TutorialPlayerQuestion, 0), new UiTextSpec(TutorialGirlQuestion, 0)
        };

        public static string Signal(SignalKind kind)
        {
            switch (kind)
            {
                case SignalKind.CardCount: return SignalCardCount;
                case SignalKind.DecisionTime: return SignalDecisionTime;
                case SignalKind.SelectionChanges: return SignalSelectionChanges;
                default: return SignalRepeatedKind;
            }
        }

        public static string Tell(TellKind kind)
        {
            switch (kind)
            {
                case TellKind.LookAway: return TellLookAway;
                case TellKind.TouchRibbon: return TellTouchRibbon;
                case TellKind.PauseBeforeLine: return TellPauseBeforeLine;
                case TellKind.RapidBlink: return TellRapidBlink;
                case TellKind.FastLine: return TellFastLine;
                default: return TellSlightSmile;
            }
        }
    }

    public readonly struct UiTextSpec
    {
        public UiTextSpec(string id, int placeholders)
        {
            Id = id;
            Placeholders = placeholders;
        }

        public string Id { get; }
        public int Placeholders { get; }
    }

    [Serializable]
    public sealed class UiTextEntry
    {
        [Tooltip("Идентификатор латиницей. По нему текст находят код и LocalizedLabel.")]
        [SerializeField] private string id;
        [SerializeField] private LocalizedText text;

        public UiTextEntry()
        {
        }

        public UiTextEntry(string id, LocalizedText text)
        {
            this.id = id;
            this.text = text;
        }

        public string Id => id ?? string.Empty;
        public LocalizedText Text => text;
    }

    [CreateAssetMenu(fileName = "ТекстыИнтерфейса", menuName = "Верю-Не верю/Тексты интерфейса")]
    public sealed class UiTexts : ScriptableObject
    {
        [Tooltip("JSON-исходник «Тексты_Интерфейса.json»: {\"items\":[{\"id\":\"...\",\"text\":{\"ru\":\"...\",\"en\":\"...\"}}]}. Пункт меню «Заполнить из JSON» перезаписывает список.")]
        [SerializeField] private TextAsset sourceJson;
        [Tooltip("Все подписи интерфейса обеих сцен. {0}, {1} — подстановки, их число в ru и en должно совпадать.")]
        [SerializeField] private List<UiTextEntry> items = new List<UiTextEntry>();

        public const string Group = "ui";

        public IReadOnlyList<UiTextEntry> Items => items;

        public int Count => items != null ? items.Count : 0;

        public TextAsset SourceJson => sourceJson;

        private void OnValidate()
        {
            AssetProblems.Report(this, CollectProblems());
        }

        public int AddMissing(string json)
        {
            List<UiTextEntry> source = JsonItems<UiTextEntry>.Parse(json, this);
            int added = 0;
            for (int i = 0; i < source.Count; i++)
            {
                if (source[i] != null && !Contains(source[i].Id))
                {
                    items.Add(source[i]);
                    added++;
                }
            }
            return added;
        }

        public int IndexOf(string id)
        {
            if (items == null || string.IsNullOrEmpty(id))
            {
                return -1;
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].Id == id)
                {
                    return i;
                }
            }
            return -1;
        }

        public bool Contains(string id)
        {
            return IndexOf(id) >= 0;
        }

        public string Get(string id, Language language)
        {
            int index = IndexOf(id);
            if (index < 0)
            {
                MissingTranslations.Report(this, "unknown id " + id, language);
                return string.Empty;
            }
            return items[index].Text.Get(language, this, id);
        }

        public string Format(string id, Language language, params object[] args)
        {
            return TextBank.Format(Get(id, language), args);
        }

        public string ToJson()
        {
            return JsonItems<UiTextEntry>.ToJson(items);
        }

        public int FillFromJson(string json)
        {
            items = JsonItems<UiTextEntry>.Parse(json, this);
            AssetProblems.MarkDirty(this);
            return items.Count;
        }

        [ContextMenu("Заполнить из JSON")]
        public void FillFromSource()
        {
            if (sourceJson == null)
            {
                Debug.LogError($"'{name}': source JSON is not assigned", this);
                return;
            }
            FillFromJson(sourceJson.text);
        }

        public List<TextIssue> CollectIssues()
        {
            List<TextIssue> issues = new List<TextIssue>();
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < Count; i++)
            {
                UiTextEntry entry = items[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.Id))
                {
                    issues.Add(new TextIssue(Group, i, TextIssueKind.Structure, "empty id"));
                    continue;
                }
                if (!seen.Add(entry.Id))
                {
                    issues.Add(new TextIssue(entry.Id, i, TextIssueKind.Duplicate, "duplicate id"));
                }
                LocalizedChecks.Check(issues, entry.Id, i, entry.Text, ExpectedPlaceholders(entry.Id));
            }
            for (int i = 0; i < UiTextIds.Required.Length; i++)
            {
                if (!seen.Contains(UiTextIds.Required[i].Id))
                {
                    issues.Add(new TextIssue(UiTextIds.Required[i].Id, -1, TextIssueKind.Structure, "required id is missing"));
                }
            }
            return issues;
        }

        public List<string> CollectProblems()
        {
            return LocalizedChecks.ToStrings(CollectIssues());
        }

        public static int ExpectedPlaceholders(string id)
        {
            for (int i = 0; i < UiTextIds.Required.Length; i++)
            {
                if (UiTextIds.Required[i].Id == id)
                {
                    return UiTextIds.Required[i].Placeholders;
                }
            }
            return -1;
        }
    }
}
