using UnityEngine;
using Fantasy.Player;

namespace Fantasy.UI
{
    /// <summary>
    /// E 키로 여닫는 장비창. 부위별 칸을 정해진 자리에 놓는다.
    /// 착용한 장비는 칸에 그림이 보이고, 더블클릭하면 벗어 아이템창으로 간다.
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
            new Slot("EYE\nACC", 2, 2), new Slot("EARRING", 3, 2),
            new Slot("CAPE", 0, 3), new Slot("CLOTHES", 1, 3), new Slot("PENDANT", 2, 3), new Slot("WEAPON", 3, 3), new Slot("SHIELD", 4, 3),
            new Slot("GLOVES", 0, 4), new Slot("PANTS", 1, 4), new Slot("BELT", 2, 4), new Slot("RING", 3, 4), new Slot("RING", 4, 4),
            new Slot("SHOES", 2, 5), new Slot("PET\nMP", 4, 5),
            new Slot("TAMING\nMOB", 0, 6), new Slot("SADDLE", 1, 6), new Slot("MOB\nEQUIP", 2, 6), new Slot("PET\nACC", 3, 6), new Slot("PET\nHP", 4, 6),
        };

        static GUIStyle _title, _label;

        /// <summary>화면 왼쪽. 미니맵이 켜져 있으면 그 아래에 놓여 다른 창과 겹치지 않는다(HUD 는 1024 높이 기준).</summary>
        public static Rect PanelRect(bool miniMapOpen) => new Rect(10f, miniMapOpen ? 334f : 44f, Width, Height);

        public static Rect SlotRect(Rect panel, Slot slot) => new Rect(panel.x + 11f + slot.col * 66f, panel.y + 68f + slot.row * 68f, 64f, 64f);

        public static void Draw(PlayerStats p, bool miniMapOpen)
        {
            EnsureStyles();
            var panel = PanelRect(miniMapOpen);
            float x = panel.x + 6, w = panel.width - 12, y = panel.y + 6;
            Fill(panel, Hex("#8a9db8"));
            Fill(new Rect(x, y, w, 32), Color.white);
            GUI.Label(new Rect(x + 10, y, w - 10, 32), "EQUIPMENT INVENTORY", _title);
            Fill(new Rect(x, y + 38, w, panel.height - 50), Color.white);

            string takeOff = null;
            foreach (var slot in Slots)
            {
                var r = SlotRect(panel, slot);
                Fill(r, Hex("#bccfe2"));
                // 한벌옷은 상의 칸에 보이고, 그동안 하의 칸은 막힌다.
                var overall = p.Equipped("OVERALL");
                var item = p.Equipped(slot.label) ?? (slot.label == "CLOTHES" ? overall : null);
                if (item != null) { if (ItemUi.Slot(r, item.icon, () => Tooltip.Of(item, p))) takeOff = item.slot; }
                else if (slot.label == "PANTS" && overall != null) Fill(r, Hex("#93a6bd"));
                else GUI.Label(new Rect(r.x + 3, r.y + 3, r.width - 3, 34), slot.label, _label);
            }
            if (takeOff != null) p.Unequip(takeOff);
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = Style(18, TextAnchor.MiddleLeft, Hex("#202020"));
            _label = Style(11, TextAnchor.UpperLeft, Hex("#5f7d9e"));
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
