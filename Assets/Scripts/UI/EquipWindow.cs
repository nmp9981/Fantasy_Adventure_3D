using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.UI
{
    /// <summary>
    /// E 키로 여닫는 장비창. 부위별 칸을 정해진 자리에 놓는다.
    /// 지금 착용할 수 있는 것은 무기뿐이라 WEAPON 칸에만 그림이 보이고, 마우스를 올리면 이름이 나온다.
    /// </summary>
    public static class EquipWindow
    {
        public const float Width = 350f, Height = 578f;

        public struct Slot
        {
            public string label; public int col, row;
            public Slot(string label, int col, int row) { this.label = label; this.col = col; this.row = row; }
        }

        public static readonly Slot[] Slots =
        {
            new Slot("CAP", 1, 0),
            new Slot("MEDAL", 0, 1), new Slot("FOREHEAD", 1, 1), new Slot("RING", 3, 1), new Slot("RING", 4, 1),
            new Slot("EYE\nACC", 2, 2), new Slot("EAR\nACC", 3, 2),
            new Slot("MANTLE", 0, 3), new Slot("CLOTHES", 1, 3), new Slot("PENDANT", 2, 3), new Slot("WEAPON", 3, 3), new Slot("SHIELD", 4, 3),
            new Slot("GLOVES", 0, 4), new Slot("PANTS", 1, 4), new Slot("BELT", 2, 4), new Slot("RING", 3, 4), new Slot("RING", 4, 4),
            new Slot("SHOES", 2, 5), new Slot("PET\nMP", 4, 5),
            new Slot("TAMING\nMOB", 0, 6), new Slot("SADDLE", 1, 6), new Slot("MOB\nEQUIP", 2, 6), new Slot("PET\nACC", 3, 6), new Slot("PET\nHP", 4, 6),
        };

        static readonly Dictionary<string, Texture2D> Icons = new Dictionary<string, Texture2D>();
        static GUIStyle _title, _label, _name;

        /// <summary>화면 왼쪽. 미니맵이 켜져 있으면 그 아래에 놓여 다른 창과 겹치지 않는다(HUD 는 1024 높이 기준).</summary>
        public static Rect PanelRect(bool miniMapOpen) => new Rect(10f, miniMapOpen ? 334f : 44f, Width, Height);

        public static Rect SlotRect(Rect panel, Slot slot) => new Rect(panel.x + 11f + slot.col * 66f, panel.y + 68f + slot.row * 68f, 64f, 64f);

        /// <summary>무기 종류(sword, wand, bow, claw)의 아이콘. 없으면 null.</summary>
        public static Texture2D WeaponIcon(string kind)
        {
            if (Icons.TryGetValue(kind, out var tex) && tex != null) return tex;
            var asset = Resources.Load<TextAsset>("UI/weapon_" + kind);
            if (asset == null) return null;
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.LoadImage(asset.bytes);
            return Icons[kind] = tex;
        }

        public static void Draw(PlayerStats p, bool miniMapOpen)
        {
            EnsureStyles();
            var panel = PanelRect(miniMapOpen);
            float x = panel.x + 6, w = panel.width - 12, y = panel.y + 6;
            Fill(panel, Hex("#8a9db8"));
            Fill(new Rect(x, y, w, 32), Color.white);
            GUI.Label(new Rect(x + 10, y, w - 10, 32), "EQUIPMENT INVENTORY", _title);
            Fill(new Rect(x, y + 38, w, panel.height - 50), Color.white);

            var weapon = p.Class.weapon;
            string hover = null;
            foreach (var slot in Slots)
            {
                var r = SlotRect(panel, slot);
                Fill(r, Hex("#bccfe2"));
                if (slot.label == "WEAPON" && weapon != null && WeaponIcon(weapon.kind) != null)
                {
                    GUI.DrawTexture(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), WeaponIcon(weapon.kind));
                    if (r.Contains(Event.current.mousePosition)) hover = weapon.name;
                }
                else GUI.Label(new Rect(r.x + 3, r.y + 3, r.width - 3, 34), slot.label, _label);
            }

            // 이름표는 다른 칸에 가리지 않게 마지막에 그린다.
            if (hover != null)
            {
                var tip = new Rect(Event.current.mousePosition.x + 14, Event.current.mousePosition.y + 14, 150, 30);
                Fill(tip, Hex("#26304a"));
                GUI.Label(tip, hover, _name);
            }
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = Style(18, TextAnchor.MiddleLeft, Hex("#202020"));
            _label = Style(11, TextAnchor.UpperLeft, Hex("#5f7d9e"));
            _name = Style(15, TextAnchor.MiddleCenter, Color.white);
        }

        static GUIStyle Style(int size, TextAnchor anchor, Color color)
        {
            var st = UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, wordWrap = false, padding = new RectOffset(0, 0, 0, 0) });
            st.normal.textColor = st.hover.textColor = color;
            return st;
        }

        static Color Hex(string s) => ColorUtility.TryParseHtmlString(s, out var c) ? c : Color.magenta;

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
