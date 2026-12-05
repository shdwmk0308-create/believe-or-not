using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace LieGame.Game
{
    public static class PointerClicks
    {
        private static readonly List<RaycastResult> hits = new List<RaycastResult>();
        private static PointerEventData data;
        private static EventSystem dataOwner;

        public static bool PressedOn(Transform root)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
            {
                return false;
            }
            EventSystem events = EventSystem.current;
            if (events == null)
            {
                return true;
            }
            if (data == null || dataOwner != events)
            {
                data = new PointerEventData(events);
                dataOwner = events;
            }
            data.position = mouse.position.ReadValue();
            hits.Clear();
            events.RaycastAll(data, hits);
            bool isPressedOnRoot = hits.Count == 0 || hits[0].gameObject.transform.IsChildOf(root);
            hits.Clear();
            return isPressedOnRoot;
        }
    }
}
