using UnityEngine;
using UnityEngine.InputSystem;
using Fantasy.Player;

namespace Fantasy.UI
{
    /// <summary>
    /// P 키로 여는 키 설정 창. 아래 목록의 스킬·물약을 끌어다 키에 놓는다.
    /// 키의 아이콘을 다른 키로 끌면 옮겨지고, 키 밖에 놓으면 빠진다.
    /// </summary>
    public static class KeyWindow
    {
        public const float Width = 1060f, Height = 560f, Top = 120f;
        const float Cap = 62f, Gap = 4f;

        // 한 줄의 키. 배치할 수 없는 키는 쓰임새를 적어 둔다.
        static readonly (Key key, string use)[][] Rows =
        {
            new (Key, string)[] { (Key.Digit1, null), (Key.Digit2, null), (Key.Digit3, null), (Key.Digit4, null), (Key.Digit5, null), (Key.Digit6, null),
                    (Key.Digit7, null), (Key.Digit8, null), (Key.Digit9, null), (Key.Digit0, null), (Key.Minus, null), (Key.Equals, null) },
            new (Key, string)[] { (Key.Q, "퀘스트"), (Key.W, "월드맵"), (Key.E, "장비창"), (Key.R, null), (Key.T, null), (Key.Y, null), (Key.U, null),
                    (Key.I, "아이템"), (Key.O, "소리"), (Key.P, "키설정"), (Key.LeftBracket, null), (Key.RightBracket, null) },
            new (Key, string)[] { (Key.A, "1인칭←"), (Key.S, "능력치"), (Key.D, "1인칭→"), (Key.F, null), (Key.G, null), (Key.H, null), (Key.J, null),
                    (Key.K, "스킬창"), (Key.L, null), (Key.Semicolon, null), (Key.Quote, null) },
            new (Key, string)[] { (Key.LeftShift, null), (Key.Z, null), (Key.X, null), (Key.C, null), (Key.V, null), (Key.B, null), (Key.N, null),
                    (Key.M, "미니맵"), (Key.Comma, null), (Key.Period, null), (Key.Slash, null) },
            new (Key, string)[] { (Key.LeftCtrl, "공격"), (Key.LeftAlt, "점프"), (Key.Space, "점프") },
        };

        static readonly Key[][] Side =
        {
            new[] { Key.Insert, Key.Home, Key.PageUp },
            new[] { Key.Delete, Key.End, Key.PageDown },
        };

        static GUIStyle _title, _cap, _use, _count, _help, _button;
        static string _drag;

        /// <summary>끌고 있는 동작. 없으면 null.</summary>
        public static string Dragging => _drag;

        public static Rect PanelRect(float screenWidth) => new Rect((screenWidth - Width) / 2f, Top, Width, Height);

        /// <summary>창 안에서 key 가 그려지는 자리. 없는 키면 빈 Rect.</summary>
        public static Rect KeyRect(Rect panel, Key key)
        {
            float y = panel.y + 56f;
            for (int r = 0; r < Rows.Length; r++, y += Cap + Gap)
            {
                float x = panel.x + 20f + r * 18f;
                foreach (var (k, _) in Rows[r])
                {
                    float w = k == Key.LeftShift || k == Key.LeftCtrl || k == Key.LeftAlt ? 92f : k == Key.Space ? 300f : Cap;
                    if (k == key) return new Rect(x, y, w, Cap);
                    x += w + Gap;
                }
            }
            for (int r = 0; r < Side.Length; r++)
                for (int c = 0; c < Side[r].Length; c++)
                    if (Side[r][c] == key)
                        return new Rect(panel.xMax - 20f - (3 - c) * (Cap + Gap), panel.y + 56f + r * (Cap + Gap), Cap, Cap);
            return default;
        }

        /// <summary>아래 목록의 index 번째 칸. 윗줄은 스킬, 아랫줄부터는 물약이다.</summary>
        public static Rect ItemRect(Rect panel, int index, bool potion)
        {
            const int perRow = 15;
            float y = panel.y + 400f + (potion ? Cap + Gap : 0f) + (potion ? index / perRow : 0) * (Cap + Gap);
            return new Rect(panel.x + 20f + (potion ? index % perRow : index) * (Cap + Gap), y, Cap, Cap);
        }

        /// <summary>창을 그린다. 닫기를 누르면 false.</summary>
        public static bool Draw(PlayerStats p, float screenWidth)
        {
            EnsureStyles();
            var panel = PanelRect(screenWidth);
            var e = Event.current;
            Fill(panel, new Color(0.54f, 0.62f, 0.72f));
            Fill(new Rect(panel.x + 6, panel.y + 6, panel.width - 12, 40), Color.white);
            GUI.Label(new Rect(panel.x + 18, panel.y + 6, 300, 40), "KEYBOARD SETTING", _title);
            GUI.Label(new Rect(panel.x + 320, panel.y + 6, panel.width - 340, 40), "아래 스킬·물약을 끌어다 키에 놓습니다. 키 밖에 놓으면 빠집니다.", _help);

            foreach (var row in Rows)
                foreach (var (key, use) in row) DrawKey(panel, p, key, use);
            foreach (var row in Side)
                foreach (var key in row) DrawKey(panel, p, key, null);

            Fill(new Rect(panel.x + 6, panel.y + 392f, panel.width - 12, panel.height - 398f), new Color(0.9f, 0.91f, 0.93f));
            for (int i = 0; i < p.Skills.Count; i++) DrawSource(ItemRect(panel, i, false), p, KeyBindings.Skill(i));
            for (int i = 0; i < p.Potions.Count && i < 15; i++) DrawSource(ItemRect(panel, i, true), p, KeyBindings.Potion(p.Potions[i].data.id));

            bool open = true;
            if (GUI.Button(new Rect(panel.xMax - 240, panel.y + 214, 104, 36), "기본값", _button)) KeyBindings.ResetToDefault();
            if (GUI.Button(new Rect(panel.xMax - 128, panel.y + 214, 104, 36), "닫기", _button)) open = false;

            if (_drag != null)
            {
                if (e.type == EventType.MouseUp) { Drop(panel, e.mousePosition); e.Use(); }
                else if (e.type == EventType.Repaint)
                    DrawAction(new Rect(e.mousePosition.x - Cap / 2f, e.mousePosition.y - Cap / 2f, Cap, Cap), p, _drag);
            }
            if (!open) _drag = null;
            return open;
        }

        /// <summary>action 을 끌기 시작한다. 입력과 분리해 테스트할 수 있다.</summary>
        public static void Pick(string action) => _drag = action;

        /// <summary>창 좌표 at 에 끌던 것을 놓는다.</summary>
        public static void Drop(Rect panel, Vector2 at)
        {
            if (_drag == null) return;
            var from = KeyBindings.KeyOf(_drag);
            bool placed = false;
            foreach (var key in KeyBindings.Bindable)
                if (KeyRect(panel, key).Contains(at)) { placed = KeyBindings.Set(key, _drag); break; }
            // 키에 있던 것을 창의 빈 곳이나 밖에 놓으면 뺀다.
            if (!placed && from != Key.None) KeyBindings.Clear(from);
            _drag = null;
        }

        static void DrawKey(Rect panel, PlayerStats p, Key key, string use)
        {
            var r = KeyRect(panel, key);
            bool can = use == null;
            string action = can ? KeyBindings.Get(key) : null;
            Fill(r, !can ? new Color(0.72f, 0.5f, 0.56f) : r.Contains(Event.current.mousePosition) && _drag != null ? new Color(1f, 0.88f, 0.45f) : Color.white);
            if (action != null) DrawAction(new Rect(r.x + (r.width - 44f) / 2f, r.y + 17f, 44f, 44f), p, action);
            string label = key == Key.LeftCtrl ? "Ctrl" : key == Key.LeftAlt ? "Alt" : KeyBindings.Label(key);
            GUI.Label(new Rect(r.x + 4, r.y + 1, r.width - 4, 18), label, _cap);
            if (!can) GUI.Label(new Rect(r.x, r.y + 24, r.width, 30), use, _use);
            var e = Event.current;
            if (action != null && e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { Pick(action); e.Use(); }
        }

        static void DrawSource(Rect r, PlayerStats p, string action)
        {
            Fill(r, Color.white);
            DrawAction(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), p, action);
            var key = KeyBindings.KeyOf(action);
            if (key != Key.None) GUI.Label(new Rect(r.x + 4, r.y + 1, r.width - 4, 18), KeyBindings.Label(key), _cap);
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition)) { Pick(action); e.Use(); }
        }

        /// <summary>동작의 아이콘. 지금 캐릭터에 없는 스킬 슬롯은 그리지 않고, 다 마신 물약은 0 으로 보인다.</summary>
        static void DrawAction(Rect r, PlayerStats p, string action)
        {
            var old = GUI.color;
            int slot = KeyBindings.SkillSlot(action);
            if (slot >= 0 && slot < p.Skills.Count)
            {
                var icon = SkillWindow.Icon(p.Skills[slot].id);
                if (p.Level < p.Skills[slot].unlockLevel) GUI.color = new Color(0.45f, 0.45f, 0.45f, 0.8f);
                if (icon != null) GUI.DrawTexture(r, icon);
                GUI.color = old;
                return;
            }
            var id = KeyBindings.PotionId(action);
            var data = id == null ? null : p.Items.FindPotion(id);
            if (data == null) return;
            int count = p.PotionCount(id);
            var picture = ItemUi.Icon(data.icon);
            if (count == 0) GUI.color = new Color(1f, 1f, 1f, 0.35f);
            if (picture != null) GUI.DrawTexture(r, picture, ScaleMode.ScaleToFit);
            GUI.color = old;
            GUI.Label(new Rect(r.x, r.yMax - 18, r.width, 18), count.ToString(), _count);
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = Style(20, TextAnchor.MiddleLeft);
            _help = Style(16, TextAnchor.MiddleRight);
            _cap = Style(13, TextAnchor.UpperLeft);
            _use = Style(14, TextAnchor.MiddleCenter);
            _count = Style(14, TextAnchor.LowerRight);
            _button = new GUIStyle(GUI.skin.button) { fontSize = 17 };
        }

        static GUIStyle Style(int size, TextAnchor anchor)
        {
            var st = UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, wordWrap = false, padding = new RectOffset(0, 0, 0, 0) });
            st.normal.textColor = st.hover.textColor = new Color(0.12f, 0.12f, 0.12f);
            return st;
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
