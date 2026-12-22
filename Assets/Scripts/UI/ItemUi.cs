using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.UI
{
    /// <summary>아이템창과 장비창이 함께 쓰는 아이콘, 더블클릭, 이름표.</summary>
    public static class ItemUi
    {
        static readonly Dictionary<string, Texture2D> Icons = new Dictionary<string, Texture2D>();
        static Tooltip _hover;
        /// <summary>이번에 그린 툴팁의 이름. 없으면 null.</summary>
        public static string Shown { get; private set; }

        /// <summary>Resources/UI/{name}.bytes(PNG). 없으면 null.</summary>
        public static Texture2D Icon(string name)
        {
            if (Icons.TryGetValue(name, out var tex) && tex != null) return tex;
            var asset = Resources.Load<TextAsset>("UI/" + name);
            if (asset == null) return null;
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.LoadImage(asset.bytes);
            return Icons[name] = tex;
        }

        /// <summary>
        /// 칸 하나를 그린다: 아이콘을 보이고, 마우스가 올라가 있으면 툴팁을 예약한다.
        /// 이번에 왼쪽 버튼으로 더블클릭했으면 true.
        /// </summary>
        public static bool Slot(Rect r, string iconName, System.Func<Tooltip> tooltip)
        {
            var icon = Icon(iconName);
            if (icon != null) GUI.DrawTexture(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), icon);
            var e = Event.current;
            if (!r.Contains(e.mousePosition)) return false;
            Hover(r, tooltip);
            if (e.type != EventType.MouseDown || e.button != 0 || e.clickCount != 2) return false;
            e.Use();
            return true;
        }

        /// <summary>마우스가 r 위에 있으면 이번 화면에 띄울 툴팁을 예약한다.</summary>
        public static void Hover(Rect r, System.Func<Tooltip> tooltip)
        {
            var e = Event.current;
            if (e.type == EventType.Repaint && r.Contains(e.mousePosition)) _hover = tooltip();
        }

        /// <summary>툴팁은 다른 창에 가리지 않게 모든 창을 그린 뒤에 부른다.</summary>
        public static void DrawTooltip()
        {
            if (Event.current.type != EventType.Repaint) return;
            Shown = _hover?.Title;
            if (_hover == null) return;
            _hover.Draw(Event.current.mousePosition, Screen.width / GUI.matrix.m00, Screen.height / GUI.matrix.m11);
            _hover = null;
        }
    }
}
