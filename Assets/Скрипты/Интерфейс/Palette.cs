using System;
using UnityEngine;

namespace LieGame.Game
{
    public enum PaletteRole
    {
        Background,
        Table,
        Gold,
        Red,
        Teal,
        Text,
        TextSecondary
    }

    [CreateAssetMenu(fileName = "Палитра", menuName = "Верю-Не верю/Палитра")]
    public sealed class Palette : ScriptableObject
    {
        [Tooltip("Тёмный фон панелей и подложек.")]
        [SerializeField] private Color background = Color.black;
        [Tooltip("Дерево стола, тёмные вторичные плашки.")]
        [SerializeField] private Color table = Color.gray;
        [Tooltip("Акцент: победы, выделение, наведение.")]
        [SerializeField] private Color gold = Color.yellow;
        [Tooltip("Опасность: ложь, урон, неверный ответ.")]
        [SerializeField] private Color red = Color.red;
        [Tooltip("Правда, лечение, верный ответ, выбранная карта.")]
        [SerializeField] private Color teal = Color.cyan;
        [Tooltip("Основной текст и светлые кнопки.")]
        [SerializeField] private Color text = Color.white;
        [Tooltip("Подписи, неактивное, закрытое.")]
        [SerializeField] private Color textSecondary = Color.gray;

        public static readonly PaletteRole[] Roles = (PaletteRole[])Enum.GetValues(typeof(PaletteRole));

        public Color Get(PaletteRole role)
        {
            switch (role)
            {
                case PaletteRole.Background: return background;
                case PaletteRole.Table: return table;
                case PaletteRole.Gold: return gold;
                case PaletteRole.Red: return red;
                case PaletteRole.Teal: return teal;
                case PaletteRole.Text: return text;
                default: return textSecondary;
            }
        }

        public Color Get(PaletteRole role, float alpha)
        {
            Color color = Get(role);
            color.a = alpha;
            return color;
        }

        public void Set(PaletteRole role, Color value)
        {
            switch (role)
            {
                case PaletteRole.Background: background = value; break;
                case PaletteRole.Table: table = value; break;
                case PaletteRole.Gold: gold = value; break;
                case PaletteRole.Red: red = value; break;
                case PaletteRole.Teal: teal = value; break;
                case PaletteRole.Text: text = value; break;
                default: textSecondary = value; break;
            }
        }

        public PaletteRole Nearest(Color color)
        {
            PaletteRole best = PaletteRole.Text;
            float bestDistance = float.MaxValue;
            foreach (PaletteRole role in Roles)
            {
                Color candidate = Get(role);
                float redDelta = candidate.r - color.r;
                float greenDelta = candidate.g - color.g;
                float blueDelta = candidate.b - color.b;
                float distance = redDelta * redDelta + greenDelta * greenDelta + blueDelta * blueDelta;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = role;
                }
            }
            return best;
        }
    }
}
