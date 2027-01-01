using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.UI
{
    /// <summary>
    /// K 키로 여닫는 스킬창. 위에서부터 제목, 전직 단계 탭, 스킬북과 직업 이름, 스킬 5줄(넘치면 슬라이더), 남은 스킬 포인트.
    /// 아이콘은 Resources/UI/Skills/{스킬 id}.bytes(PNG)를 읽는다.
    /// </summary>
    public static class SkillWindow
    {
        public const float Width = 372f, RowH = 78f;
        /// <summary>한 번에 보이는 스킬 수. 더 많으면 슬라이더로 내린다.</summary>
        public const int VisibleRows = 5;
        const float ScrollW = 18f;
        const float TitleH = 42f, TabH = 34f, BookH = 80f, FootH = 48f;

        static readonly Color Frame = Hex("#8a9db8"), Gray = Hex("#e4e4e4"), Red = Hex("#c3141c"), Navy = Hex("#353347");
        static readonly Color Orange = Hex("#e07a18"), RowBlue = Hex("#cfe0ef"), IconBox = Hex("#dadada"), Ink = Hex("#202020");
        static readonly Dictionary<string, Texture2D> Icons = new Dictionary<string, Texture2D>();
        static GUIStyle _title, _tab, _name, _row, _small, _point, _empty;

        /// <summary>고른 탭. 0 은 초보자, 1~4 는 1~4차. 지금 스킬이 있는 탭은 1 뿐이다.</summary>
        public static int Tab = 1;

        /// <summary>탭마다 다른 스킬북 아이콘.</summary>
        public static Texture2D Book(int tab) => Icon("book_" + tab);

        /// <summary>창 높이는 스킬 수와 상관없이 같다.</summary>
        public static float Height => TitleH + TabH + BookH + VisibleRows * RowH + 10f + FootH;

        static Vector2 _scroll;
        static int _scrollTab;

        /// <summary>목록을 내린 거리(px).</summary>
        public static float ScrollY { get => _scroll.y; set => _scroll.y = value; }

        /// <summary>마우스가 넘치는 목록이 있는 창 위에 있어 휠을 가져가는가.</summary>
        public static bool TakesWheel { get; private set; }

        /// <summary>count 개를 늘어놓았을 때 내릴 수 있는 최대 거리(px).</summary>
        public static float MaxScroll(int count) => Mathf.Max(0, count - VisibleRows) * RowH;

        /// <summary>화면 오른쪽에 붙는 창 위치(HUD 는 1024 높이 기준).</summary>
        public static Rect PanelRect(float screenWidth) => new Rect(screenWidth - Width - 20f, 44f, Width, Height);

        /// <summary>아이콘을 읽는다. 없으면 null.</summary>
        public static Texture2D Icon(string name)
        {
            if (Icons.TryGetValue(name, out var tex) && tex != null) return tex;
            var asset = Resources.Load<TextAsset>("UI/Skills/" + name);
            if (asset == null) return null;
            tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.LoadImage(asset.bytes);
            return Icons[name] = tex;
        }

        public static void Draw(PlayerStats p, float screenWidth)
        {
            EnsureStyles();
            // I 탭은 1차 직업의 스킬, II 탭은 2차 직업의 스킬이다. 공격 스킬 뒤에 패시브·버프가 온다.
            var shown = Rows(p, Tab);
            var panel = PanelRect(screenWidth);
            if (_scrollTab != Tab) { _scrollTab = Tab; _scroll = Vector2.zero; }
            float x = panel.x + 6, w = panel.width - 12, y = panel.y + 6;
            Fill(panel, Frame);

            Fill(new Rect(x, y, w, TitleH - 10), Color.white);
            GUI.Label(new Rect(x + 10, y, w - 10, TitleH - 10), "SKILL INVENTORY", _title);
            y += TitleH - 6;

            // 전직 단계 탭. 누르면 그 단계의 스킬북과 목록을 보여준다.
            Fill(new Rect(x, y, w, TabH), Gray);
            string[] tabs = { "0", "I", "II", "III", "IV" };
            // 탭 5개를 합친 너비가 아래 스킬 칸(좌우 6 여백)과 같다.
            const float gap = 3f;
            float tabW = (w - 12 - gap * (tabs.Length - 1)) / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                var t = new Rect(x + 6 + i * (tabW + gap), y + 5, tabW, TabH - 5);
                Fill(t, i == Tab ? Red : Hex("#8d97a8"));
                GUI.Label(t, tabs[i], _tab);
                if (GUI.Button(t, GUIContent.none, GUIStyle.none)) Tab = i;
            }
            y += TabH;
            Fill(new Rect(x, y, w, 4), Red);

            // 스킬북과 이름판
            Fill(new Rect(x, y + 4, w, BookH - 4), Color.white);
            var slot = new Rect(x + 8, y + 10, 64, 64);
            var plate = new Rect(slot.xMax - 6, y + 17, w - 80, 50);
            Fill(plate, Orange);
            Fill(new Rect(plate.x + 3, plate.y + 8, plate.width - 6, plate.height - 16), Navy);
            string plateText = Tab == 1 ? p.Class.name + "의 기술" : Tab == 0 ? "초보자의 기술"
                : Tab == 2 && p.Job != null ? p.Job.name + "의 기술" : Tab + "차 전직 기술";
            GUI.Label(plate, plateText, _name);
            Fill(slot, IconBox);
            var book = Book(Tab);
            if (book != null) GUI.DrawTexture(new Rect(slot.x + 6, slot.y + 2, 52, 60), book);
            y += BookH;

            Fill(new Rect(x, y, w, VisibleRows * RowH + 10), Color.white);
            var view = new Rect(x + 6, y + 6, w - 12, VisibleRows * RowH - 6);
            bool overflow = shown.Count > VisibleRows;
            TakesWheel = overflow && panel.Contains(Event.current.mousePosition);
            _scroll.y = Mathf.Clamp(_scroll.y, 0f, MaxScroll(shown.Count));
            if (shown.Count > 0)
            {
                // 잘려서 안 보이는 줄에는 툴팁을 띄우지 않는다.
                bool over = view.Contains(Event.current.mousePosition);
                float rowW = view.width - (overflow ? ScrollW : 0f);
                var content = new Rect(0f, 0f, rowW, shown.Count * RowH - 6);
                _scroll = GUI.BeginScrollView(view, _scroll, content, false, false, GUIStyle.none, overflow ? GUI.skin.verticalScrollbar : GUIStyle.none);
                for (int n = 0; n < shown.Count; n++) Row(p, shown[n], new Rect(0f, n * RowH, rowW, RowH - 6), over);
                GUI.EndScrollView();
            }
            else
                GUI.Label(new Rect(x + 6, y + 30, w - 12, 30), "아직 배울 수 있는 기술이 없습니다", _empty);
            y += VisibleRows * RowH + 10;

            var foot = new Rect(x, y, w, panel.yMax - y - 6);
            GUI.Label(new Rect(foot.x + 8, foot.y + 4, 150, foot.height - 4), "SKILL POINT", _title);
            var box = new Rect(foot.x + 150, foot.y + 8, 70, foot.height - 10);
            Fill(box, Color.white);
            GUI.Label(box, p.SkillPoints.ToString(), _point);
        }

        /// <summary>tab 단계에 보이는 스킬의 칸 번호.</summary>
        public static List<int> Rows(PlayerStats p, int tab)
        {
            var list = new List<int>();
            for (int i = 0; i < p.Skills.Count; i++)
            {
                var sk = p.Skills[i];
                bool first = p.Class.skills.Contains(sk) || p.Class.extras.Contains(sk);
                if (tab == (first ? 1 : 2)) list.Add(i);
            }
            return list;
        }

        static void Row(PlayerStats p, int i, Rect r, bool hover)
        {
            var sk = p.Skills[i];
            bool locked = p.Level < sk.unlockLevel;

            if (hover) ItemUi.Hover(r, () => Tooltip.OfSkill(p, i));

            var iconBox = new Rect(r.x, r.y, r.height, r.height);
            Fill(iconBox, IconBox);
            var icon = Icon(sk.id);
            var old = GUI.color;
            if (icon != null)
            {
                GUI.color = locked || p.SkillLevel(i) < 1 ? new Color(0.45f, 0.45f, 0.45f, 0.8f) : Color.white;
                GUI.DrawTexture(new Rect(iconBox.x + 8, iconBox.y + 8, iconBox.width - 16, iconBox.height - 16), icon);
                GUI.color = old;
            }

            var info = new Rect(iconBox.xMax + 3, r.y, r.width - iconBox.width - 3, r.height);
            Fill(info, RowBlue);
            GUI.Label(new Rect(info.x + 10, info.y + 6, info.width - 12, 26), sk.name, _row);
            Fill(new Rect(info.x + 8, info.y + 36, info.width - 16, 2), Color.white);
            GUI.Label(new Rect(info.x + 10, info.y + 42, 60, 26), locked ? "-" : p.SkillLevel(i).ToString(), _row);
            string key = sk.Passive ? "" : KeyBindings.Label(KeyBindings.KeyOf(p.SkillAction(i)));
            int shownLevel = Mathf.Max(1, p.SkillLevel(i));
            string note = locked ? $"Lv.{sk.unlockLevel} 해금"
                : sk.Passive ? $"패시브  /{p.SkillMaxLevel(i)}"
                : sk.HasTable ? $"[{key}]  버프  MP {sk.Value("mp", shownLevel):0}  /{p.SkillMaxLevel(i)}"
                : $"[{key}]  {(sk.hpCost > 0 ? $"HP {sk.hpCost} " : "")}MP {sk.mpCost}  {sk.Effect(p.SkillPower(i), false)}";
            GUI.Label(new Rect(info.x + 44, info.y + 43, info.width - 80, 24), note, _small);

            var plus = new Rect(info.xMax - 32, info.y + 42, 26, 24);
            bool can = p.CanRaiseSkill(i);
            Fill(plus, can ? Orange : Hex("#a9b4c2"));
            GUI.Label(plus, "+", _tab);
            if (can && GUI.Button(plus, GUIContent.none, GUIStyle.none)) p.RaiseSkill(i);
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = Style(18, TextAnchor.MiddleLeft, Ink);
            _tab = Style(18, TextAnchor.MiddleCenter, Color.white);
            _name = Style(19, TextAnchor.MiddleCenter, Color.white);
            _row = Style(18, TextAnchor.MiddleLeft, Ink);
            _small = Style(14, TextAnchor.MiddleLeft, Hex("#4a5568"));
            _point = Style(19, TextAnchor.MiddleCenter, Ink);
            _empty = Style(15, TextAnchor.MiddleCenter, Hex("#4a5568"));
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
