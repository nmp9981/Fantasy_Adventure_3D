using System;
using UnityEngine;
using Fantasy.Data;
using Fantasy.Player;
using Fantasy.World;

namespace Fantasy.UI
{
    /// <summary>
    /// 상점 창. 왼쪽은 구매(상점 주인과 파는 물건), 오른쪽은 판매(플레이어와 가진 장비·소비·기타 물건, 소지 메소).
    /// 줄을 눌러 고르고 단추를 누르거나, 줄을 더블클릭하면 확인창이 뜬다.
    /// 장비는 사고팔지 묻고, 소비·기타 물건은 몇 개인지 입력받는다.
    /// </summary>
    public class ShopWindow
    {
        /// <summary>틀 그림(463 × 339)을 몇 배로 그리는가(1024 높이 기준).</summary>
        const float Scale = 1.7f;
        const float FrameW = 463f, FrameH = 339f;
        public const int Rows = 5;
        public static readonly string[] SellTabs = { "장비", "소비", "기타" };

        public ShopNpc Npc { get; private set; }
        /// <summary>오른쪽에서 고른 탭(SellTabs 의 순서).</summary>
        public int Tab { get; private set; }
        /// <summary>고른 줄(목록 전체에서의 순서). 없으면 -1.</summary>
        public int BuySelected { get; private set; } = -1;
        public int SellSelected { get; private set; } = -1;
        /// <summary>마지막 거래에서 알릴 말.</summary>
        public string Message { get; private set; } = "";
        int _buyTop, _sellTop;

        /// <summary>떠 있는 확인창의 종류.</summary>
        public enum Dialog { None, Buy, Sell, BuyCount, SellCount }
        public Dialog Asking { get; private set; }
        /// <summary>수량 칸에 적힌 글.</summary>
        public string CountText { get; private set; } = "";
        const int MaxDigits = 4;
        /// <summary>처음 적혀 있는 1 은 첫 숫자를 치면 지워진다.</summary>
        bool _fresh;
        /// <summary>확인창을 띄울 때 고른 물건(파는 쪽은 가방의 그 물건, 사는 쪽은 상점 물건 id).</summary>
        object _target;

        GameObject _studio;
        RenderTexture _npcFace, _playerFace;
        GUIStyle _name, _price, _button, _tabStyle, _money, _msg, _ask;

        /// <summary>창을 띄울 때 두 사람의 초상화를 만든다. 맵에서 멀리 떨어진 곳에 따로 세워 찍는다.</summary>
        public ShopWindow(ShopNpc npc, PlayerStats player)
        {
            Npc = npc;
            _studio = new GameObject("ShopPortraits");

            var seller = new GameObject("PortraitNpc");
            seller.transform.SetParent(_studio.transform, false);
            seller.transform.position = new Vector3(0f, -500f, 0f);
            ShopNpc.Dress(seller);
            _npcFace = Shoot(seller.transform);

            var buyer = new GameObject("PortraitPlayer");
            buyer.transform.SetParent(_studio.transform, false);
            buyer.transform.position = new Vector3(20f, -500f, 0f);
            var model = buyer.AddComponent<HumanoidModel>();
            model.Apply(Fantasy.Combat.Fx.Parse(player.Class.attack.fxColor));
            model.Equip(player.WeaponKind);
            model.Wear(player.Equipped);
            _playerFace = Shoot(buyer.transform);

            // 작은 초상화에서는 모자 그림자가 얼굴을 가리므로 끈다.
            foreach (var r in _studio.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        RenderTexture Shoot(Transform who)
        {
            // 햇빛을 받는 쪽(게임 카메라가 보는 -Z)을 보게 세운다.
            who.rotation = Quaternion.Euler(0f, 180f, 0f);
            var texture = new RenderTexture(160, 180, 16, RenderTextureFormat.ARGB32);
            var go = new GameObject("PortraitCamera");
            go.transform.SetParent(_studio.transform, false);
            var forward = Quaternion.Euler(0f, 18f, 0f) * who.forward;
            go.transform.position = who.position + forward * 4f;
            go.transform.rotation = Quaternion.LookRotation(-forward);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 1.16f;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 10f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.targetTexture = texture;
            return texture;
        }

        public void Close()
        {
            Cancel();
            if (_studio != null) UnityEngine.Object.Destroy(_studio);
            _studio = null;
            if (_npcFace != null) { _npcFace.Release(); UnityEngine.Object.Destroy(_npcFace); }
            if (_playerFace != null) { _playerFace.Release(); UnityEngine.Object.Destroy(_playerFace); }
        }

        // ── 거래 ──
        public void SelectTab(int tab)
        {
            if (tab == Tab) return;
            Tab = tab; SellSelected = -1; _sellTop = 0;
        }

        public void SelectBuy(int index) => BuySelected = index;
        public void SelectSell(int index) => SellSelected = index;

        /// <summary>고른 물건을 살지 묻는다. 물약은 수량을 입력받는다.</summary>
        public void RequestBuy(PlayerStats player)
        {
            var stock = player.ShopStock();
            if (BuySelected < 0 || BuySelected >= stock.Count) { Message = "살 물건을 고르세요"; return; }
            _target = stock[BuySelected].id;
            Ask(player.Items.FindPotion(stock[BuySelected].id) != null ? Dialog.BuyCount : Dialog.Buy);
        }

        /// <summary>지금 탭에 있는 줄 수.</summary>
        int SellRows(PlayerStats player) => Tab == 0 ? player.Bag.Count : Tab == 1 ? player.Potions.Count : player.Etcs.Count;

        /// <summary>고른 물건을 팔지 묻는다. 소비·기타는 수량을 입력받는다.</summary>
        public void RequestSell(PlayerStats player)
        {
            if (SellSelected < 0 || SellSelected >= SellRows(player)) { Message = "팔 물건을 고르세요"; return; }
            _target = Tab == 0 ? (object)player.Bag[SellSelected]
                    : Tab == 1 ? (object)player.Potions[SellSelected] : player.Etcs[SellSelected];
            Ask(Tab == 0 ? Dialog.Sell : Dialog.SellCount);
        }

        void Ask(Dialog kind)
        {
            Asking = kind; CountText = "1"; _fresh = true; Message = "";
        }

        public void Cancel()
        {
            Asking = Dialog.None; _target = null;
        }

        /// <summary>수량 칸에 숫자 하나를 친다. 팔 때는 가진 수를 넘지 않는다.</summary>
        public void TypeDigit(char c)
        {
            if (Asking != Dialog.BuyCount && Asking != Dialog.SellCount) return;
            if (c < '0' || c > '9') return;
            var text = _fresh ? "" : CountText;
            if (text.Length >= MaxDigits || (text.Length == 0 && c == '0')) return;
            text += c; _fresh = false;
            int owned = _target is PotionStack p ? p.count : _target is EtcStack e ? e.count : int.MaxValue;
            if (Asking == Dialog.SellCount && int.Parse(text) > owned) text = owned.ToString();
            CountText = text;
        }

        public void Backspace()
        {
            if (CountText.Length == 0) return;
            CountText = CountText.Substring(0, CountText.Length - 1); _fresh = false;
        }

        /// <summary>확인을 눌러 거래한다. 수량이 비어 있으면 확인창을 그대로 둔다.</summary>
        public bool Confirm(PlayerStats player)
        {
            var kind = Asking;
            if (kind == Dialog.None) return false;
            int count = 1;
            if (kind == Dialog.BuyCount || kind == Dialog.SellCount)
                if (!int.TryParse(CountText, out count) || count < 1) return false;
            var target = _target;
            Cancel();
            return kind == Dialog.Buy || kind == Dialog.BuyCount ? Buy(player, (string)target, count) : Sell(player, target, count);
        }

        bool Buy(PlayerStats player, string id, int count)
        {
            var goods = player.ShopStock().Find(g => g.id == id);
            bool done = player.Buy(id, count, out var reason);
            Message = !done ? reason : count > 1 ? $"{goods.name} {count}개 구매" : $"{goods.name} 구매";
            return done;
        }

        // 창이 떠 있는 동안 가방이 바뀔 수 있으므로, 순서가 아니라 고른 물건으로 다시 찾는다.
        bool Sell(PlayerStats player, object target, int count)
        {
            int rows = SellRows(player), index = -1;
            for (int i = 0; i < rows && index < 0; i++)
            {
                object row = Tab == 0 ? (object)player.Bag[i] : Tab == 1 ? (object)player.Potions[i] : player.Etcs[i];
                if (row == target) index = i;
            }
            if (index < 0) return false;
            var name = target is ItemData item ? item.name : target is PotionStack p ? p.data.name : ((EtcStack)target).data.name;
            bool done = Tab == 0 ? player.SellItem(index)
                      : Tab == 1 ? player.SellPotion(index, count) : player.SellEtc(index, count);
            if (!done) return false;
            Message = count > 1 ? $"{name} {count}개 판매" : $"{name} 판매";
            // 그 칸이 없어지면 고른 것을 푼다. 다른 물건을 이어서 팔지 않게 한다.
            if (Tab == 0 || SellRows(player) < rows) SellSelected = -1;
            return true;
        }

        // ── 확인창 ──
        /// <summary>확인창 그림의 크기와 단추 자리(그림 좌표).</summary>
        (string image, Rect size, Rect ok, Rect cancel) Layout()
        {
            if (Asking == Dialog.Buy) return ("shop_confirm_buy", new Rect(0, 0, 281, 114), new Rect(185, 86, 40, 18), new Rect(230, 86, 40, 18));
            if (Asking == Dialog.Sell) return ("shop_confirm_sell", new Rect(0, 0, 277, 110), new Rect(183, 85, 40, 18), new Rect(228, 85, 40, 18));
            return ("shop_count", new Rect(0, 0, 278, 121), new Rect(180, 92, 42, 20), new Rect(226, 92, 42, 20));
        }

        static Rect DialogRect(Rect panel, Rect size) =>
            new Rect(Mathf.Round(panel.center.x - size.width * Scale / 2f), Mathf.Round(panel.center.y - size.height * Scale / 2f),
                     size.width * Scale, size.height * Scale);

        /// <summary>확인창이 뜬 동안의 입력. 마우스는 뒤의 상점 창에 넘기지 않는다.</summary>
        void DialogInput(PlayerStats player, Rect panel)
        {
            var e = Event.current;
            var (_, size, ok, cancel) = Layout();
            var box = DialogRect(panel, size);
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) Confirm(player);
                else if (e.keyCode == KeyCode.Backspace) Backspace();
                else if (char.IsDigit(e.character)) TypeDigit(e.character);
                else return;
                e.Use();
            }
            else if (e.isMouse || e.type == EventType.ScrollWheel)
            {
                if (e.type == EventType.MouseDown && e.button == 0)
                {
                    if (At(box, ok.x, ok.y, ok.width, ok.height).Contains(e.mousePosition)) Confirm(player);
                    else if (At(box, cancel.x, cancel.y, cancel.width, cancel.height).Contains(e.mousePosition)) Cancel();
                }
                e.Use();
            }
        }

        void DrawDialog(Rect panel)
        {
            var (image, size, _, _) = Layout();
            var box = DialogRect(panel, size);
            var picture = ItemUi.Icon(image);
            if (picture != null) GUI.DrawTexture(box, picture);
            if (Asking != Dialog.BuyCount && Asking != Dialog.SellCount) return;
            GUI.Label(At(box, 0, 25, size.width, 20), Asking == Dialog.BuyCount ? "몇 개 구매하시겠습니까?" : "몇 개 판매하시겠습니까?", _ask);
            GUI.Label(At(box, 22, 57, 232, 18), CountText, _money);
        }

        // ── 그리기 ──
        public static Rect PanelRect(float screenWidth) =>
            new Rect(Mathf.Round((screenWidth - FrameW * Scale) / 2f), 160f, FrameW * Scale, FrameH * Scale);

        /// <summary>틀 그림의 좌표를 화면 좌표로 바꾼다.</summary>
        static Rect At(Rect panel, float x, float y, float w, float h) =>
            new Rect(panel.x + x * Scale, panel.y + y * Scale, w * Scale, h * Scale);

        /// <summary>창을 그린다. 나가기를 누르면 false.</summary>
        public bool Draw(PlayerStats player, float screenWidth)
        {
            EnsureStyles();
            var panel = PanelRect(screenWidth);
            var frame = ItemUi.Icon("shop_frame");
            if (frame != null) GUI.DrawTexture(panel, frame);
            if (Asking != Dialog.None && Event.current.type != EventType.Repaint) DialogInput(player, panel);

            if (_npcFace != null) GUI.DrawTexture(At(panel, 22, 9, 64, 72), _npcFace);
            if (_playerFace != null) GUI.DrawTexture(At(panel, 252, 9, 64, 72), _playerFace);

            bool stay = !Button(At(panel, 136, 14, 80, 16), "상점 나가기", "#8fc31f");
            if (Button(At(panel, 136, 33, 80, 16), "아이템 사기", "#f08030")) RequestBuy(player);
            if (Button(At(panel, 366, 33, 80, 16), "아이템 팔기", "#f08030")) RequestSell(player);
            GUI.Label(At(panel, 361, 65, 88, 15), player.Meso.ToString("N0"), _money);

            for (int i = 0; i < SellTabs.Length; i++)
            {
                var tab = At(panel, 237 + i * 48, 95, 45, 21);
                Fill(tab, Hex(i == Tab ? "#f500bc" : "#8d97a8"));
                GUI.Label(tab, SellTabs[i], _tabStyle);
                if (GUI.Button(tab, GUIContent.none, GUIStyle.none)) SelectTab(i);
            }

            var stock = player.ShopStock();
            List(panel, 0f, stock.Count, ref _buyTop, BuySelected,
                i => (stock[i].icon, stock[i].name, stock[i].price), i => Tooltip.Of(player, stock[i].id), SelectBuy, () => RequestBuy(player));

            if (Tab == 0)
                List(panel, 230f, player.Bag.Count, ref _sellTop, SellSelected,
                    i => (player.Bag[i].icon, player.Bag[i].name, player.SellPrice(player.Bag[i].price)), i => Tooltip.Of(player.Bag[i], player), SelectSell, () => RequestSell(player));
            else if (Tab == 1)
                List(panel, 230f, player.Potions.Count, ref _sellTop, SellSelected,
                    i => (player.Potions[i].data.icon, $"{player.Potions[i].data.name} × {player.Potions[i].count}",
                          player.SellPrice(player.Potions[i].data.price)), i => Tooltip.Of(player.Potions[i].data), SelectSell, () => RequestSell(player));
            else
                List(panel, 230f, player.Etcs.Count, ref _sellTop, SellSelected,
                    i => (player.Etcs[i].data.icon, $"{player.Etcs[i].data.name} × {player.Etcs[i].count}",
                          player.SellPrice(player.Etcs[i].data.price)), i => Tooltip.Of(player.Etcs[i].data), SelectSell, () => RequestSell(player));

            if (Message.Length > 0) GUI.Label(new Rect(panel.x, panel.yMax + 6f, panel.width, 30f), Message, _msg);
            if (Asking != Dialog.None) DrawDialog(panel);
            return stay;
        }

        /// <summary>물건 줄 5개와 넘치면 보이는 스크롤 막대. offset 은 왼쪽 목록이면 0, 오른쪽이면 230.</summary>
        void List(Rect panel, float offset, int count, ref int top, int selected,
                  Func<int, (string icon, string name, int price)> row, Func<int, Tooltip> tip, Action<int> select, Action trade)
        {
            var area = At(panel, 6 + offset, 126, 218, Rows * 40);
            var e = Event.current;
            int max = Mathf.Max(0, count - Rows);
            if (e.type == EventType.ScrollWheel && area.Contains(e.mousePosition))
            {
                top += e.delta.y > 0f ? 1 : -1;
                e.Use();
            }
            top = Mathf.Clamp(top, 0, max);
            if (max > 0)
                top = Mathf.RoundToInt(GUI.VerticalScrollbar(At(panel, 208 + offset, 127, 10, Rows * 40 - 4), top, Rows, 0, count));

            int traded = -1;
            for (int i = 0; i < Rows && top + i < count; i++)
            {
                int index = top + i;
                float y = 127 + i * 40;
                var line = At(panel, 6 + offset, y, 199, 36);
                if (index == selected) Fill(At(panel, 43 + offset, y, 162, 36), new Color(1f, 0.82f, 0.25f, 0.45f));
                var (icon, name, price) = row(index);
                var texture = ItemUi.Icon(icon);
                if (texture != null) GUI.DrawTexture(At(panel, 8 + offset, y + 2, 31, 31), texture);
                // 툴팁은 그림에 올렸을 때만 띄운다. 줄 전체면 목록을 가린다.
                if (Asking == Dialog.None) ItemUi.Hover(At(panel, 8 + offset, y + 2, 31, 31), () => tip(index));
                GUI.Label(At(panel, 50 + offset, y, 154, 17), name, _name);
                GUI.Label(At(panel, 50 + offset, y + 19, 154, 17), $"{price:N0} 메소", _price);

                if (e.type != EventType.MouseDown || e.button != 0 || !line.Contains(e.mousePosition)) continue;
                select(index);
                if (e.clickCount == 2) traded = index;
                e.Use();
            }
            // 거래하면 목록이 바뀌므로 다 그린 뒤에 처리한다.
            if (traded >= 0) trade();
        }

        bool Button(Rect r, string text, string color)
        {
            Fill(r, Hex("#5a6270"));
            Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), Hex(color));
            GUI.Label(r, text, _button);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void EnsureStyles()
        {
            if (_name != null) return;
            _name = Style(20, TextAnchor.MiddleLeft, "#202020");
            _price = Style(19, TextAnchor.MiddleLeft, "#202020");
            _button = Style(18, TextAnchor.MiddleCenter, "#ffffff");
            _tabStyle = Style(22, TextAnchor.MiddleCenter, "#ffffff");
            _money = Style(20, TextAnchor.MiddleRight, "#202020");
            _msg = Style(20, TextAnchor.MiddleCenter, "#ffffff");
            _ask = Style(22, TextAnchor.MiddleCenter, "#ffffff");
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
