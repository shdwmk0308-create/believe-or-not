using UnityEngine;
using UnityEngine.SceneManagement;

namespace LieGame.EditorTools
{
    public static class SceneGroups
    {
        public const string Dialogues = "Диалоги";
        public const string MainCamera = "Камера/ГлавнаяКамера";
        public const string Bars = "Камера/ЧёрныеПолосы";
        public const string Light = "Окружение/ГлобальныйСвет";
        public const string Room = "Окружение/Комната";
        public const string LampGlow = "Окружение/СвечениеЛампы";
        public const string Dust = "Окружение/Пылинки";
        public const string Table = "Стол";
        public const string Girl = "Девушка";
        public const string Interface = "Интерфейс";
        public const string EventSystem = "Системы/СистемаСобытий";
        public const string Game = "Системы/Игра";
        public const string Effects = "Системы/Эффекты";
        public const string Menu = "Системы/Меню";
        public const string Sound = "Звук";

        public static readonly string[] RootOrder = { "Диалоги", "Камера", "Окружение", "Стол", "Девушка", "Интерфейс", "Системы", "Звук" };

        public static void SortRoots(Scene scene)
        {
            int index = 0;
            foreach (string name in RootOrder)
            {
                GameObject root = SceneEdit.Find(scene, name);
                if (root != null)
                {
                    root.transform.SetSiblingIndex(index);
                    index++;
                }
            }
        }
    }
}
