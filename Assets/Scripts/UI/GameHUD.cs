using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Fantasy.Player;
using Fantasy.World;

namespace Fantasy.UI
{
    /// <summary>캐릭터 선택 화면과 HP/MP/EXP 표시. S 능력치 창, F5 저장, F9 불러오기. (임시 OnGUI 구현)</summary>
    public class GameHUD : MonoBehaviour
    {
        public PlayerStats player;
        /// <summary>캐릭터 선택 화면. 게임 중에는 null.</summary>
        public CharacterSelect Select { get; private set; }

        /// <summary>하단 상태 바의 높이(기준 해상도 1024 기준).</summary>
        public const float BarHeight = 60f;
        string _msg; float _msgUntil;

        /// <summary>능력치 창이 열려 있는가.</summary>
        public bool StatOpen { get; private set; }
        /// <summary>스킬창이 열려 있는가.</summary>
        public bool SkillOpen { get; private set; }
        /// <summary>아이템창이 열려 있는가.</summary>
        public bool ItemOpen { get; private set; }
        /// <summary>장비창이 열려 있는가.</summary>
        public bool EquipOpen { get; private set; }
        /// <summary>미니맵이 켜져 있는가.</summary>
        public bool MiniMapOpen { get; private set; } = true;

        /// <summary>키 설정 창이 열려 있는가.</summary>
        public bool KeysOpen { get; private set; }

        /// <summary>소리 설정 창이 열려 있는가.</summary>
        public bool SoundOpen { get; private set; }

        /// <summary>월드맵 창이 열려 있는가.</summary>
        public bool WorldMapOpen { get; private set; }

        /// <summary>주문서를 바르는 창. 닫혀 있으면 null.</summary>
        public ScrollWindow Scroll { get; private set; }

        /// <summary>id 주문서를 바를 장비를 고르는 창을 연다.</summary>
        public void OpenScroll(string id)
        {
            if (Shop != null || Talk != null || player == null || !player.Ready || player.Dead || player.ScrollCount(id) <= 0) return;
            Scroll = new ScrollWindow(id);
        }

        /// <summary>열려 있는 상점 창. 닫혀 있으면 null.</summary>
        public ShopWindow Shop { get; private set; }

        /// <summary>퀘스트창이 열려 있는가.</summary>
        public bool QuestOpen { get; private set; }
        /// <summary>교관과의 대화창. 닫혀 있으면 null.</summary>
        public QuestDialog Talk { get; private set; }

        public void OpenTalk(QuestNpc npc)
        {
            if (Talk != null || Shop != null || npc == null || player == null || !player.Ready || player.Dead) return;
            Talk = npc.jobMaster ? new JobDialog(npc, player) : new QuestDialog(npc, player.Quests);
        }

        public void CloseTalk()
        {
            Talk?.Close();
            Talk = null;
        }

        /// <summary>상점을 연다. 다른 창은 상점을 닫을 때까지 가려 둔다.</summary>
        public void OpenShop(ShopNpc npc)
        {
            if (Shop != null || npc == null || player == null || !player.Ready || player.Dead) return;
            Shop = new ShopWindow(npc, player);
            FollowCamera.ZoomBlocked = true;
        }

        public void CloseShop()
        {
            Shop?.Close();
            Shop = null;
            FollowCamera.ZoomBlocked = false;
        }

        /// <summary>화면의 점(왼쪽 아래가 0)에 상점 주인이 있으면 상점을 연다.</summary>
        public bool ShopAt(Vector2 screenPoint)
        {
            var cam = Camera.main;
            if (cam == null) return false;
            var ray = cam.ScreenPointToRay(screenPoint);
            foreach (var npc in ShopNpc.All)
                if (npc.Hit(ray)) { OpenShop(npc); return Shop != null; }
            foreach (var npc in QuestNpc.All)
                if (npc.Hit(ray)) { OpenTalk(npc); return Talk != null; }
            return false;
        }

        // 전직관의 이름과 머리 위 표시가 그려진 자리(HUD 좌표).
        Rect _jobTag;

        /// <summary>화면의 점(왼쪽 아래가 0)에 전직관의 몸·이름·표시가 있으면 대화창을 연다. 한 번 클릭으로 연다.</summary>
        public bool JobMasterAt(Vector2 screenPoint)
        {
            var cam = Camera.main;
            if (cam == null) return false;
            float s = Screen.height / 1024f;
            var gui = new Vector2(screenPoint.x / s, (Screen.height - screenPoint.y) / s);
            var ray = cam.ScreenPointToRay(screenPoint);
            foreach (var npc in QuestNpc.All)
                if (npc.jobMaster && (npc.Hit(ray) || _jobTag.Contains(gui))) { OpenTalk(npc); return Talk != null; }
            return false;
        }

        void OnDisable() { Select?.Close(); Select = null; CloseShop(); CloseTalk(); KeyBindings.Blocked = false; }

        /// <summary>장면에 연결이 비어 있어도 플레이어를 스스로 찾는다.</summary>
        void EnsurePlayer()
        {
            if (player == null) player = FindFirstObjectByType<PlayerStats>();
        }

        void Update()
        {
            EnsurePlayer();
            var kb = Keyboard.current;
            if (kb == null || player == null) return;
            UpdateIme(kb);
            if (!player.Ready) return;
            // 상점·대화·키 설정 창이 떠 있으면 배치한 스킬·물약 키를 받지 않는다.
            KeyBindings.Blocked = LeaveAsking || Shop != null || Talk != null || KeysOpen || Scroll != null;
            if (Scroll != null && (kb.escapeKey.wasPressedThisFrame || player.Dead)) { Scroll = null; return; }
            if (KeysOpen && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame || player.Dead)) { KeysOpen = false; return; }
            if (kb.pKey.wasPressedThisFrame && !player.Dead && Shop == null && Talk == null) { KeysOpen = true; WorldMapOpen = false; }
            // 월드맵이 떠 있으면 Esc 는 월드맵만 닫는다. 쓰러지면 닫아 부활 창이 보이게 한다.
            if (WorldMapOpen && (kb.escapeKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || player.Dead)) { WorldMapOpen = false; return; }
            if (kb.wKey.wasPressedThisFrame && !player.Dead && Shop == null && Talk == null) WorldMapOpen = true;
            // 맵을 옮겨 상인이 사라졌거나, 쓰러졌거나, Esc 를 누르면 상점을 닫는다.
            // 확인창이 떠 있으면 Esc 는 확인창만 닫는다.
            if (Shop != null && (Shop.Npc == null || player.Dead)) CloseShop();
            else if (Shop != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (Shop.Asking != ShopWindow.Dialog.None) Shop.Cancel();
                else CloseShop();
            }
            if (Talk != null && (Talk.Npc == null || player.Dead || kb.escapeKey.wasPressedThisFrame)) CloseTalk();
            else if (QuestOpen && kb.escapeKey.wasPressedThisFrame) QuestOpen = false;
            if (kb.qKey.wasPressedThisFrame) QuestOpen = !QuestOpen;
            if (kb.sKey.wasPressedThisFrame) StatOpen = !StatOpen;
            if (kb.kKey.wasPressedThisFrame) SkillOpen = !SkillOpen;
            if (kb.iKey.wasPressedThisFrame) ItemOpen = !ItemOpen;
            if (kb.eKey.wasPressedThisFrame) EquipOpen = !EquipOpen;
            if (kb.mKey.wasPressedThisFrame) MiniMapOpen = !MiniMapOpen;
            if (kb.oKey.wasPressedThisFrame || (SoundOpen && kb.escapeKey.wasPressedThisFrame)) { SoundOpen = !SoundOpen; if (!SoundOpen) PlayerPrefs.Save(); }
            if (player.Refused != null && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame
                || kb.numpadEnterKey.wasPressedThisFrame)) player.DismissRefusal();
            if (LeaveAsking && kb.escapeKey.wasPressedThisFrame) CancelLeave();
            if (kb.f5Key.wasPressedThisFrame) { Toast(player.Save() ? "저장했습니다" : "저장할 캐릭터 자리가 없습니다"); }
            if (kb.f9Key.wasPressedThisFrame) Toast(player.LoadSaved() ? "불러왔습니다" : "저장 파일이 없습니다");
            if (player.Dead && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)) player.Respawn();
        }

        /// <summary>
        /// 이름을 입력하는 생성 화면에서만 IME(한글 조합)를 켠다. 새 Input System 은 켜 주지 않으면 한글이 입력되지 않는다.
        /// 게임 중에는 꺼서, 한/영 상태와 관계없이 조작 키가 동작하게 한다.
        /// </summary>
        void UpdateIme(Keyboard kb)
        {
            bool want = !player.Ready;
            if (_imeOn == want && _imeKeyboard == kb) return;
            _imeOn = want; _imeKeyboard = kb;
            kb.SetIMEEnabled(want);
        }
        bool _imeOn; Keyboard _imeKeyboard;

        /// <summary>한글 입력이 켜져 있는가.</summary>
        public bool ImeEnabled => _imeOn;

        /// <summary>캐릭터 선택창으로 갈지 묻는 중인가.</summary>
        public bool LeaveAsking { get; private set; }

        public void AskLeave() { if (player != null && player.Ready) LeaveAsking = true; }

        public void CancelLeave() => LeaveAsking = false;

        /// <summary>지금 캐릭터를 저장하고 장면을 다시 열어 캐릭터 선택창으로 간다. 저장하지 못하면 그대로 남는다.</summary>
        public bool LeaveToSelect()
        {
            LeaveAsking = false;
            if (!player.Save()) { Toast("저장할 캐릭터 자리가 없습니다"); return false; }
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return true;
        }

        /// <summary>하단 바의 빈칸 오른쪽에 두는 캐릭터 선택 단추의 자리.</summary>
        public static Rect LeaveButtonRect(float width)
        {
            var blank = StatusSlots(width)[5];
            float w = Mathf.Min(190f, blank.width - 16f);
            return new Rect(blank.xMax - w - 8f, blank.y + 10f, w, blank.height - 19f);
        }

        GUIStyle _leaveText;

        bool BlueButton(Rect r, string text)
        {
            var picture = ItemUi.Icon("charsel_button");
            if (picture != null) { picture.filterMode = FilterMode.Bilinear; GUI.DrawTexture(r, picture, ScaleMode.StretchToFill); }
            _leaveText ??= Style(20, TextAnchor.MiddleCenter, Color.white);
            GUI.Label(r, text, _leaveText);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        void DrawLeave(float W)
        {
            Fill(new Rect(0f, 0f, W, 1024f), new Color(0f, 0f, 0f, 0.5f));
            var box = new Rect(Mathf.Round(W / 2f - 270f), 380f, 540f, 210f);
            Fill(box, new Color(0.49f, 0.53f, 0.58f));
            Fill(new Rect(box.x + 4, box.y + 4, box.width - 8, box.height - 8), new Color(0.17f, 0.19f, 0.23f));
            _leaveText ??= Style(20, TextAnchor.MiddleCenter, Color.white);
            GUI.Label(new Rect(box.x, box.y + 30, box.width, 30), "캐릭터 선택창으로 갈까요?", _leaveText);
            GUI.Label(new Rect(box.x, box.y + 68, box.width, 30), "지금 상태를 저장한 뒤 이동합니다.", _leaveText);
            if (BlueButton(new Rect(box.x + 40, box.y + 130, 220, 52), "저장하고 이동")) LeaveToSelect();
            else if (BlueButton(new Rect(box.x + 280, box.y + 130, 220, 52), "취소")) CancelLeave();
        }

        void Toast(string m) { _msg = m; _msgUntil = Time.time + 2f; }

        void OnGUI()
        {
            EnsurePlayer();
            if (player == null) return;
            UiFont.Apply();
            float s = Screen.height / 1024f * 1.0f; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float W = Screen.width / s;

            if (!player.Ready) { (Select ??= new CharacterSelect(player)).Draw(W); return; }
            if (Select != null) { Select.Close(); Select = null; }

            DrawStatusBar(W);
            if (LeaveAsking) { DrawLeave(W); return; }
            if (BlueButton(LeaveButtonRect(W), "캐릭터 선택")) AskLeave();
            DrawBuffs(W);

            GUI.Label(new Rect(W - 1470, 12, 1450, 24), "방향키 이동(↑↓ 깊이) / Space·Alt 점프 / P 키설정 / K 스킬창 / I 아이템창 / E 장비창 / Q 퀘스트 / 왼쪽 Ctrl 공격 / 휠 카메라 거리 / F1 시점 / S 능력치 / M 미니맵 / O 소리 / W 월드맵 / F5 저장 / F9 불러오기", RightAligned());
            if (MiniMapOpen && !WorldMapOpen) MiniMap.Draw(player);
            if (Shop != null)
            {
                if (!Shop.Draw(player, W)) CloseShop();
                DrawFeed(W);
                ItemUi.DrawTooltip();
                if (Time.time < _msgUntil) GUI.Box(new Rect(W / 2 - 100, 60, 200, 30), _msg);
                return;
            }
            if (Talk != null)
            {
                if (!Talk.Draw(player.Quests, W)) CloseTalk();
                DrawFeed(W);
                return;
            }
            if (KeysOpen)
            {
                KeysOpen = KeyWindow.Draw(player, W);
                DrawFeed(W);
                return;
            }
            // 주문서 창도 다른 창을 가리고 그린다.
            if (Scroll != null)
            {
                if (!Scroll.Draw(player, W)) Scroll = null;
                DrawFeed(W);
                ItemUi.DrawTooltip();
                return;
            }
            // 월드맵은 다른 창을 가리고 그린다(뒤의 창이 클릭을 가져가지 않도록 먼저 돌아간다).
            if (WorldMapOpen)
            {
                var map = MapLoader.Instance;
                if (!WorldMapWindow.Draw(map != null ? map.CurrentId : null, W)) WorldMapOpen = false;
                DrawFeed(W);
                return;
            }
            // 안내창이 떠 있으면 마우스를 뒤의 창에 넘기지 않는다.
            if (player.Refused != null && Event.current.type != EventType.Repaint) NoticeInput(W);
            DrawNpcNames(s);
            if (EquipOpen) EquipWindow.Draw(player, MiniMapOpen);
            if (ItemOpen) ItemWindow.Draw(W, SkillOpen, player);
            if (ItemWindow.PickedScroll != null) { OpenScroll(ItemWindow.PickedScroll); ItemWindow.PickedScroll = null; }
            FollowCamera.ZoomBlocked = Shop != null || (ItemOpen && ItemWindow.TakesWheel) || (SkillOpen && SkillWindow.TakesWheel);
            if (SkillOpen) SkillWindow.Draw(player, W);
            if (StatOpen) StatWindow.Draw(player, StatWindowX(MiniMapOpen), 44f);
            if (QuestOpen) QuestWindow.Draw(player, W);
            if (SoundOpen) SoundOpen = SoundWindow.Draw(W);
            DrawFeed(W);
            if (player.Refused != null) DrawNotice(W);
            else ItemUi.DrawTooltip();

            // 창이 쓰지 않은 클릭이 전직관 위였으면 대화창을, 더블클릭이 상인·교관 위였으면 그 창을 연다.
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                var point = new Vector2(e.mousePosition.x * s, Screen.height - e.mousePosition.y * s);
                if (JobMasterAt(point) || (e.clickCount == 2 && ShopAt(point))) e.Use();
            }

            if (player.Dead)
            {
                GUI.Box(new Rect(W / 2 - 160, 360, 320, 130), "\n부활하시겠습니까?\n(HP·MP 50%로 부활)");
                if (GUI.Button(new Rect(W / 2 - 50, 440, 100, 36), "확인")) player.Respawn();
            }
            if (Time.time < _msgUntil) GUI.Box(new Rect(W / 2 - 100, 60, 200, 30), _msg);
        }

        /// <summary>장착 불가 안내창의 자리. 그림은 489 × 230 이다.</summary>
        static Rect NoticeRect(float W) => new Rect(Mathf.Round(W / 2f - 220f), 360f, 440f, 207f);

        void DrawNotice(float W)
        {
            var picture = ItemUi.Icon("notice_equip");
            if (picture != null) GUI.DrawTexture(NoticeRect(W), picture);
        }

        // 확인 단추는 그림에 있으므로 누르는 자리만 판정한다.
        void NoticeInput(float W)
        {
            var e = Event.current;
            if (!e.isMouse && e.type != EventType.ScrollWheel) return;
            var box = NoticeRect(W);
            const float k = 440f / 489f;
            var ok = new Rect(box.x + 207f * k, box.y + 181f * k, 73f * k, 33f * k);
            if (e.type == EventType.MouseDown && e.button == 0 && ok.Contains(e.mousePosition)) player.DismissRefusal();
            e.Use();
        }

        GUIStyle _feed, _feedShadow;

        /// <summary>획득 알림. 오른쪽 끝, 상태 바 바로 위에 아래부터 쌓는다. 먼저 얻은 것이 위다.</summary>
        void DrawFeed(float W)
        {
            var lines = player.Feed.At(Time.time);
            if (lines.Count == 0) return;
            _feed ??= Style(18, TextAnchor.MiddleRight, Color.white);
            _feedShadow ??= Style(18, TextAnchor.MiddleRight, new Color(0f, 0f, 0f, 0.75f));
            const float h = 26f;
            float y = 1024 - BarHeight - 4f - lines.Count * h;
            foreach (var line in lines)
            {
                // 배경 없이, 밝은 바닥에서도 읽히게 글자에 그림자만 둔다.
                var r = new Rect(W - 508f, y, 500f, h);
                GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), line, _feedShadow);
                GUI.Label(r, line, _feed);
                y += h;
            }
        }

        GUIStyle _npcName;

        /// <summary>상점 주인과 교관 머리 위의 이름.</summary>
        void DrawNpcNames(float s)
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (_npcName == null)
            {
                _npcName = Style(17, TextAnchor.MiddleCenter, Color.white);
            }
            foreach (var npc in ShopNpc.All) DrawName(cam, s, npc.transform.position, npc.displayName);
            _jobTag = default;
            foreach (var npc in QuestNpc.All)
            {
                var r = DrawName(cam, s, npc.transform.position, npc.displayName);
                // 퀘스트 상태에 따라 책(완료 가능)·전구(시작 전)·말풍선(진행 중)을 이름 위에 띄운다.
                var icon = npc.jobMaster ? (player.CanAdvance ? "quest_mark_new" : null) : player.Quests.Mark();
                var mark = icon != null ? ItemUi.Icon(icon) : null;
                if (npc.jobMaster) _jobTag = r;
                if (r.width <= 0f || mark == null) continue;
                float w = mark.width * MarkScale, h = mark.height * MarkScale;
                var at = new Rect(r.center.x - w / 2f, r.y - h - 2f, w, h);
                GUI.DrawTexture(at, mark);
                if (npc.jobMaster) _jobTag = Rect.MinMaxRect(r.xMin, at.yMin, r.xMax, r.yMax);
            }
        }

        const float MarkScale = 1.5f;

        /// <summary>월드 위치 머리 위에 이름을 쓰고 그 자리를 돌려준다. 화면 뒤쪽이면 빈 자리.</summary>
        Rect DrawName(Camera cam, float s, Vector3 world, string name)
        {
            var p = cam.WorldToScreenPoint(world + Vector3.up * 1.55f);
            if (p.z <= 0f) return default;
            var r = new Rect(p.x / s - 80f, (Screen.height - p.y) / s - 12f, 160f, 24f);
            Fill(new Rect(r.x + 20f, r.y, r.width - 40f, r.height), new Color(0f, 0f, 0f, 0.55f));
            GUI.Label(r, name, _npcName);
            return r;
        }

        /// <summary>능력치 창의 왼쪽 위치. 미니맵이 켜져 있으면 그 오른쪽에 둔다(HUD 는 1024 높이 기준).</summary>
        public static float StatWindowX(bool miniMapOpen) =>
            miniMapOpen ? MiniMap.PanelRect(1920f, 1024f).xMax + 14f : 20f;

        GUIStyle _help;
        GUIStyle RightAligned() => _help ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight };

        /// <summary>화면 아래 가운데의 스킬 슬롯. 잠김·MP 부족·쿨다운을 어둡게/막대로 표시한다.</summary>
        // 오른쪽 위에 걸려 있는 버프의 아이콘과 남은 시간(초).
        void DrawBuffs(float W)
        {
            float x = W - 52f;
            foreach (var buff in player.Buffs)
            {
                var r = new Rect(x, 44f, 42f, 42f);
                GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                var icon = ItemUi.Icon(buff.data.icon);
                if (icon != null) GUI.DrawTexture(new Rect(r.x + 5, r.y + 5, 32, 32), icon);
                GUI.Label(new Rect(r.x - 4, r.yMax, 52, 22), Mathf.CeilToInt(Mathf.Max(0f, buff.until - Time.time)) + "초");
                ItemUi.Hover(r, () => Tooltip.Of(buff.data));
                x -= 48f;
            }
            foreach (var buff in player.SkillBuffs)
            {
                var r = new Rect(x, 44f, 42f, 42f);
                GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
                var icon = SkillWindow.Icon(buff.data.id);
                if (icon != null) GUI.DrawTexture(new Rect(r.x + 5, r.y + 5, 32, 32), icon);
                GUI.Label(new Rect(r.x - 4, r.yMax, 52, 22), Mathf.CeilToInt(Mathf.Max(0f, buff.until - Time.time)) + "초");
                var b = buff;
                ItemUi.Hover(r, () => new Tooltip { Title = b.data.name, Icon = SkillWindow.Icon(b.data.id), Body = b.data.HasTable ? b.data.Describe(b.level) : b.data.Effect(b.power) });
                x -= 48f;
            }
        }


        /// <summary>하단 상태 바의 칸 위치. 왼쪽부터 레벨, 이름, HP, MP, EXP, 빈칸.</summary>
        public static Rect[] StatusSlots(float width)
        {
            // 640px 참고 이미지의 칸 경계를 비율로 옮긴 값
            float[] edge = { 0f, 54f, 172f, 246f, 324f, 442f, 640f };
            var slots = new Rect[edge.Length - 1];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = new Rect(width * edge[i] / 640f, 1024f - BarHeight, width * (edge[i + 1] - edge[i]) / 640f, BarHeight);
            return slots;
        }

        GUIStyle _lv, _lvNum, _name, _gauge;

        void EnsureStyles()
        {
            if (_lv != null) return;
            _lv = Style(24, TextAnchor.MiddleLeft, Color.white);
            _lvNum = Style(24, TextAnchor.MiddleCenter, new Color(1f, 0.62f, 0.15f));
            _name = Style(19, TextAnchor.MiddleLeft, Color.white);
            _gauge = Style(18, TextAnchor.MiddleLeft, Color.white);
        }

        static GUIStyle Style(int size, TextAnchor anchor, Color color)
        {
            var st = UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, wordWrap = false, padding = new RectOffset(0, 0, 0, 0) });
            st.normal.textColor = st.hover.textColor = color;
            return st;
        }

        /// <summary>화면 맨 아래의 상태 바.</summary>
        void DrawStatusBar(float W)
        {
            EnsureStyles();
            var slot = StatusSlots(W);
            Fill(new Rect(0, 1024f - BarHeight, W, BarHeight), new Color(0.55f, 0.58f, 0.62f));      // 테두리
            foreach (var r in slot)                                                                   // 칸 바탕(마지막은 빈칸)
                Fill(new Rect(r.x + 2, r.y + 3, r.width - 4, r.height - 5), new Color(0.17f, 0.19f, 0.23f));

            var lv = slot[0];
            GUI.Label(new Rect(lv.x + 14, lv.y, 60, lv.height), "LV.", _lv);
            var box = new Rect(lv.x + 68, lv.y + 13, lv.width - 80, lv.height - 24);
            Fill(box, new Color(0.05f, 0.05f, 0.07f));
            GUI.Label(box, player.Level.ToString(), _lvNum);

            var nm = slot[1];
            GUI.Label(new Rect(nm.x + 14, nm.y + 6, nm.width - 20, 24), player.JobName, _name);
            GUI.Label(new Rect(nm.x + 14, nm.y + 31, nm.width - 20, 24), player.CharacterName, _name);

            Gauge(slot[2], $"HP [{player.Hp}/{player.MaxHp}]", (float)player.Hp / player.MaxHp, new Color(0.9f, 0.18f, 0.2f));
            Gauge(slot[3], $"MP [{player.Mp}/{player.MaxMp}]", (float)player.Mp / player.MaxMp, new Color(0.2f, 0.5f, 0.95f));
            long need = player.Exp.NeedFor(player.Level);
            float exp = need <= 0 ? 1f : Mathf.Clamp01((float)player.CurExp / need);
            Gauge(slot[4], $"EXP {player.CurExp} [{exp * 100f:0.00}%]", exp, new Color(0.95f, 0.82f, 0.15f));
        }

        void Gauge(Rect r, string text, float ratio, Color c)
        {
            GUI.Label(new Rect(r.x + 10, r.y + 5, r.width - 12, 24), text, _gauge);
            var bg = new Rect(r.x + 8, r.y + 33, r.width - 16, 19);
            Fill(bg, new Color(0.75f, 0.77f, 0.8f));
            var inner = new Rect(bg.x + 2, bg.y + 2, bg.width - 4, bg.height - 4);
            Fill(inner, new Color(0.08f, 0.08f, 0.1f));
            float w = inner.width * Mathf.Clamp01(ratio);
            Fill(new Rect(inner.x, inner.y, w, inner.height), c);
            Fill(new Rect(inner.x, inner.y, w, inner.height * 0.4f), new Color(1f, 1f, 1f, 0.3f));   // 윗부분 광택
        }

        static void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
