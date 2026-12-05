using UnityEngine;

namespace LieGame.Game
{
    [DisallowMultipleComponent]
    public sealed class PaletteColor : MonoBehaviour
    {
        [Tooltip("Роль цвета из «Палитра». Инструмент «Применить всё» красит этот элемент цветом роли, прозрачность сохраняется.")]
        [SerializeField] private PaletteRole role = PaletteRole.Text;

        public PaletteRole Role => role;

        public void SetRole(PaletteRole value)
        {
            role = value;
        }
    }
}
