using System;
using System.Collections.Generic;

namespace LieGame.Core
{
    public sealed class TextBank
    {
        private readonly IRandom random;
        private readonly Dictionary<object, int> lastIndices = new Dictionary<object, int>();

        public TextBank(IRandom random)
        {
            this.random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public int PickIndex(object key, int count)
        {
            if (count <= 0)
            {
                return -1;
            }
            int index;
            if (count > 1 && key != null && lastIndices.TryGetValue(key, out int previous) && previous >= 0 && previous < count)
            {
                index = random.Next(count - 1);
                if (index >= previous)
                {
                    index++;
                }
            }
            else
            {
                index = random.Next(count);
            }
            if (key != null)
            {
                lastIndices[key] = index;
            }
            return index;
        }

        public string Pick(object key, IReadOnlyList<string> lines)
        {
            if (lines == null || lines.Count == 0)
            {
                return string.Empty;
            }
            int index = PickIndex(key, lines.Count);
            return lines[index] ?? string.Empty;
        }

        public static bool IsPausePunctuation(char character)
        {
            return character == '.' || character == ',' || character == '!' || character == '?' || character == '…' || character == ';' || character == ':';
        }

        public static object[] ResolveArgs(object[] args)
        {
            if (args == null || args.Length == 0)
            {
                return args;
            }
            object[] resolved = new object[args.Length];
            for (int i = 0; i < args.Length; i++)
            {
                resolved[i] = args[i] is Func<string> provider ? provider() : args[i];
            }
            return resolved;
        }

        public static string Format(string format, params object[] args)
        {
            if (string.IsNullOrEmpty(format))
            {
                return string.Empty;
            }
            if (args == null || args.Length == 0)
            {
                return format;
            }
            try
            {
                return string.Format(format, args);
            }
            catch (FormatException)
            {
                return format;
            }
        }

        public static bool IsValidFormat(string format, int argumentCount)
        {
            if (format == null)
            {
                return false;
            }
            object[] args = new object[Math.Max(0, argumentCount)];
            for (int i = 0; i < args.Length; i++)
            {
                args[i] = i;
            }
            try
            {
                string.Format(format, args);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public static int CountPlaceholders(string format)
        {
            if (string.IsNullOrEmpty(format))
            {
                return 0;
            }
            int max = -1;
            for (int i = 0; i < format.Length; i++)
            {
                if (format[i] != '{')
                {
                    continue;
                }
                if (i + 1 < format.Length && format[i + 1] == '{')
                {
                    i++;
                    continue;
                }
                int position = i + 1;
                int value = 0;
                bool hasDigits = false;
                while (position < format.Length && char.IsDigit(format[position]))
                {
                    value = value * 10 + (format[position] - '0');
                    hasDigits = true;
                    position++;
                }
                if (hasDigits)
                {
                    max = Math.Max(max, value);
                }
            }
            return max + 1;
        }

        public static List<string> FindProblems(IReadOnlyList<string> lines, int minCount)
        {
            List<string> problems = new List<string>();
            int count = lines != null ? lines.Count : 0;
            if (count < minCount)
            {
                problems.Add($"needs at least {minCount} lines, has {count}");
            }
            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < count; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line))
                {
                    problems.Add($"line {i} is empty");
                    continue;
                }
                if (!seen.Add(line.Trim()))
                {
                    problems.Add($"line {i} is a duplicate");
                }
            }
            return problems;
        }
    }
}
