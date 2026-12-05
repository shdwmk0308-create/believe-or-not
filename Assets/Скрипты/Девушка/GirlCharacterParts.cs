using System;
using System.Collections.Generic;
using LieGame.Core;
using UnityEngine;

namespace LieGame.Game
{
    [Serializable]
    public struct LineSet
    {
        [Tooltip("Выражение лица, с которым она говорит эти реплики.")]
        [SerializeField] private GirlExpression expression;
        [Tooltip("Варианты реплики, выбирается случайный (подряд не повторяются).")]
        [SerializeField] private LocalizedText[] lines;

        public LineSet(GirlExpression expression)
        {
            this.expression = expression;
            lines = Array.Empty<LocalizedText>();
        }

        public GirlExpression Expression => expression;
        public IReadOnlyList<LocalizedText> Lines => lines ?? Array.Empty<LocalizedText>();

        public LineSet WithLines(LocalizedText[] value)
        {
            LineSet copy = this;
            copy.lines = value ?? Array.Empty<LocalizedText>();
            return copy;
        }
    }

    [Serializable]
    public struct ExpressionSprites
    {
        [SerializeField] private GirlExpression expression;
        [SerializeField] private Sprite eyesOpen;
        [SerializeField] private Sprite eyesClosed;

        public GirlExpression Expression => expression;
        public Sprite EyesOpen => eyesOpen;
        public Sprite EyesClosed => eyesClosed;
    }

    [Serializable]
    public struct FaceStage
    {
        [Tooltip("С какого числа выигранных игроком раундов в матче она выглядит так.")]
        [SerializeField, Min(0)] private int fromPlayerWins;
        [SerializeField] private Sprite eyesOpen;
        [Tooltip("Можно оставить пустым: тогда она на этом этапе не моргает.")]
        [SerializeField] private Sprite eyesClosed;

        public int FromPlayerWins => fromPlayerWins;
        public Sprite EyesOpen => eyesOpen;
        public Sprite EyesClosed => eyesClosed;
    }

    [Serializable]
    public struct CardWeight
    {
        [SerializeField] private CardKind kind;
        [SerializeField, Min(0f)] private float weight;

        public CardKind Kind => kind;
        public float Weight => weight;
    }
}
