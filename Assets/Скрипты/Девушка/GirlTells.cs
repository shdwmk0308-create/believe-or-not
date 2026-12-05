using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [Serializable]
    public sealed class GirlTellEntry
    {
        [Tooltip("Идентификатор латиницей, пишется в журнал партии.")]
        [SerializeField] private string id;
        [Tooltip("Название для инспектора, игрок его не видит.")]
        [SerializeField] private string title;
        [Tooltip("Как признак показывается: анимация её спрайта или тайминг реплики.")]
        [SerializeField] private TellKind display;
        [Tooltip("Вероятность появления, когда она врёт: элемент 0 — раунд 1 и т. д., раунды сверх списка берут последнее значение.")]
        [SerializeField] private float[] whenLying = Array.Empty<float>();
        [Tooltip("Вероятность появления, когда она говорит правду, по раундам.")]
        [SerializeField] private float[] whenTruthful = Array.Empty<float>();

        public GirlTellEntry()
        {
        }

        public GirlTellEntry(string id, string title, TellKind display, float[] whenLying, float[] whenTruthful)
        {
            this.id = id;
            this.title = title;
            this.display = display;
            this.whenLying = whenLying;
            this.whenTruthful = whenTruthful;
        }

        public string Id => id ?? string.Empty;
        public string Title => title ?? string.Empty;

        public TellDefinition ToDefinition()
        {
            return new TellDefinition(Id, display, ToDoubles(whenLying), ToDoubles(whenTruthful));
        }

        private static double[] ToDoubles(float[] values)
        {
            if (values == null)
            {
                return Array.Empty<double>();
            }
            double[] result = new double[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                result[i] = values[i];
            }
            return result;
        }
    }

    [CreateAssetMenu(fileName = "ПризнакиДевушки", menuName = "Верю-Не верю/Признаки девушки")]
    public sealed class GirlTells : ScriptableObject
    {
        [Tooltip("Её признаки вранья. Показываются после её заявления, до кнопок «Верю» / «Не верю». Признак с вероятностью при вранье выше, чем при правде, — честный; одинаковые — ложный след; выше при правде — приманка.")]
        [SerializeField] private List<GirlTellEntry> tells = new List<GirlTellEntry>();

        public IReadOnlyList<GirlTellEntry> Entries => tells;

        public void SetEntries(List<GirlTellEntry> entries)
        {
            tells = entries ?? new List<GirlTellEntry>();
        }

        public TellSchedule CreateSchedule()
        {
            List<TellDefinition> definitions = new List<TellDefinition>();
            if (tells != null)
            {
                for (int i = 0; i < tells.Count; i++)
                {
                    if (tells[i] != null)
                    {
                        definitions.Add(tells[i].ToDefinition());
                    }
                }
            }
            return new TellSchedule(definitions);
        }
    }
}
