using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.UI
{
    /// <summary>아이템창과 장비창이 함께 쓰는 아이콘, 더블클릭, 이름표.</summary>
    public static class ItemUi
    {
        static readonly Dictionary<string, Texture2D> Icons = new Dictionary<string, Texture2D>();
        static GUIStyle _tip;
        static string _hover;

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
        /// 칸 하나를 그린다: 아이콘을 보이고, 마우스가 올라가 있으면 이름표를 예약한다.
        /// 이번에 왼쪽 버튼으로 더블클릭했으면 true.
        /// </summary>
        public static bool Slot(Rect r, string iconName, string tooltip)
        {
            var icon = Icon(iconName);
            if (icon != null) GUI.DrawTexture(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), icon);
            var e = Event.current;
            if (!r.Contains(e.mousePosition)) return false;
            if (e.type == EventType.Repaint) _hover = tooltip;
            if (e.type != EventType.MouseDown || e.button != 0 || e.clickCount != 2) return false;
            e.Use();
            return true;
        }

        /// <summary>이름표는 다른 창에 가리지 않게 모든 창을 그린 뒤에 부른다.</summary>
        public static void DrawTooltip()
        {
            if (Event.current.type != EventType.Repaint || _hover == null) return;
            if (_tip == null)
            {
                _tip = UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperLeft, wordWrap = false });
                _tip.normal.textColor = _tip.hover.textColor = Color.white;
            }
            var size = _tip.CalcSize(new GUIContent(_hover));
            var at = Event.current.mousePosition;
            var box = new Rect(at.x + 14, at.y + 14, size.x + 16, size.y + 10);
            var old = GUI.color; GUI.color = new Color(0.15f, 0.19f, 0.29f, 0.96f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = old;
            GUI.Label(new Rect(box.x + 8, box.y + 5, size.x, size.y), _hover, _tip);
            _hover = null;
        }
    }
}
