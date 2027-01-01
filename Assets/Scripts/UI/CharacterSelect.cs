using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;
using Fantasy.Player;

namespace Fantasy.UI
{
    /// <summary>
    /// 캐릭터 선택 화면. 가운데의 아바타를 눌러 고르고, 선택·삭제·새 캐릭터 단추를 쓴다.
    /// 그림은 charsel_bg(배경), charsel_frame(틀)이고 글자와 아바타는 그 위에 그린다.
    /// </summary>
    public class CharacterSelect
    {
        public enum Dialog { None, Create, Delete }

        // 틀 그림의 좌표(394 × 292)를 화면에 K 배로 옮긴다.
        const float K = 2.7f, FrameW = 394f, FrameH = 292f;
        const float SlotW = 60f;

        readonly PlayerStats _player;
        List<PlayerSave> _list;
        GameObject _studio;
        readonly List<RenderTexture> _avatars = new List<RenderTexture>();
        readonly List<RenderTexture> _mascots = new List<RenderTexture>();
        string _name = "";
        Rect _frame;
        GUIStyle _style;

        /// <summary>고른 캐릭터의 자리. 캐릭터가 없으면 -1.</summary>
        public int Selected { get; private set; } = -1;
        public Dialog Asking { get; private set; }
        public int Count => _list.Count;

        public CharacterSelect(PlayerStats player)
        {
            _player = player;
            _list = SaveSystem.LoadAll();
            // 방금 하던 캐릭터가 있으면 그 캐릭터를 골라 둔다.
            Selected = _list.Count == 0 ? -1 : Mathf.Clamp(SaveSystem.Current, 0, _list.Count - 1);
        }

        public void Select(int index)
        {
            if (index >= 0 && index < _list.Count) Selected = index;
        }

        /// <summary>고른 캐릭터로 게임을 시작한다.</summary>
        public bool Enter() => Selected >= 0 && _player.LoadCharacter(Selected);

        /// <summary>새 캐릭터 이름을 묻는다. 자리가 모두 찼으면 false.</summary>
        public bool AskCreate()
        {
            if (_list.Count >= SaveSystem.MaxCharacters) return false;
            Asking = Dialog.Create; _name = "";
            return true;
        }

        public bool AskDelete()
        {
            if (Selected < 0) return false;
            Asking = Dialog.Delete;
            return true;
        }

        public void Cancel() => Asking = Dialog.None;

        /// <summary>새 캐릭터를 만들어 저장하고 게임을 시작한다.</summary>
        public void Create(string name)
        {
            _player.CreateCharacter(name);
            _player.Save();
            Asking = Dialog.None;
        }

        /// <summary>묻고 있던 캐릭터를 지운다.</summary>
        public void Delete()
        {
            if (Asking != Dialog.Delete || !SaveSystem.Delete(Selected)) return;
            Asking = Dialog.None;
            _list = SaveSystem.LoadAll();
            Selected = Mathf.Min(Selected, _list.Count - 1);
            Close();                                        // 아바타를 다시 만든다
        }

        /// <summary>저장 데이터의 직업 이름.</summary>
        public static string JobName(ClassDatabase db, PlayerSave s)
        {
            var c = db.Find(s.classId);
            if (c == null) return "?";
            var job = c.jobs?.Find(j => j.id == s.jobId);
            return job != null ? job.name : c.name;
        }

        /// <summary>장비와 스킬을 뺀 순수 능력치: 직업의 시작값 + 능력치 창에서 나눠 준 포인트.</summary>
        public static StatBlock PureStats(ClassDatabase db, PlayerSave s)
        {
            var c = db.Find(s.classId);
            var stats = c != null ? c.Base() : new StatBlock();
            stats.str += s.apStr; stats.dex += s.apDex; stats.intel += s.apInt; stats.luk += s.apLuk;
            return stats;
        }

        /// <summary>만든 아바타와 그림을 버린다.</summary>
        public void Close()
        {
            foreach (var t in _avatars) Release(t);
            foreach (var t in _mascots) Release(t);
            _avatars.Clear(); _mascots.Clear();
            if (_studio != null) Object.Destroy(_studio);
            _studio = null;
        }

        static void Release(RenderTexture t)
        {
            if (t == null) return;
            t.Release(); Object.Destroy(t);
        }

        void Build()
        {
            if (_studio != null) return;
            _studio = new GameObject("CharacterSelectStudio");
            for (int i = 0; i < _list.Count; i++) _avatars.Add(Avatar(_list[i], i));

            // 머리글의 세 인물(이 게임의 모습으로 만든 안내 캐릭터): 안경, 안대와 고글, 옅은 갈색 머리.
            var looks = new (string outfit, string hair, string[] worn)[]
            {
                ("#e8ecf2", "#c9ced8", new[] { "clothes_leather" }),
                ("#3b3a46", "#3a3038", new[] { "clothes_leather" }),
                ("#f2e3c4", "#d9a066", new string[0]),
            };
            for (int i = 0; i < looks.Length; i++)
            {
                var who = Person("Mascot" + i, new Vector3(i * 12f, -640f, 0f), Fantasy.Combat.Fx.Parse(looks[i].outfit), null,
                    new List<string>(looks[i].worn).ConvertAll(id => _player.Items.Find(id)));
                Dress(who.transform, i, Fantasy.Combat.Fx.Parse(looks[i].hair));
                _mascots.Add(Portrait.Shoot(_studio.transform, who.transform, 240, 270));
            }
        }

        // 안내 캐릭터의 머리색을 바꾸고 소품을 씌운다.
        static void Dress(Transform who, int kind, Color hair)
        {
            var block = new MaterialPropertyBlock();
            Transform head = null;
            Material material = null;
            foreach (var r in who.GetComponentsInChildren<Renderer>())
            {
                string n = r.name;
                if (n == "Tuft") { head = r.transform.parent; material = r.sharedMaterial; }
                if (!(n.StartsWith("Hair") || n.StartsWith("SideLock") || n.StartsWith("Brow") || n == "Bang" || n == "Tuft")) continue;
                block.SetColor("_BaseColor", n.StartsWith("HairShine") ? Color.Lerp(hair, Color.white, 0.45f) : hair);
                r.SetPropertyBlock(block);
            }
            if (head == null) return;

            void Add(PrimitiveType type, Vector3 at, Vector3 size, string color, float tilt = 0f)
            {
                var go = GameObject.CreatePrimitive(type);
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(head, false);
                go.transform.localPosition = at;
                go.transform.localScale = size;
                go.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                block.SetColor("_BaseColor", Fantasy.Combat.Fx.Parse(color));
                r.SetPropertyBlock(block);
            }

            if (kind == 0)          // 안경: 눈을 두르는 네모 테
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * 0.19f;
                    Add(PrimitiveType.Cube, new Vector3(x, 0.08f, 0.5f), new Vector3(0.27f, 0.03f, 0.03f), "#3a3f4c");
                    Add(PrimitiveType.Cube, new Vector3(x, -0.18f, 0.5f), new Vector3(0.27f, 0.03f, 0.03f), "#3a3f4c");
                    Add(PrimitiveType.Cube, new Vector3(x - 0.135f, -0.05f, 0.5f), new Vector3(0.03f, 0.29f, 0.03f), "#3a3f4c");
                    Add(PrimitiveType.Cube, new Vector3(x + 0.135f, -0.05f, 0.5f), new Vector3(0.03f, 0.29f, 0.03f), "#3a3f4c");
                }
                Add(PrimitiveType.Cube, new Vector3(0f, 0f, 0.5f), new Vector3(0.1f, 0.03f, 0.03f), "#3a3f4c");
            }
            else if (kind == 1)     // 이마의 고글과 한쪽 안대
            {
                Add(PrimitiveType.Cube, new Vector3(0f, 0.3f, 0.47f), new Vector3(0.9f, 0.08f, 0.08f), "#6b4a30");
                foreach (int side in new[] { -1, 1 })
                {
                    Add(PrimitiveType.Sphere, new Vector3(side * 0.19f, 0.31f, 0.52f), new Vector3(0.3f, 0.24f, 0.1f), "#9aa2ac");
                    Add(PrimitiveType.Sphere, new Vector3(side * 0.19f, 0.31f, 0.57f), new Vector3(0.2f, 0.15f, 0.06f), "#7fd0e8");
                }
                Add(PrimitiveType.Sphere, new Vector3(-0.19f, -0.05f, 0.47f), new Vector3(0.27f, 0.27f, 0.1f), "#201c22");
                Add(PrimitiveType.Cube, new Vector3(-0.05f, 0.08f, 0.47f), new Vector3(0.7f, 0.035f, 0.04f), "#201c22", 24f);
            }
            else                    // 삐친 옆머리와 머리핀
            {
                foreach (int side in new[] { -1, 1 })
                    Add(PrimitiveType.Sphere, new Vector3(side * 0.56f, 0.22f, 0f), new Vector3(0.36f, 0.16f, 0.22f), "#d9a066", side * 35f);
                Add(PrimitiveType.Sphere, new Vector3(0.36f, 0.3f, 0.42f), new Vector3(0.17f, 0.17f, 0.08f), "#e0545c");
            }
        }

        RenderTexture Avatar(PlayerSave s, int index)
        {
            var job = _player.Db.Find(s.classId) ?? _player.Db.Find(_player.Db.startClass);
            var worn = new List<ItemData>();
            foreach (var id in s.equipped ?? new string[0]) worn.Add(_player.Items.Find(id));
            var weapon = worn.Find(i => i != null && i.slot == "WEAPON");
            var who = Person("Avatar" + index, new Vector3(index * 12f, -600f, 0f), Fantasy.Combat.Fx.Parse(job.attack.fxColor), weapon, worn);
            return Portrait.Shoot(_studio.transform, who.transform, 240, 270);
        }

        GameObject Person(string name, Vector3 at, Color outfit, ItemData weapon, List<ItemData> worn)
        {
            var who = new GameObject(name);
            who.transform.SetParent(_studio.transform, false);
            who.transform.position = at;
            var model = who.AddComponent<HumanoidModel>();
            model.Apply(outfit);
            if (weapon != null) model.Equip(weapon.weaponKind, weapon);
            model.Wear(slot => worn.Find(i => i != null && i.slot == slot));
            return who;
        }

        Rect At(float x, float y, float w, float h) => new Rect(_frame.x + x * K, _frame.y + y * K, w * K, h * K);

        void Label(Rect r, string text, float size, string color, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = true)
        {
            _style.font = bold ? UiFont.Bold : UiFont.Regular;
            _style.fontSize = Mathf.RoundToInt(size * K);
            _style.alignment = anchor;
            ColorUtility.TryParseHtmlString(color, out var c);
            _style.normal.textColor = _style.hover.textColor = c;
            GUI.Label(r, text, _style);
        }

        static void Fill(Rect r, string color)
        {
            var old = GUI.color;
            ColorUtility.TryParseHtmlString(color, out var c);
            GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old;
        }

        static void Picture(Rect r, string name)
        {
            var t = ItemUi.Icon(name);
            if (t == null) return;
            t.filterMode = FilterMode.Bilinear;
            GUI.DrawTexture(r, t, ScaleMode.StretchToFill);
        }

        /// <summary>화면 전체에 그린다(높이 1024 기준 좌표).</summary>
        public void Draw(float screenWidth)
        {
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { wordWrap = false, padding = new RectOffset(0, 0, 0, 0), clipping = TextClipping.Overflow };
            Build();
            float cover = Mathf.Max(screenWidth, 1024f * 16f / 9f);
            Picture(new Rect((screenWidth - cover) / 2f, 0f, cover, cover * 9f / 16f), "charsel_bg");

            _frame = new Rect(Mathf.Round((screenWidth - FrameW * K) / 2f), Mathf.Round((1024f - FrameH * K) / 2f), FrameW * K, FrameH * K);
            Picture(_frame, "charsel_frame");
            for (int i = 0; i < _mascots.Count; i++)   // 상반신만 겹쳐 세운다
                GUI.DrawTextureWithTexCoords(At(186 + (i == 0 ? 0 : i == 1 ? 55 : 112), i == 1 ? 14 : 20, 92, i == 1 ? 72 : 66),
                    _mascots[i], new Rect(0f, i == 1 ? 0.30f : 0.36f, 1f, i == 1 ? 0.70f : 0.64f));
            Fill(At(8, 86, 378, 1.4f), "#8f9aa6");

            Label(At(10, 40, 160, 10), "FANTASY ADVENTURE", 7.2f, "#30343c");
            Label(At(8, 54, 120, 28), "Character", 23f, "#1d6f9e");
            Label(At(118, 54, 90, 28), "Select", 23f, "#6d7682", bold: false);

            bool open = Asking == Dialog.None;
            DrawAvatars(open);
            DrawInfo();
            DrawButtons(open);
            if (Asking == Dialog.Create) DrawCreate(screenWidth);
            else if (Asking == Dialog.Delete) DrawDelete(screenWidth);
        }

        void DrawAvatars(bool open)
        {
            if (_list.Count == 0) Label(At(10, 100, 374, 106), "새 캐릭터를 만들어 주세요", 12f, "#24422a", TextAnchor.MiddleCenter);
            float start = (FrameW - _list.Count * SlotW) / 2f;
            for (int i = 0; i < _list.Count; i++)
            {
                float x = start + i * SlotW;
                bool on = i == Selected;
                if (on) Picture(At(x + 2, 170, 56, 20), "charsel_glow");
                GUI.DrawTexture(At(x + 5, 122, 50, 56), _avatars[i]);
                var tag = At(x + 2, 180, 56, 12);
                Fill(tag, on ? "#ffd84a" : "#e8ecf2");
                Fill(new Rect(tag.x + 3, tag.y + 3, tag.width - 6, tag.height - 6), "#3b3f49");
                Label(tag, _list[i].name, _list[i].name.Length > 7 ? 5f : 6.4f, on ? "#ffe680" : "#ffffff", TextAnchor.MiddleCenter);
                var hit = At(x + 2, 122, 56, 70);
                var e = Event.current;
                if (open && e.type == EventType.MouseDown && e.button == 0 && hit.Contains(e.mousePosition))
                {
                    Select(i);
                    if (e.clickCount == 2) Enter();
                    e.Use();
                }
            }
        }

        void DrawInfo()
        {
            var s = Selected >= 0 ? _list[Selected] : null;
            Label(At(13, 220, 52, 13), "캐릭터이름:", 7f, "#ffffff");
            Label(At(72, 220, 134, 13), s?.name ?? "", 7.4f, "#1c2a3c");
            Label(At(13, 237, 22, 13), "직업:", 7f, "#ffffff");
            Label(At(40, 237, 66, 13), s != null ? JobName(_player.Db, s) : "", 7.4f, "#1c2a3c");
            Label(At(114, 237, 26, 13), "레벨:", 7f, "#ffffff");
            Label(At(144, 237, 60, 13), s != null ? s.level.ToString() : "", 7.4f, "#1c2a3c");

            var stats = s != null ? PureStats(_player.Db, s) : null;
            var names = new[] { "STR", "DEX", "INT", "LUK" };
            for (int i = 0; i < names.Length; i++)
            {
                float x = 11 + i * 50;
                Label(At(x, 254, 48, 12), names[i], 7.4f, "#ffffff", TextAnchor.MiddleCenter);
                string value = stats == null ? "" : (i == 0 ? stats.str : i == 1 ? stats.dex : i == 2 ? stats.intel : stats.luk).ToString();
                Label(At(x, 268, 48, 14), value, 7.6f, "#1c2a3c", TextAnchor.MiddleCenter);
            }
        }

        bool Button(float y, string korean, string english, bool enabled, bool open)
        {
            var r = At(234, y, 152, 22);
            var old = GUI.color;
            if (!enabled) GUI.color = new Color(1f, 1f, 1f, 0.5f);
            Picture(r, "charsel_button");
            Label(At(240, y, 70, 22), korean, 8.4f, "#ffffff");
            Fill(At(316, y + 5, 1, 12), "#cfe2ee");
            int cut = english.IndexOf(' ');
            Label(At(320, y + 4, 64, 7), english.Substring(0, cut), 5.6f, "#ffffff");
            Label(At(320, y + 11, 64, 7), english.Substring(cut + 1), 5.6f, "#bcd8ea");
            GUI.color = old;
            return enabled && open && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void DrawButtons(bool open)
        {
            if (Button(213, "캐릭터선택", "SELECT CHARACTER", Selected >= 0, open)) Enter();
            if (Button(239, "캐릭터삭제", "DELETE CHARACTER", Selected >= 0, open)) AskDelete();
            if (Button(265, "새 캐릭터", "CREATE CHARACTER", _list.Count < SaveSystem.MaxCharacters, open)) AskCreate();
        }

        Rect DialogBox(float screenWidth, string title)
        {
            Fill(new Rect(0f, 0f, screenWidth, 1024f), "#00000088");
            var box = new Rect(Mathf.Round(screenWidth / 2f - 270f), 360f, 540f, 250f);
            Fill(box, "#7d8894");
            Fill(new Rect(box.x + 4, box.y + 4, box.width - 8, box.height - 8), "#eef1f5");
            Fill(new Rect(box.x + 10, box.y + 10, box.width - 20, 58), "#5f82a8");
            Label(new Rect(box.x, box.y + 10, box.width, 58), title, 9.6f, "#ffffff", TextAnchor.MiddleCenter);
            return box;
        }

        bool DialogButton(Rect r, string text)
        {
            Picture(r, "charsel_button");
            Label(r, text, 8.4f, "#ffffff", TextAnchor.MiddleCenter);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void DrawCreate(float screenWidth)
        {
            var box = DialogBox(screenWidth, "새 캐릭터 (초보자 · 리스항구)");
            Label(new Rect(box.x + 40, box.y + 100, 80, 44), "이름", 8f, "#202830");
            var field = new GUIStyle(GUI.skin.textField) { fontSize = 24, alignment = TextAnchor.MiddleLeft };
            GUI.SetNextControlName("charName");
            _name = GUI.TextField(new Rect(box.x + 120, box.y + 100, 380, 44), _name, PlayerStats.MaxNameLength, field);
            GUI.FocusControl("charName");
            if (DialogButton(new Rect(box.x + 60, box.y + 172, 200, 56), "만들기")) Create(_name);
            if (DialogButton(new Rect(box.x + 280, box.y + 172, 200, 56), "취소")) Cancel();
        }

        void DrawDelete(float screenWidth)
        {
            var box = DialogBox(screenWidth, "캐릭터 삭제");
            var s = _list[Selected];
            Label(new Rect(box.x, box.y + 84, box.width, 34), $"'{s.name}' (Lv.{s.level} {JobName(_player.Db, s)})", 8.4f, "#202830", TextAnchor.MiddleCenter);
            Label(new Rect(box.x, box.y + 122, box.width, 30), "삭제하면 되돌릴 수 없습니다.", 7.4f, "#a02a2a", TextAnchor.MiddleCenter);
            if (DialogButton(new Rect(box.x + 60, box.y + 172, 200, 56), "삭제")) Delete();
            else if (DialogButton(new Rect(box.x + 280, box.y + 172, 200, 56), "취소")) Cancel();
        }
    }
}
