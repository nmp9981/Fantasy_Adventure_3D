using UnityEngine;
using Fantasy.Player;

namespace Fantasy.UI
{
    /// <summary>
    /// I 키로 여닫는 아이템창. 위에서부터 제목, 장비·소비·기타 탭, 가로 4 × 세로 6 칸, 소지 메소.
    /// 장비 탭에는 가방의 장비가 보이고, 더블클릭하면 착용한다. 소비 탭의 물약은 더블클릭하면 마신다. 기타 탭에는 몬스터 전리품이 쌓인다.
    /// </summary>
    public static class ItemWindow
    {
        public const float Width = 350f, Height = 578f;
        public const int Columns = 4, Rows = 6;
        /// <summary>기타 탭에서 맨 위에 보이는 줄.</summary>
        public static int EtcTop;
        /// <summary>소비 탭에서 맨 위에 보이는 줄.</summary>
        public static int UseTop;
        /// <summary>더블클릭해 바르려는 주문서의 id. 창을 그린 쪽이 가져간 뒤 비운다.</summary>
        public static string PickedScroll;
        /// <summary>마우스가 넘길 것이 있는 창 위에 있어, 휠을 카메라가 아니라 창이 쓴다.</summary>
        public static bool TakesWheel { get; private set; }

        public static readonly string[] Tabs = { "장비", "소비", "기타" };
        /// <summary>고른 탭(Tabs 의 순서).</summary>
        public static int Tab;

        static GUIStyle _title, _money, _unit, _tab;
        static Texture2D _coin;

        /// <summary>화면 오른쪽. 스킬창이 열려 있으면 그 왼쪽에 붙는다(HUD 는 1024 높이 기준).</summary>
        public static Rect PanelRect(float screenWidth, bool skillOpen) =>
            new Rect(screenWidth - Width - 20f - (skillOpen ? SkillWindow.Width + 8f : 0f), 44f, Width, Height);

        /// <summary>칸 index(왼쪽 위부터 가로 방향)의 위치.</summary>
        public static Rect SlotRect(Rect panel, int index) =>
            new Rect(panel.x + 16f + index % Columns * 72f, panel.y + 100f + index / Columns * 68f, 64f, 64f);

        /// <summary>탭 index 의 위치. 탭을 모두 합친 너비가 아래 칸들의 너비와 같다.</summary>
        public static Rect TabRect(Rect panel, int index)
        {
            const float gap = 3f;
            float left = SlotRect(panel, 0).xMin, right = SlotRect(panel, Columns - 1).xMax;
            float width = (right - left - gap * (Tabs.Length - 1)) / Tabs.Length;
            return new Rect(left + index * (width + gap), panel.y + 47f, width, 29f);
        }

        public static Texture2D Coin
        {
            get
            {
                if (_coin != null) return _coin;
                var asset = Resources.Load<TextAsset>("UI/coin");
                if (asset == null) return null;
                _coin = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                _coin.LoadImage(asset.bytes);
                return _coin;
            }
        }

        public static void Draw(float screenWidth, bool skillOpen, PlayerStats player)
        {
            EnsureStyles();
            var panel = PanelRect(screenWidth, skillOpen);
            float x = panel.x + 6, w = panel.width - 12, y = panel.y + 6;
            Fill(panel, Hex("#8a9db8"));

            Fill(new Rect(x, y, w, 32), Color.white);
            GUI.Label(new Rect(x + 10, y, w - 10, 32), "ITEM INVENTORY", _title);

            Fill(new Rect(x, y + 36, w, 34), Hex("#e4e4e4"));
            Fill(new Rect(x, y + 70, w, 5), Hex("#c3141c"));
            for (int i = 0; i < Tabs.Length; i++)
            {
                var t = TabRect(panel, i);
                Fill(t, Hex(i == Tab ? "#f500bc" : "#8d97a8"));
                GUI.Label(t, Tabs[i], _tab);
                if (GUI.Button(t, GUIContent.none, GUIStyle.none)) Tab = i;
            }

            Fill(new Rect(x, y + 75, w, panel.height - 62 - 81), Color.white);
            for (int i = 0; i < Columns * Rows; i++)
            {
                var slot = SlotRect(panel, i);
                Fill(slot, Hex("#d6d8c8"));
                Fill(new Rect(slot.x + 3, slot.y + 3, slot.width - 6, slot.height - 6), Hex("#edeedd"));
            }
            // 착용하면 목록이 바뀌므로, 다 그린 뒤 한 번만 처리한다.
            int wear = -1;
            for (int i = 0; Tab == 0 && i < player.Bag.Count && i < Columns * Rows; i++)
                if (ItemUi.Slot(SlotRect(panel, i), player.Bag[i].icon, () => Tooltip.Of(player.Bag[i], player))) wear = i;
            if (wear >= 0) player.Equip(wear);

            // 소비(물약 다음에 주문서)와 전리품은 종류가 칸보다 많을 수 있어 줄 단위로 넘긴다.
            int potions = player.Potions.Count;
            int total = Tab == 1 ? potions + player.Scrolls.Count : Tab == 2 ? player.Etcs.Count : 0;
            int hidden = Mathf.Max(0, (total + Columns - 1) / Columns - Rows);
            int top = Tab == 1 ? UseTop : EtcTop;
            var ev = Event.current;
            TakesWheel = hidden > 0 && panel.Contains(ev.mousePosition);
            top = Mathf.Clamp(top, 0, hidden);
            if (hidden > 0)
            {
                if (TakesWheel && ev.type == EventType.ScrollWheel) { top = Mathf.Clamp(top + (ev.delta.y > 0 ? 1 : -1), 0, hidden); ev.Use(); }
                top = Mathf.RoundToInt(GUI.VerticalScrollbar(new Rect(panel.x + 310f, panel.y + 100f, 14f, Rows * 68f - 4f), top, Rows, 0, hidden + Rows));
            }
            if (Tab == 1) UseTop = top; else if (Tab == 2) EtcTop = top;

            int drink = -1;
            for (int i = 0; Tab == 1 && i < Columns * Rows && UseTop * Columns + i < total; i++)
            {
                var slot = SlotRect(panel, i);
                int index = UseTop * Columns + i, count;
                if (index < potions)
                {
                    var stack = player.Potions[index];
                    if (ItemUi.Slot(slot, stack.data.icon, () => Tooltip.Of(stack.data))) drink = index;
                    count = stack.count;
                }
                else
                {
                    var stack = player.Scrolls[index - potions];
                    if (ItemUi.Slot(slot, stack.data.icon, () => Tooltip.Of(stack.data))) PickedScroll = stack.data.id;
                    count = stack.count;
                }
                GUI.Label(new Rect(slot.x, slot.yMax - 22, slot.width - 5, 20), count.ToString(), _money);
            }
            if (drink >= 0) player.UsePotion(drink);
            for (int i = 0; Tab == 2 && i < Columns * Rows && EtcTop * Columns + i < player.Etcs.Count; i++)
            {
                var slot = SlotRect(panel, i);
                var stack = player.Etcs[EtcTop * Columns + i];
                ItemUi.Slot(slot, stack.data.icon, () => Tooltip.Of(stack.data));
                GUI.Label(new Rect(slot.x, slot.yMax - 22, slot.width - 5, 20), stack.count.ToString(), _money);
            }

            float footY = panel.yMax - 46;
            if (Coin != null) GUI.DrawTexture(new Rect(x + 6, footY + 4, 32, 32), Coin);
            var box = new Rect(x + 46, footY + 4, w - 108, 32);
            Fill(box, Color.white);
            GUI.Label(new Rect(box.x, box.y, box.width - 10, box.height), player.Meso.ToString("N0"), _money);
            GUI.Label(new Rect(box.xMax + 6, box.y, 52, box.height), "메소", _unit);
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = Style(18, TextAnchor.MiddleLeft);
            _money = Style(18, TextAnchor.MiddleRight);
            _unit = Style(22, TextAnchor.MiddleLeft);
            _tab = Style(18, TextAnchor.MiddleCenter);
            _tab.normal.textColor = _tab.hover.textColor = Color.white;
        }

        static GUIStyle Style(int size, TextAnchor anchor)
        {
            var st = UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, wordWrap = false, padding = new RectOffset(0, 0, 0, 0) });
            st.normal.textColor = st.hover.textColor = Hex("#202020");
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
