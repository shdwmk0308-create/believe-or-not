using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    public enum Speaker
    {
        Girl,
        Player,
        Nobody
    }

    [Serializable]
    public struct ScriptLine
    {
        [Tooltip("Кто говорит: Girl — она, Player — ты, Nobody — без имени (пауза, ремарка).")]
        [SerializeField] private Speaker speaker;
        [SerializeField] private LocalizedText text;
        [Tooltip("Следующая строка звучит сразу за этой, в тот же момент игры.")]
        [SerializeField] private bool withNext;

        public ScriptLine(Speaker speaker, LocalizedText text, bool withNext = false)
        {
            this.speaker = speaker;
            this.text = text;
            this.withNext = withNext;
        }

        public Speaker Speaker => speaker;
        public LocalizedText Text => text;
        public bool WithNext => withNext;
    }

    [CreateAssetMenu(fileName = "Сценарий", menuName = "Верю-Не верю/Сценарий")]
    public sealed class Scenario : ScriptableObject
    {
        [Serializable]
        private sealed class LineJson
        {
            public string speaker;
            public LocalizedText text;
            public bool withNext;
        }

        [Serializable]
        private sealed class ScenarioJson
        {
            public List<LineJson> intro = new List<LineJson>();
            public List<LineJson> remarks = new List<LineJson>();
            public List<LineJson> lateRemarks = new List<LineJson>();
            public List<LineJson> finale = new List<LineJson>();
        }

        [Tooltip("JSON-исходник «Сценарий.json»: списки intro, remarks, lateRemarks, finale; строка {\"speaker\":\"girl|player|none\",\"text\":{\"ru\":\"...\",\"en\":\"...\"},\"withNext\":false}. «Заполнить из JSON» перезаписывает тексты, числа ниже не трогает.")]
        [SerializeField] private TextAsset sourceJson;

        [Header("Вступление")]
        [Tooltip("Разговор перед первой раздачей. Звучит при входе в игру, после «Заново» не повторяется.")]
        [SerializeField] private List<ScriptLine> intro = new List<ScriptLine>();

        [Header("Короткие реплики между ходами")]
        [Tooltip("Случайная реплика после хода, на котором не было вопроса. Не зависит от того, кто выиграл ход.")]
        [SerializeField] private List<ScriptLine> remarks = new List<ScriptLine>();
        [Tooltip("Шанс реплики после хода без вопроса.")]
        [SerializeField, Range(0f, 1f)] private float remarkChance = 0.35f;
        [Tooltip("Сколько ходов после реплики проходит без реплик.")]
        [SerializeField, Range(0, 10)] private int remarkGap = 1;
        [Tooltip("Ждать нажатия. Выключено — реплика исчезает сама, нажатие её пропускает.")]
        [SerializeField] private bool remarksWaitForClick;

        [Header("Поздняя игра")]
        [Tooltip("Звучат строго по порядку, когда тебе остаётся выиграть один раунд до победы в матче, по одной после хода без вопроса. Пока они не кончились, обычных реплик нет.")]
        [SerializeField] private List<ScriptLine> lateRemarks = new List<ScriptLine>();
        [Tooltip("Шанс поздней реплики после каждого хода поздней игры.")]
        [SerializeField, Range(0f, 1f)] private float lateRemarkChance = 1f;
        [Tooltip("Ждать нажатия после поздней реплики.")]
        [SerializeField] private bool lateWaitForClick = true;

        [Header("Финал")]
        [Tooltip("Разговор после твоей победы в матче. Потом экран темнеет и идёт эпилог из «ИсторияИгрока».")]
        [SerializeField] private List<ScriptLine> finale = new List<ScriptLine>();

        [Header("Вопросы")]
        [Tooltip("С какого раунда открываются личные вопросы (галочка «Личный» в банках вопросов). Личные идут по порядку списка.")]
        [SerializeField, Min(1)] private int personalFromRound = 2;
        [Tooltip("Сколько личных вопросов можно предложить тебе за раз.")]
        [SerializeField, Range(0, 3)] private int maxPersonalOptions = 2;

        public const string IntroGroup = "intro";
        public const string RemarksGroup = "remarks";
        public const string LateGroup = "lateRemarks";
        public const string FinaleGroup = "finale";

        public TextAsset SourceJson => sourceJson;

        public IReadOnlyList<ScriptLine> Intro => intro;

        public IReadOnlyList<ScriptLine> Remarks => remarks;

        public IReadOnlyList<ScriptLine> LateRemarks => lateRemarks;

        public IReadOnlyList<ScriptLine> Finale => finale;

        public float RemarkChance => remarkChance;

        public int RemarkGap => remarkGap;

        public bool RemarksWaitForClick => remarksWaitForClick;

        public float LateRemarkChance => lateRemarkChance;

        public bool LateWaitForClick => lateWaitForClick;

        public int PersonalFromRound => Mathf.Max(1, personalFromRound);

        public int MaxPersonalOptions => maxPersonalOptions;

        private void OnValidate()
        {
            AssetProblems.Report(this, CollectProblems());
        }

        public static List<LineRange> Entries(IReadOnlyList<ScriptLine> lines)
        {
            List<bool> flags = new List<bool>(lines != null ? lines.Count : 0);
            if (lines != null)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    flags.Add(lines[i].WithNext);
                }
            }
            return LineGroups.Group(flags);
        }

        public string Text(IReadOnlyList<ScriptLine> lines, string group, int index, Language language)
        {
            if (lines == null || index < 0 || index >= lines.Count)
            {
                return string.Empty;
            }
            return lines[index].Text.Get(language, this, group + " " + index);
        }

        public string ToJson()
        {
            ScenarioJson json = new ScenarioJson
            {
                intro = ToJson(intro),
                remarks = ToJson(remarks),
                lateRemarks = ToJson(lateRemarks),
                finale = ToJson(finale)
            };
            return JsonUtility.ToJson(json, true);
        }

        public int FillFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return 0;
            }
            ScenarioJson parsed;
            try
            {
                parsed = JsonUtility.FromJson<ScenarioJson>(json);
            }
            catch (ArgumentException exception)
            {
                Debug.LogError($"Cannot parse JSON for '{name}': {exception.Message}", this);
                return 0;
            }
            if (parsed == null)
            {
                return 0;
            }
            intro = FromJson(parsed.intro);
            remarks = FromJson(parsed.remarks);
            lateRemarks = FromJson(parsed.lateRemarks);
            finale = FromJson(parsed.finale);
            AssetProblems.MarkDirty(this);
            return intro.Count + remarks.Count + lateRemarks.Count + finale.Count;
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
            Check(issues, IntroGroup, intro);
            Check(issues, RemarksGroup, remarks);
            Check(issues, LateGroup, lateRemarks);
            Check(issues, FinaleGroup, finale);
            return issues;
        }

        public List<string> CollectProblems()
        {
            return LocalizedChecks.ToStrings(CollectIssues());
        }

        public static string SpeakerKey(Speaker speaker)
        {
            switch (speaker)
            {
                case Speaker.Girl: return "girl";
                case Speaker.Player: return "player";
                default: return "none";
            }
        }

        public static Speaker ParseSpeaker(string value)
        {
            switch ((value ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "girl": return Speaker.Girl;
                case "player": return Speaker.Player;
                default: return Speaker.Nobody;
            }
        }

        private static void Check(List<TextIssue> issues, string group, List<ScriptLine> lines)
        {
            if (lines == null)
            {
                return;
            }
            for (int i = 0; i < lines.Count; i++)
            {
                LocalizedChecks.Check(issues, group, i, lines[i].Text, -1);
            }
        }

        private static List<LineJson> ToJson(List<ScriptLine> lines)
        {
            List<LineJson> result = new List<LineJson>();
            if (lines == null)
            {
                return result;
            }
            foreach (ScriptLine line in lines)
            {
                result.Add(new LineJson { speaker = SpeakerKey(line.Speaker), text = line.Text, withNext = line.WithNext });
            }
            return result;
        }

        private static List<ScriptLine> FromJson(List<LineJson> lines)
        {
            List<ScriptLine> result = new List<ScriptLine>();
            if (lines == null)
            {
                return result;
            }
            foreach (LineJson line in lines)
            {
                if (line != null)
                {
                    result.Add(new ScriptLine(ParseSpeaker(line.speaker), line.text, line.withNext));
                }
            }
            return result;
        }
    }
}
