using UnityEngine;
using Fantasy.Data;
using Fantasy.Player;

namespace Fantasy.UI
{
    /// <summary>
    /// 주문서를 바를 장비를 고르는 창. 아이템창 "소비" 탭에서 주문서를 더블클릭하면 열린다.
    /// 그 주문서를 바를 수 있는 착용·가방 장비가 보이고, 줄의 단추를 누르면 한 장을 바른다.
    /// </summary>
    public class ScrollWindow
    {
        public const float Width = 560f, RowH = 68f;
        public const int Rows = 6;

        /// <summary>바를 주문서의 id.</summary>
        public string Id { get; }
        /// <summary>마지막으로 바른 결과. 아직 없으면 빈 글.</summary>
        public string Message { get; private set; } = "";
        /// <summary>마지막으로 바른 주문서가 성공했는가.</summary>
        public bool Succeeded { get; private set; }
        int _top;
        GUIStyle _title, _name, _info, _msg;

        public ScrollWindow(string id) => Id = id;

        /// <summary>target 에 한 장을 바르고 결과를 창에 적는다.</summary>
        public bool Apply(PlayerStats player, ItemData target)
        {
            bool used = player.UseScroll(Id, target, out var success, out var result);
            Message = result; Succeeded = success;
            return used;
        }

        public static Rect PanelRect(float screenWidth) =>
            new Rect(Mathf.Round((screenWidth - Width) / 2f), 170f, Width, 150f + Rows * RowH);

        /// <summary>창을 그린다. 닫기를 누르면 false.</summary>
        public bool Draw(PlayerStats player, float screenWidth)
        {
            EnsureStyles();
            var scroll = ScrollDatabase.Values.Find(Id);
            if (scroll == null) return false;
            var panel = PanelRect(screenWidth);
            Fill(panel, Hex("#8a9db8"));
            var head = new Rect(panel.x + 6, panel.y + 6, panel.width - 12, 70);
            Fill(head, Color.white);
            var icon = ItemUi.Icon(scroll.icon);
            if (icon != null) GUI.DrawTexture(new Rect(head.x + 8, head.y + 9, 52, 52), icon);
            GUI.Label(new Rect(head.x + 70, head.y + 8, head.width - 80, 28), $"{scroll.name}  × {player.ScrollCount(Id)}", _title);
            var effect = "";
            foreach (var (stat, value) in scroll.Bonuses()) effect += $"{stat} +{value}  ";
            GUI.Label(new Rect(head.x + 70, head.y + 38, head.width - 80, 24), $"성공률 {scroll.rate}%   {effect}", _info);

            var targets = player.ScrollTargets(scroll);
            var area = new Rect(panel.x + 6, panel.y + 82, panel.width - 12, Rows * RowH);
            Fill(area, Color.white);
            int max = Mathf.Max(0, targets.Count - Rows);
            var e = Event.current;
            if (max > 0 && e.type == EventType.ScrollWheel && area.Contains(e.mousePosition)) { _top += e.delta.y > 0 ? 1 : -1; e.Use(); }
            _top = Mathf.Clamp(_top, 0, max);
            if (max > 0) _top = Mathf.RoundToInt(GUI.VerticalScrollbar(new Rect(area.xMax - 16, area.y + 2, 14, area.height - 4), _top, Rows, 0, targets.Count));
            if (targets.Count == 0) GUI.Label(area, "바를 수 있는 장비가 없습니다", _msg);

            // 바르면 목록이 바뀌므로 다 그린 뒤에 처리한다.
            ItemData apply = null;
            for (int i = 0; i < Rows && _top + i < targets.Count; i++)
            {
                var item = targets[_top + i];
                var row = new Rect(area.x + 4, area.y + i * RowH + 2, area.width - 24, RowH - 4);
                Fill(row, Hex("#edeedd"));
                var picture = new Rect(row.x + 6, row.y + 6, 52, 52);
                var texture = ItemUi.Icon(item.icon);
                if (texture != null) GUI.DrawTexture(picture, texture);
                ItemUi.Hover(picture, () => Tooltip.Of(item, player));
                string worn = player.Equipped(item.slot) == item ? "  (착용 중)" : "";
                GUI.Label(new Rect(row.x + 68, row.y + 6, 320, 26), Tooltip.NameOf(item) + worn, _name);
                int left = player.UpgradesLeft(item);
                GUI.Label(new Rect(row.x + 68, row.y + 34, 320, 24), $"남은 강화 횟수 {left}", _info);
                GUI.enabled = left > 0 && player.ScrollCount(Id) > 0;
                if (GUI.Button(new Rect(row.xMax - 100, row.y + 14, 92, 36), "바르기")) apply = item;
                GUI.enabled = true;
            }
            if (apply != null) Apply(player, apply);

            float foot = area.yMax + 8;
            if (Message.Length > 0)
            {
                var box = new Rect(panel.x + 6, foot, panel.width - 130, 48);
                Fill(box, Hex(Succeeded ? "#2f8f4e" : "#8d3b46"));
                GUI.Label(box, Message, _msg);
                _msg.normal.textColor = Color.white;
            }
            return !GUI.Button(new Rect(panel.xMax - 112, foot + 6, 106, 36), "닫기 (Esc)");
        }

        void EnsureStyles()
        {
            if (_title != null) return;
            _title = Style(21, TextAnchor.MiddleLeft, "#202020");
            _name = Style(19, TextAnchor.MiddleLeft, "#202020");
            _info = Style(17, TextAnchor.MiddleLeft, "#404858");
            _msg = Style(19, TextAnchor.MiddleCenter, "#404858");
        }

        static GUIStyle Style(int size, TextAnchor anchor, string color)
        {
            var st = UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, wordWrap = false, padding = new RectOffset(0, 0, 0, 0) });
            st.normal.textColor = st.hover.textColor = Hex(color);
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
