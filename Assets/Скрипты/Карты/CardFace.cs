using LieGame.Core;
using TMPro;
using UnityEngine;

namespace LieGame.Game
{
    public sealed class CardFace
    {
        private readonly GameObject faceRoot;
        private readonly SpriteRenderer face;
        private readonly SpriteRenderer art;
        private readonly SpriteRenderer background;
        private readonly SpriteRenderer back;
        private readonly SpriteRenderer chameleonBadge;
        private readonly TMP_Text nameLabel;

        public CardFace(GameObject faceRoot, SpriteRenderer face, SpriteRenderer art, SpriteRenderer background, SpriteRenderer back, SpriteRenderer chameleonBadge, TMP_Text nameLabel)
        {
            this.faceRoot = faceRoot;
            this.face = face;
            this.art = art;
            this.background = background;
            this.back = back;
            this.chameleonBadge = chameleonBadge;
            this.nameLabel = nameLabel;
        }

        public void Show(CardData data)
        {
            bool hasArt = data.CardArt != null;
            if (art != null)
            {
                art.sprite = data.CardArt;
                art.color = Color.white;
                art.enabled = hasArt;
            }
            if (face != null)
            {
                face.sprite = data.FaceSprite;
                face.enabled = !hasArt;
            }
            if (background != null)
            {
                background.color = data.BackgroundColor;
                background.enabled = !hasArt;
            }
            if (nameLabel != null)
            {
                nameLabel.enabled = !hasArt;
            }
            if (chameleonBadge != null)
            {
                chameleonBadge.enabled = data.Kind == CardKind.Chameleon;
            }
        }

        public void SetFaceUp(bool isUp)
        {
            if (faceRoot != null)
            {
                faceRoot.SetActive(isUp);
            }
            if (back != null)
            {
                back.enabled = !isUp;
            }
        }
    }
}
