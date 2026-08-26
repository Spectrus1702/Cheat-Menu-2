using UnityEngine;

namespace CheatMenu.BuildTest
{
    public static class WindowStack
    {
        public static Rect MainRect;
        public static Rect SaveRect;
        public static Rect CreateRect;
        public static Rect ItemInfoRect;

        public static bool SuppressMain;
        public static bool SuppressSave;
        public static bool SuppressCreate;
        public static bool SuppressItemInfo;

        public static void HandleEvents()
        {
            if (Event.current.type != EventType.MouseDown || Event.current.button != 0) return;
            Vector2 mp = Event.current.mousePosition / UIFramework.Scale;

            int activeIdx = 0;
            if (ItemInfoWindow.Visible && ItemInfoRect.Contains(mp)) activeIdx = 4;
            else if (PositionManager.CreateWindowVisible && CreateRect.Contains(mp)) activeIdx = 3;
            else if (PositionManager.SaveWindowVisible && SaveRect.Contains(mp)) activeIdx = 2;

            if (activeIdx == 0)
            {
                if (ItemInfoWindow.Visible) activeIdx = 4;
                else if (PositionManager.CreateWindowVisible) activeIdx = 3;
                else if (PositionManager.SaveWindowVisible) activeIdx = 2;
            }

            if (activeIdx == 0) return;

            Rect activeRect = activeIdx == 4 ? ItemInfoRect : (activeIdx == 3 ? CreateRect : SaveRect);
            if (activeRect.Contains(mp)) return;

            if (activeIdx == 4) ItemInfoWindow.Visible = false;
            else if (activeIdx == 3) { PositionManager.CreateWindowVisible = false; PositionManager.EditingIndex = -1; }
            else if (activeIdx == 2) PositionManager.SaveWindowVisible = false;
            Event.current.Use();
        }

        public static void Compute()
        {
            bool anySecondary = ItemInfoWindow.Visible || PositionManager.SaveWindowVisible || PositionManager.CreateWindowVisible;
            if (!anySecondary)
            {
                SuppressMain = false;
                SuppressSave = false;
                SuppressCreate = false;
                SuppressItemInfo = false;
                return;
            }

            SuppressMain = true;
            SuppressSave = false;
            SuppressCreate = false;
            SuppressItemInfo = false;
        }
    }
}
