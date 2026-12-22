using UnityEngine;
using Fantasy.Combat;
using Fantasy.Player;

namespace Fantasy.UI
{
    /// <summary>S 키로 여닫는 능력치 창. 왼쪽은 캐릭터 정보와 4대 능력치, 오른쪽은 세부 능력치.</summary>
    public static class StatWindow
    {
        /// <summary>능력치 창에 보이는 이름과 값의 한 줄.</summary>
        public struct Row
        {
            public string Label, Value;
            public Row(string label, string value) { Label = label; Value = value; }
        }

        /// <summary>이동속도·점프력 100% 의 기준값.</summary>
        const float BaseMoveSpeed = 6f, BaseJumpHeight = 1.6f;

        /// <summary>이름, 직업, 레벨, 길드, HP, MP, 경험치, 인기도. 길드·인기도는 게임에 없어 고정값이다.</summary>
        public static Row[] InfoRows(PlayerStats p)
        {
            long need = p.Exp.NeedFor(p.Level);
            float exp = need <= 0 ? 1f : Mathf.Clamp01((float)p.CurExp / need);
            return new[]
            {
                new Row("이름", p.CharacterName), new Row("직업", p.Class.name), new Row("레벨", p.Level.ToString()),
                new Row("길드", "-"), new Row("HP", $"{p.Hp} / {p.MaxHp}"), new Row("MP", $"{p.Mp} / {p.MaxMp}"),
                new Row("경험치", $"{p.CurExp} ({exp * 100f:0.00}%)"), new Row("인기도", "0"),
            };
        }

        public static Row[] AbilityRows(PlayerStats p) => new[]
        {
            new Row("STR", p.Stats.str.ToString()), new Row("DEX", p.Stats.dex.ToString()),
            new Row("INT", p.Stats.intel.ToString()), new Row("LUK", p.Stats.luk.ToString()),
        };

        /// <summary>세부 능력치. 손재주는 아직 게임에 없어 0 이다.</summary>
        public static Row[] DetailRows(PlayerStats p)
        {
            var move = p.GetComponent<PlayerController>();
            float speed = move != null ? move.moveSpeed / BaseMoveSpeed : 1f;
            float jump = move != null ? move.jumpHeight / BaseJumpHeight : 1f;
            p.AttackRange(out int min, out int max);
            var rules = CombatRules.Values;
            return new[]
            {
                new Row("공격력", $"{min} ~ {max}"), new Row("물리방어력", p.Defense.ToString()), new Row("마력", (p.Stats.intel + p.EquipMagicAttack).ToString()),
                new Row("마법방어력", p.MagicDefense.ToString()), new Row("명중률", (p.Stats.dex * rules.accuracyPerDex + p.Stats.luk * rules.accuracyPerLuk)
                    .ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)),
                new Row("회피율", $"{rules.enemyMissChance * 100f:0}%"), new Row("손재주", "0"),
                new Row("이동속도", $"{speed * 100f:0}%"), new Row("점프력", $"{jump * 100f:0}%"),
            };
        }

        // ── 그리기 ──
        static readonly Color Frame = Hex("#8a9db8"), Panel = Hex("#ffffff"), Field = Hex("#e6e3d8"), Band = Hex("#9fb4c9");
        static readonly Color Pink = Hex("#cc4a80"), Green = Hex("#aec43a"), Blue = Hex("#4f84b5"), Ink = Hex("#202020");
        static GUIStyle _title, _label, _value, _point;

        const float LeftW = 320f, RightW = 310f, RowH = 34f;

        /// <summary>(x, y) 를 왼쪽 위로 두 창을 나란히 그린다. 두 창의 아랫변을 맞춘다.</summary>
        public static void Draw(PlayerStats p, float x, float y)
        {
            EnsureStyles();
            var info = InfoRows(p); var ability = AbilityRows(p); var detail = DetailRows(p);

            float infoH = info.Length * RowH + 12f, abilityH = ability.Length * RowH + 12f;
            const float titleH = 44f, bandH = 100f;
            float leftH = titleH + infoH + bandH + abilityH + 12f;

            Fill(new Rect(x, y, LeftW, leftH), Frame);
            var title = new Rect(x + 6, y + 6, LeftW - 12, titleH - 8);
            Fill(title, Panel);
            GUI.Label(new Rect(title.x + 12, title.y, title.width - 12, title.height), "CHARACTER STAT", _title);

            float top = y + titleH;
            Rows(new Rect(x + 6, top, LeftW - 12, infoH), info, Pink, 82f);

            top += infoH + 6;
            Fill(new Rect(x + 6, top, LeftW - 12, bandH - 12), Band);
            GUI.Label(new Rect(x + 18, top + 10, LeftW - 24, 26), "ABILITY POINT", _title);
            var box = new Rect(x + 18, top + 46, 80, 30);
            Fill(box, Panel);
            GUI.Label(box, p.AbilityPoints.ToString(), _point);
            if (AutoButton(AutoButtonRect(x, top), p.AbilityPoints > 0 && !p.Dead)) p.AutoAssign();

            top += bandH - 6;
            var area = new Rect(x + 6, top, LeftW - 12, abilityH);
            Rows(area, ability, Green, 82f);
            if (p.AbilityPoints > 0 && !p.Dead)
                for (int i = 0; i < ability.Length; i++)
                    if (GUI.Button(new Rect(area.xMax - 42, area.y + 8 + i * RowH, 30, RowH - 5), "+"))
                        p.AddStat(ability[i].Label);

            float rightH = detail.Length * RowH + 54f;
            var right = new Rect(x + LeftW + 8, y + leftH - rightH, RightW, rightH);
            Fill(right, Frame);
            Rows(new Rect(right.x + 6, right.y + 6, RightW - 12, detail.Length * RowH + 12f), detail, Blue, 112f);
            Fill(new Rect(right.x + 6, right.yMax - 34, RightW - 12, 28), Band);
        }

        /// <summary>자동배분 버튼 위치. 숫자 칸(80×30)의 가로 2배·세로 1.5배, 오른쪽 정렬.</summary>
        public static Rect AutoButtonRect(float windowX, float bandTop) =>
            new Rect(windowX + LeftW - 18f - 160f, bandTop + 38f, 160f, 45f);

        static bool AutoButton(Rect r, bool enabled)
        {
            Fill(r, Hex("#6f9a1e"));    // 테두리
            var inner = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
            bool hover = enabled && inner.Contains(Event.current.mousePosition);
            Fill(inner, !enabled ? Hex("#cbdca6") : hover ? Hex("#c4ee5c") : Hex("#a8dc3c"));
            GUI.Label(inner, "자동배분", _point);
            return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        static void Rows(Rect area, Row[] rows, Color tag, float tagW)
        {
            Fill(area, Panel);
            for (int i = 0; i < rows.Length; i++)
            {
                float y = area.y + 6 + i * RowH;
                var label = new Rect(area.x + 6, y + 2, tagW, RowH - 5);
                var value = new Rect(label.xMax + 4, y + 2, area.width - tagW - 16, RowH - 5);
                Fill(label, tag);
                Fill(value, Field);
                GUI.Label(new Rect(label.x + 8, label.y, label.width - 8, label.height), rows[i].Label, _label);
                GUI.Label(new Rect(value.x + 10, value.y, value.width - 10, value.height), rows[i].Value, _value);
            }
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = Style(18, TextAnchor.MiddleLeft, Ink);
            _label = Style(17, TextAnchor.MiddleLeft, Color.white);
            _value = Style(17, TextAnchor.MiddleLeft, Ink);
            _point = Style(19, TextAnchor.MiddleCenter, Ink);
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
