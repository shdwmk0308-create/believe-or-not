using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [CreateAssetMenu(fileName = "Карта", menuName = "Верю-Не верю/Данные карты")]
    public sealed class CardData : ScriptableObject
    {
        [SerializeField] private CardKind kind;
        [Tooltip("Название зверя на карте и кнопке, на двух языках.")]
        [SerializeField] private LocalizedText displayName;
        [Tooltip("Мордочка для карты без готового рисунка.")]
        [OptionalReference]
        [SerializeField] private Sprite faceSprite;
        [SerializeField] private Color backgroundColor = Color.white;
        [Tooltip("Готовый рисунок всей карты с рамкой и названием. Если задан, показывается вместо подложки, мордочки и подписи.")]
        [OptionalReference]
        [SerializeField] private Sprite cardArt;

        public CardKind Kind => kind;
        public Sprite FaceSprite => faceSprite;
        public Color BackgroundColor => backgroundColor;
        public Sprite CardArt => cardArt;

        public string GetName(Language language)
        {
            string value = displayName.Get(language, this, "displayName");
            return string.IsNullOrEmpty(value) ? kind.ToString() : value;
        }
    }
}
