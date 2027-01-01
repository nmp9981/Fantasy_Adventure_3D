using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;
using Fantasy.Player;

namespace Fantasy.UI
{
    /// <summary>
    /// 아이템·스킬 툴팁. 남색 상자 위에 가운데 정렬한 이름, 왼쪽 그림, 오른쪽 설명을 둔다.
    /// 스킬은 그 아래에 흰 선을 긋고 레벨별 수치를 가운데에 적는다.
    /// </summary>
    public class Tooltip
    {
        public string Title;
        public Texture2D Icon;
        public string Body;
        /// <summary>선 아래에 적을 줄. 아이템은 null.</summary>
        public string[] Levels;
        /// <summary>장비의 착용 조건. 채우지 못한 줄은 빨갛게 쓴다. 장비가 아니면 null.</summary>
        public (string text, bool met)[] Reqs;
        /// <summary>장비의 분류와 능력치 줄.</summary>
        public string[] Options;

        const float GearW = 300f, ReqH = 21f, OptionH = 25f;
        /// <summary>바탕의 불투명도.</summary>
        public const float BackAlpha = 0.76f;

        public const float Width = 380f;
        const float TitleH = 46f, IconSize = 84f, BodyX = 122f, LineH = 25f, Pad = 14f;

        static GUIStyle _title, _body, _level, _req, _unmet;

        /// <summary>장비: 착용 조건을 그림 옆에, 분류와 능력치를 아래 가운데에 적는다.</summary>
        public static Tooltip Of(ItemData item, PlayerStats p)
        {
            var reqs = new (string text, bool met)[]
            {
                ($"Req Lv : {item.reqLevel}", p.Level >= item.reqLevel),
                ($"Req STR : {item.reqStr}", p.Stats.str >= item.reqStr),
                ($"Req DEX : {item.reqDex}", p.Stats.dex >= item.reqDex),
                ($"Req INT : {item.reqInt}", p.Stats.intel >= item.reqInt),
                ($"Req LUK : {item.reqLuk}", p.Stats.luk >= item.reqLuk),
            };
            var lines = new List<string> { $"장비 분류 : {item.category}" };
            void Add(string label, int v) { if (v != 0) lines.Add($"{label} : +{v}"); }
            Add("MaxHP", item.hp); Add("MaxMP", item.mp);
            Add("STR", item.str); Add("DEX", item.dex); Add("INT", item.intel); Add("LUK", item.luk);
            Add("공격력", item.attack); Add("마력", item.magicAttack); Add("물리방어력", item.defense); Add("마법방어력", item.magicDefense);
            Add("명중률", item.accuracy); Add("회피율", item.evasion); Add("이동속도", item.speed); Add("점프력", item.jump);
            if (ScrollDatabase.Values.MaxUpgrades(item.slot) > 0) lines.Add($"업그레이드 가능 횟수 : {p.UpgradesLeft(item)}");
            if (item.slot == "STAR") lines.Add(p.Star == item ? "(사용 중)" : "가장 센 표창이 자동으로 쓰인다");
            return new Tooltip { Title = NameOf(item), Icon = ItemUi.Icon(item.icon), Reqs = reqs, Options = lines.ToArray() };
        }

        public static Tooltip Of(ScrollData scroll)
        {
            var body = $"성공률 {scroll.rate}%";
            foreach (var (stat, value) in scroll.Bonuses()) body += $"\n{stat} +{value}";
            body += "\n더블클릭하면 바를 장비를 고른다.";
            return new Tooltip { Title = scroll.name, Icon = ItemUi.Icon(scroll.icon), Body = body };
        }

        /// <summary>장비 이름. 주문서가 성공한 장비는 그 횟수를 붙인다.</summary>
        public static string NameOf(ItemData item) => item.successes > 0 ? $"{item.name} (+{item.successes})" : item.name;

        public static Tooltip Of(PotionData potion)
        {
            var body = "";
            if (potion.hp > 0) body = $"HP를 {potion.hp} 회복시킨다.";
            if (potion.hpPercent > 0) body = $"HP를 최대치의 {potion.hpPercent}% 회복시킨다.";
            if (potion.mp > 0) body += (body.Length > 0 ? "\n" : "") + $"MP를 {potion.mp} 회복시킨다.";
            void Line(string text) => body += (body.Length > 0 ? "\n" : "") + text;
            if (potion.mpPercent > 0) Line($"MP를 최대치의 {potion.mpPercent}% 회복시킨다.");
            foreach (var (stat, value) in potion.Buffs()) Line($"{potion.seconds / 60f:0.#}분 동안 {stat} +{value}{(stat == "이동속도" ? "%" : "")}");
            if (potion.returnTown) Line("가장 가까운 마을로 돌아간다.");
            return new Tooltip { Title = potion.name, Icon = ItemUi.Icon(potion.icon), Body = body };
        }

        public static Tooltip Of(EtcData etc) => new Tooltip
        {
            Title = etc.name, Icon = ItemUi.Icon(etc.icon), Body = "몬스터에게서 얻은 전리품. 상점에 팔 수 있다."
        };

        /// <summary>상점이 파는 물건(물약 또는 장비)의 툴팁.</summary>
        public static Tooltip Of(PlayerStats p, string id)
        {
            var items = p.Items;
            var potion = items.FindPotion(id);
            if (potion != null) return Of(potion);
            var scroll = ScrollDatabase.Values.Find(id);
            if (scroll != null) return Of(scroll);
            var item = items.Find(id);
            return item != null ? Of(item, p) : null;
        }

        /// <summary>슬롯 i 의 스킬. 해금 뒤 상한 전이면 지금 레벨과 다음 레벨의 수치를 함께 적는다.</summary>
        public static Tooltip OfSkill(PlayerStats p, int i)
        {
            var sk = p.Skills[i];
            int level = p.SkillLevel(i);
            int max = p.SkillMaxLevel(i);
            string Line(int lv) => sk.HasTable ? sk.Describe(Mathf.Max(1, lv)) : $"{(sk.hpCost > 0 ? $"HP -{sk.hpCost}, " : "")}MP -{sk.mpCost}, {sk.Effect(sk.power * (1f + p.Db.skillPowerPerLevel * Mathf.Max(0, lv - 1)))}";

            string[] levels;
            if (p.Level < sk.unlockLevel) levels = new[] { $"[레벨 {sk.unlockLevel}에 해금]", Line(level) };
            else if (level == 0) levels = new[] { "[레벨 0 -> 1]", Line(1) };
            else if (level >= max) levels = new[] { $"[레벨 {level}]", Line(level) };
            else levels = new[] { $"[레벨 {level} -> {level + 1}]", Line(level), Line(level + 1) };

            var need = p.Skills.Find(k => k.id == sk.requires);
            string requirement = need != null ? $"\n선행 스킬: {need.name} 레벨 {sk.requiresLevel} 이상." : "";

            return new Tooltip
            {
                Title = sk.name, Icon = SkillWindow.Icon(sk.id),
                Body = sk.Passive ? $"{sk.desc}\n패시브 스킬.{requirement}" : $"{sk.desc}\n재사용 대기 시간 {sk.cooldown:0.#}초.{requirement}", Levels = levels
            };
        }

        /// <summary>마우스 옆에 그린다. 화면(width × height) 밖으로 나가면 반대쪽으로 옮긴다.</summary>
        public void Draw(Vector2 at, float width, float height)
        {
            EnsureStyles();
            if (Reqs != null) { DrawGear(at, width, height); return; }
            float bodyW = Width - BodyX - Pad;
            var text = Wrap(Body, bodyW);
            float middle = Mathf.Max(IconSize, _body.CalcHeight(new GUIContent(text), bodyW));
            float h = TitleH + middle + Pad + (Levels == null ? 0f : Pad + 2f + Levels.Length * LineH + 6f);

            var (x, y) = Place(at, Width, h, width, height);
            Fill(new Rect(x, y, Width, h), Back);
            GUI.Label(new Rect(x, y + 4f, Width, TitleH - 4f), Title, _title);

            var box = new Rect(x + 22f, y + TitleH, IconSize, IconSize);
            if (Levels != null) Fill(box, new Color(0.86f, 0.87f, 0.9f, 1f));
            // 그림은 비율을 지켜 칸 안에 맞춘다.
            if (Icon != null) GUI.DrawTexture(new Rect(box.x + 6f, box.y + 6f, box.width - 12f, box.height - 12f), Icon, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(x + BodyX, y + TitleH, bodyW, middle), text, _body);
            if (Levels == null) return;

            float line = y + TitleH + middle + Pad;
            Fill(new Rect(x + 24f, line, Width - 48f, 3f), Color.white);
            for (int i = 0; i < Levels.Length; i++)
                GUI.Label(new Rect(x, line + 10f + i * LineH, Width, LineH), Levels[i], _level);
        }

        static Color Back => new Color(0.09f, 0.14f, 0.31f, BackAlpha);

        static (float x, float y) Place(Vector2 at, float w, float h, float width, float height)
        {
            float x = at.x + 16f;
            if (x + w > width) x = at.x - w - 12f;
            return (Mathf.Max(0f, x), Mathf.Max(0f, Mathf.Min(at.y + 16f, height - h)));
        }

        void DrawGear(Vector2 at, float width, float height)
        {
            float top = Mathf.Max(IconSize, Reqs.Length * ReqH);
            float h = TitleH + top + Pad + Options.Length * OptionH + Pad;
            var (x, y) = Place(at, GearW, h, width, height);
            Fill(new Rect(x, y, GearW, h), Back);
            GUI.Label(new Rect(x, y + 4f, GearW, TitleH - 4f), Title, _title);
            if (Icon != null) GUI.DrawTexture(new Rect(x + 26f, y + TitleH + 8f, IconSize - 16f, IconSize - 16f), Icon, ScaleMode.ScaleToFit);
            for (int i = 0; i < Reqs.Length; i++)
                GUI.Label(new Rect(x + 130f, y + TitleH + i * ReqH, GearW - 140f, ReqH), Reqs[i].text, Reqs[i].met ? _req : _unmet);
            for (int i = 0; i < Options.Length; i++)
                GUI.Label(new Rect(x, y + TitleH + top + Pad + i * OptionH, GearW, OptionH), Options[i], _level);
        }

        /// <summary>한글은 낱말 중간에서 줄이 바뀌므로, 띄어쓰기 자리에서 미리 줄을 나눈다.</summary>
        static string Wrap(string text, float width)
        {
            var result = new System.Text.StringBuilder();
            foreach (var paragraph in text.Split('\n'))
            {
                if (result.Length > 0) result.Append('\n');
                var line = "";
                foreach (var word in paragraph.Split(' '))
                {
                    var next = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && _body.CalcSize(new GUIContent(next)).x > width)
                    {
                        result.Append(line).Append('\n');
                        next = word;
                    }
                    line = next;
                }
                result.Append(line);
            }
            return result.ToString();
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = Style(23, TextAnchor.MiddleCenter, false);
            _body = Style(17, TextAnchor.UpperLeft, true);
            _level = Style(18, TextAnchor.MiddleCenter, false);
            _req = Style(16, TextAnchor.MiddleLeft, false);
            _unmet = Style(16, TextAnchor.MiddleLeft, false);
            _unmet.normal.textColor = _unmet.hover.textColor = new Color(1f, 0.22f, 0.22f);
        }

        static GUIStyle Style(int size, TextAnchor anchor, bool wrap)
        {
            var st = UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, wordWrap = wrap, padding = new RectOffset(0, 0, 0, 0) });
            st.normal.textColor = st.hover.textColor = Color.white;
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
