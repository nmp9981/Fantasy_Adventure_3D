using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Fantasy.UI;

namespace Fantasy.Tests
{
    public class HudTests
    {
        [Test]
        public void StatusSlots_FillTheBottom_WithoutOverlap()
        {
            var slots = GameHUD.StatusSlots(1920f);
            Assert.AreEqual(6, slots.Length, "레벨, 이름, HP, MP, EXP, 빈칸");
            float x = 0f;
            foreach (var r in slots)
            {
                Assert.AreEqual(x, r.x, 0.01f);
                Assert.AreEqual(1024f, r.yMax, 0.01f, "화면 맨 아래에 붙어야 한다");
                x = r.xMax;
            }
            Assert.AreEqual(1920f, x, 0.01f);
        }

        [UnityTest]
        public IEnumerator CharacterName_IsCleaned_AndKeptInSave()
        {
            var go = new GameObject("NameTest");
            go.AddComponent<CharacterController>();
            var s = go.AddComponent<Fantasy.Player.PlayerStats>();
            yield return null;

            s.StartNew("warrior", "   ");
            FieldHelper.Learn(s);
            Assert.AreEqual(Fantasy.Player.PlayerStats.DefaultName, s.CharacterName);
            s.StartNew("warrior", "  아주아주아주아주긴이름입니다  ");
            FieldHelper.Learn(s);
            Assert.AreEqual(Fantasy.Player.PlayerStats.MaxNameLength, s.CharacterName.Length);
            s.StartNew("warrior", " 시그마 ");
            FieldHelper.Learn(s);
            var save = s.ToSave();
            s.StartNew("mage");
            FieldHelper.Learn(s);
            s.ApplySave(save);
            Assert.AreEqual("시그마", s.CharacterName);
            save.name = "";                                     // 이름이 없던 예전 저장 파일
            s.ApplySave(save);
            Assert.AreEqual(Fantasy.Player.PlayerStats.DefaultName, s.CharacterName);
            Object.DestroyImmediate(go);
        }

        [UnityTest]
        public IEnumerator StatWindow_Rows_FollowTheForm_AndValues()
        {
            var go = new GameObject("StatTest");
            go.AddComponent<CharacterController>();
            var s = go.AddComponent<Fantasy.Player.PlayerStats>();
            yield return null;
            s.StartNew("warrior", "시그마");
            FieldHelper.Learn(s);

            var info = StatWindow.InfoRows(s);
            CollectionAssert.AreEqual(new[] { "이름", "직업", "레벨", "길드", "HP", "MP", "경험치", "인기도" }, System.Array.ConvertAll(info, r => r.Label));
            Assert.AreEqual("시그마", info[0].Value);
            Assert.AreEqual("검사", info[1].Value);
            Assert.AreEqual($"{s.Hp} / {s.MaxHp}", info[4].Value);
            CollectionAssert.AreEqual(new[] { "9", "8", "4", "4" }, System.Array.ConvertAll(StatWindow.AbilityRows(s), r => r.Value));
            var detail = StatWindow.DetailRows(s);
            CollectionAssert.AreEqual(new[] { "공격력", "물리방어력", "마력", "마법방어력", "명중률", "회피율", "손재주", "이동속도", "점프력" },
                System.Array.ConvertAll(detail, r => r.Label));
            s.AttackRange(out int min, out int max);
            Assert.AreEqual($"{min} ~ {max}", detail[0].Value);
            Assert.AreEqual("8.4", detail[4].Value, "명중률 = 0.8×DEX 8 + 0.5×LUK 4, % 없음");
            Object.DestroyImmediate(go);
        }

        [UnityTest]
        public IEnumerator AbilityPoints_FivePerLevel_DistributedByHand()
        {
            var go = new GameObject("ApTest");
            go.AddComponent<CharacterController>();
            var s = go.AddComponent<Fantasy.Player.PlayerStats>();
            yield return null;
            s.StartNew("warrior");
            FieldHelper.Learn(s);
            Assert.AreEqual(0, s.AbilityPoints);
            Assert.IsFalse(s.AddStat("STR"), "포인트가 없으면 올릴 수 없다");

            s.AddExp(s.Exp.NeedFor(1));
            Assert.AreEqual(2, s.Level);
            Assert.AreEqual(5, s.AbilityPoints);
            Assert.AreEqual(9, s.Stats.str, "STR 은 자동으로 오르지 않는다");

            s.Hp = 10;
            foreach (var stat in new[] { "STR", "STR", "DEX", "INT", "LUK" }) Assert.IsTrue(s.AddStat(stat));
            Assert.IsFalse(s.AddStat("STR"));
            CollectionAssert.AreEqual(new[] { "11", "9", "5", "5" }, System.Array.ConvertAll(StatWindow.AbilityRows(s), r => r.Value));
            Assert.AreEqual(10, s.Hp, "포인트를 써도 HP 가 채워지지 않는다");

            var save = s.ToSave();
            s.StartNew("warrior");
            FieldHelper.Learn(s);
            Assert.AreEqual(9, s.Stats.str);
            s.ApplySave(save);
            Assert.AreEqual(11, s.Stats.str);
            Assert.AreEqual(0, s.AbilityPoints);
            save.apStr = 999;                                   // 손댄 저장 파일
            s.ApplySave(save);
            Assert.AreEqual(9 + 5, s.Stats.str);
            Assert.AreEqual(0, s.AbilityPoints);
            Object.DestroyImmediate(go);
        }

        [UnityTest]
        public IEnumerator AutoAssign_SpendsAllPoints_ByClassOrder()
        {
            var go = new GameObject("AutoApTest");
            go.AddComponent<CharacterController>();
            var s = go.AddComponent<Fantasy.Player.PlayerStats>();
            yield return null;
            foreach (var (id, str, dex, intel, luk) in new[] {
                ("warrior", 4, 1, 0, 0), ("mage", 0, 0, 4, 1), ("archer", 1, 4, 0, 0), ("thief", 0, 1, 0, 4) })
            {
                s.StartNew(id);
                FieldHelper.Learn(s);
                var before = s.Class.Base();
                Assert.AreEqual(0, s.AutoAssign());
                s.AddExp(s.Exp.NeedFor(1));
                Assert.AreEqual(5, s.AutoAssign(), id);
                Assert.AreEqual(0, s.AbilityPoints);
                Assert.AreEqual(before.str + str, s.Stats.str, id);
                Assert.AreEqual(before.dex + dex, s.Stats.dex, id);
                Assert.AreEqual(before.intel + intel, s.Stats.intel, id);
                Assert.AreEqual(before.luk + luk, s.Stats.luk, id);
            }
            var r = StatWindow.AutoButtonRect(0f, 0f);
            Assert.AreEqual(160f, r.width); Assert.AreEqual(45f, r.height);
            Object.DestroyImmediate(go);
        }

        [UnityTest]
        public IEnumerator SKey_TogglesStatWindow_WithoutMoving()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return FieldHelper.Open("forest");
            var s = FieldHelper.Stats; s.StartNew("warrior");
            var hud = Object.FindFirstObjectByType<GameHUD>();
            var kb = InputSystem.AddDevice<Keyboard>();
            yield return new WaitForSeconds(0.3f);
            float z = s.transform.position.z;

            foreach (var open in new[] { true, false })
            {
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.S)); yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null;
                Assert.AreEqual(open, hud.StatOpen);
            }
            Assert.AreEqual(z, s.transform.position.z, 0.05f, "S 키로는 움직이지 않는다");
            InputSystem.RemoveDevice(kb);
        }

        [Test]
        public void MiniMap_Is450x330_At1920x1080_AndMapsWorldPositions()
        {
            var r = MiniMap.PanelRect(1920f, 1080f);
            Assert.AreEqual(450f, r.width); Assert.AreEqual(330f, r.height);
            Assert.AreEqual(10f, r.x, 0.01f, "왼쪽 위에 붙는다");
            Assert.AreEqual(10f, r.y, 0.01f);
            Assert.Greater(GameHUD.StatWindowX(true), MiniMap.PanelRect(1920f, 1024f).xMax, "능력치 창이 미니맵을 가리지 않는다");
            Assert.AreEqual(225f, MiniMap.PanelRect(960f, 540f).width, 0.01f, "해상도에 비례한다");

            var area = new Rect(0, 0, 400, 200);
            Assert.AreEqual(new Vector2(200, 100), MiniMap.ToMap(Vector3.zero, 46, 10, area));
            Assert.AreEqual(new Vector2(0, 0), MiniMap.ToMap(new Vector3(-46, 0, 10), 46, 10, area), "왼쪽 위 = -X, +Z");
            Assert.AreEqual(new Vector2(400, 200), MiniMap.ToMap(new Vector3(99, 0, -99), 46, 10, area), "맵 밖은 가장자리");
        }

        [Test]
        public void Pretendard_Loads_WithKoreanGlyphs()
        {
            foreach (var font in new[] { UiFont.Regular, UiFont.Bold })
            {
                Assert.IsNotNull(font);
                StringAssert.StartsWith("Pretendard", font.name);
                Assert.IsTrue(font.HasCharacter('한') && font.HasCharacter('A'));
            }
        }

        [UnityTest]
        public IEnumerator Ime_IsOn_OnlyWhileNaming()
        {
            yield return FieldHelper.Open("forest");
            var kb = InputSystem.AddDevice<Keyboard>();
            kb.MakeCurrent();
            var hud = Object.FindFirstObjectByType<GameHUD>();
            yield return null; yield return null;
            Assert.IsTrue(hud.ImeEnabled, "이름 입력 화면에서는 한글 입력이 켜져야 한다");
            FieldHelper.Stats.StartNew("warrior", "한글이름");
            FieldHelper.Learn(FieldHelper.Stats);
            yield return null; yield return null;
            Assert.IsFalse(hud.ImeEnabled, "게임 중에는 꺼야 한다");
            Assert.AreEqual("한글이름", FieldHelper.Stats.CharacterName);
            InputSystem.RemoveDevice(kb);
        }

        [UnityTest]
        public IEnumerator Skills_FourPerClass_WithIcons_AndSkillPoints()
        {
            var go = new GameObject("SkillTest");
            go.AddComponent<CharacterController>();
            var s = go.AddComponent<Fantasy.Player.PlayerStats>();
            yield return null;

            for (int tab = 0; tab < 5; tab++) Assert.IsNotNull(SkillWindow.Book(tab), "book_" + tab);
            foreach (var c in s.Db.classes)
            {
                if (c.id == s.Db.startClass) { Assert.AreEqual(0, c.skills.Count, "초보자는 스킬이 없다"); continue; }
                CollectionAssert.AreEqual(new[] { "Z", "X" }, c.skills.ConvertAll(k => k.key), c.id);
                foreach (var k in c.skills) Assert.IsNotNull(SkillWindow.Icon(k.id), k.id);
                foreach (var j in c.jobs)
                {
                    CollectionAssert.AreEqual(new[] { "C", "V" }, j.skills.ConvertAll(k => k.key), j.id);
                    foreach (var k in j.skills) Assert.IsNotNull(SkillWindow.Icon(k.id), k.id);
                }
            }

            s.StartNew("beginner");
            s.Level = 8;
            Assert.AreEqual(0, s.SkillPoints, "초보자는 SP 를 받지 않는다");
            Assert.IsTrue(s.AdvanceFirst("mage"));
            Assert.AreEqual(1, s.SkillPoints, "Lv.8 에 매지션이 되면 SP 는 1");
            Assert.AreEqual(0, s.SkillLevel(0));
            Assert.IsFalse(s.RaiseSkill(1), "선행 스킬을 배우기 전");
            Assert.IsTrue(s.RaiseSkill(0));
            Assert.AreEqual(1, s.SkillLevel(0));

            s.StartNew("warrior");
            s.Level = 10;
            Assert.AreEqual(1, s.SkillPoints);
            s.Level = 11;
            Assert.AreEqual(4, s.SkillPoints);
            Assert.AreEqual(0, SkillWindow.Rows(s, 2).Count, "2차 전직 전에는 2차 스킬이 없다");
            Assert.IsTrue(s.RaiseSkill(0));
            Assert.IsTrue(s.RaiseSkill(0));
            Assert.AreEqual(2, s.SkillLevel(0));
            Assert.AreEqual(2, s.SkillPoints);
            Assert.AreEqual(s.Class.skills[0].power * 1.05f, s.SkillPower(0), 0.001f);

            var save = s.ToSave();
            s.StartNew("warrior");
            Assert.AreEqual(0, s.SkillLevel(0));
            s.ApplySave(save);
            Assert.AreEqual(2, s.SkillLevel(0));
            save.skillUps = new[] { 99, 99 };                    // 손댄 저장 파일
            s.ApplySave(save);
            Assert.AreEqual(0, s.SkillPoints);
            save.skillUps = null;                                // 스킬 포인트가 없던 예전 저장
            s.ApplySave(save);
            Assert.AreEqual(4, s.SkillPoints);
            s.Level = 30;
            Assert.IsTrue(s.AdvanceSecond("fighter"));
            Assert.AreEqual(62, s.SkillPoints, "전직 2번과 60레벨 분");
            Object.DestroyImmediate(go);
        }

        [Test]
        public void ItemWindow_SlotsFitInside_AndDoNotCoverSkillWindow()
        {
            Assert.IsNotNull(ItemWindow.Coin);
            var panel = ItemWindow.PanelRect(1820f, true);
            for (int i = 0; i < ItemWindow.Columns * ItemWindow.Rows; i++)
            {
                var slot = ItemWindow.SlotRect(panel, i);
                Assert.IsTrue(panel.Contains(slot.min) && panel.Contains(slot.max), "칸 " + i);
            }
            Assert.IsFalse(panel.Overlaps(SkillWindow.PanelRect(1820f)));
            CollectionAssert.AreEqual(new[] { "장비", "소비", "기타" }, ItemWindow.Tabs);
            Assert.AreEqual(ItemWindow.SlotRect(panel, 0).xMin, ItemWindow.TabRect(panel, 0).xMin, 0.01f);
            Assert.AreEqual(ItemWindow.SlotRect(panel, 3).xMax, ItemWindow.TabRect(panel, 2).xMax, 0.01f);
        }

        [UnityTest]
        public IEnumerator IKey_TogglesItemWindow()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return FieldHelper.Open("forest");
            FieldHelper.Stats.StartNew("warrior");
            FieldHelper.Learn(FieldHelper.Stats);
            var hud = Object.FindFirstObjectByType<GameHUD>();
            var kb = InputSystem.AddDevice<Keyboard>();
            yield return new WaitForSeconds(0.3f);
            foreach (var open in new[] { true, false })
            {
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.I)); yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null;
                Assert.AreEqual(open, hud.ItemOpen);
            }
            InputSystem.RemoveDevice(kb);
        }

        [Test]
        public void EquipWindow_SlotsFitAndDoNotOverlap()
        {
            var panel = EquipWindow.PanelRect(true);
            var rects = new System.Collections.Generic.List<Rect>();
            foreach (var slot in EquipWindow.Slots)
            {
                var r = EquipWindow.SlotRect(panel, slot);
                Assert.IsTrue(panel.Contains(r.min) && panel.Contains(r.max), slot.label);
                foreach (var other in rects) Assert.IsFalse(r.Overlaps(other), slot.label);
                rects.Add(r);
            }
            foreach (var kind in Fantasy.Player.WeaponModel.Kinds) Assert.IsNotNull(ItemUi.Icon("weapon_" + kind), kind);
            Assert.IsFalse(panel.Overlaps(new Rect(10, 10, 450 * 1024f / 1080f, 330 * 1024f / 1080f)), "미니맵을 가리면 안 된다");
        }

        [UnityTest]
        public IEnumerator EKey_TogglesEquipWindow()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return FieldHelper.Open("forest");
            FieldHelper.Stats.StartNew("warrior");
            FieldHelper.Learn(FieldHelper.Stats);
            var hud = Object.FindFirstObjectByType<GameHUD>();
            var kb = InputSystem.AddDevice<Keyboard>();
            yield return new WaitForSeconds(0.3f);
            foreach (var open in new[] { true, false })
            {
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.E)); yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null;
                Assert.AreEqual(open, hud.EquipOpen);
            }
            InputSystem.RemoveDevice(kb);
        }

        [UnityTest]
        public IEnumerator KKey_TogglesSkillWindow()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return FieldHelper.Open("forest");
            FieldHelper.Stats.StartNew("warrior");
            FieldHelper.Learn(FieldHelper.Stats);
            var hud = Object.FindFirstObjectByType<GameHUD>();
            var kb = InputSystem.AddDevice<Keyboard>();
            yield return new WaitForSeconds(0.3f);
            foreach (var open in new[] { true, false })
            {
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.K)); yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null;
                Assert.AreEqual(open, hud.SkillOpen);
            }
            InputSystem.RemoveDevice(kb);
        }

        /// <summary>HUD 는 화면에 직접 그려서, 창이 있는 에디터(-batchmode 없이)에서만 찍힌다.</summary>
        [UnityTest]
        public IEnumerator Screenshot_Hud()
        {
            var dir = System.Environment.GetEnvironmentVariable("FANTASY_HUD_SHOT_DIR");
            if (string.IsNullOrEmpty(dir) || Application.isBatchMode) Assert.Ignore("FANTASY_HUD_SHOT_DIR 이 없거나 배치 모드면 건너뜀");
            yield return FieldHelper.Open("forest");
            var s = FieldHelper.Stats;
            yield return new WaitForSeconds(0.3f);
            if (!s.Ready) yield return Capture(dir, "select.png");
            s.StartNew("warrior", "시그마");
            FieldHelper.Learn(s);
            s.AddExp(3);
            s.Hp = s.MaxHp * 2 / 3; s.Mp = s.MaxMp / 2;
            yield return new WaitForSeconds(0.5f);
            yield return Capture(dir, "hud.png");

            var kb = InputSystem.AddDevice<Keyboard>();
            var hud = Object.FindFirstObjectByType<GameHUD>();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.S)); yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null;
            Assert.IsTrue(hud.StatOpen);
            yield return Capture(dir, "stat.png");
            s.AddExp(s.Exp.NeedFor(1)); s.AddExp(s.Exp.NeedFor(2));
            s.RaiseSkill(0);
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.K)); yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null;
            yield return Capture(dir, "skill.png");
            SkillWindow.Tab = 4;
            yield return Capture(dir, "skill_tab4.png");
            SkillWindow.Tab = 1;
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.I)); yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null;
            yield return Capture(dir, "item.png");
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.E)); yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null; yield return null;
            yield return Capture(dir, "equip.png");
            s.Equip(0); s.Equip(0); s.Equip(0);
            yield return Capture(dir, "worn.png");
            s.Equip(0); s.Equip(0);
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.S)); yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null;
            yield return new WaitForSeconds(2.5f);
            yield return Capture(dir, "dressed.png");
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.S)); yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null;
            ItemWindow.Tab = 1;
            yield return Capture(dir, "potion.png");
            ItemWindow.Tab = 0;
            foreach (var key in new[] { Key.S, Key.K, Key.I, Key.E })
            {
                InputSystem.QueueStateEvent(kb, new KeyboardState(key)); yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null;
            }
            var feet = s.transform.position; feet.y = 0f;
            var amounts = new[] { 20, 70, 500, 2000 };
            for (int i = 0; i < amounts.Length; i++)
                Fantasy.Combat.MesoDrop.Spawn(feet + new Vector3(1.3f + i * 1.0f, 0f, 0f), amounts[i]);
            var ids = new[] { "potion_red", "potion_orange", "potion_white", "potion_blue", "potion_elixir" };
            for (int i = 0; i < ids.Length; i++)
                Fantasy.Combat.PotionDrop.Spawn(feet + new Vector3(1.3f + i * 0.85f, 0f, 1.6f), ids[i]);
            yield return new WaitForSeconds(2.98f);
            yield return Capture(dir, "meso.png");

            var loader = Fantasy.World.MapLoader.Instance;
            loader.Go("henesys", new Vector3(-2.5f, 1.1f, 0f));
            yield return new WaitForSeconds(3f);
            yield return Capture(dir, "npc.png");
            var npc = Fantasy.World.ShopNpc.All[0];
            s.AddMeso(5000);
            Assert.IsTrue(hud.ShopAt(Camera.main.WorldToScreenPoint(npc.transform.position)), "상인을 눌러 상점을 연다");
            yield return new WaitForSeconds(1f);
            hud.Shop.SelectBuy(1);
            yield return Capture(dir, "shop.png");
            // 툴팁은 마우스를 올려야 뜨므로, 캡처용으로 따로 그린다.
            var probe = new GameObject("TipProbe").AddComponent<TooltipProbe>();
            probe.player = s;
            yield return Capture(dir, "tooltips.png");
            UnityEngine.Object.Destroy(probe.gameObject);
            hud.Shop.SelectBuy(s.ShopStock().FindIndex(g => s.Items.Find(g.id) != null));
            hud.Shop.RequestBuy(s);
            yield return Capture(dir, "dlg_buy.png");
            hud.Shop.Cancel();
            hud.Shop.SelectBuy(0);
            hud.Shop.RequestBuy(s);
            hud.Shop.TypeDigit('1'); hud.Shop.TypeDigit('0');
            yield return Capture(dir, "dlg_count.png");
            hud.Shop.Cancel();
            s.AddEtc(s.Items.etcs[0].id);
            hud.Shop.SelectTab(2); hud.Shop.SelectSell(0);
            hud.Shop.RequestSell(s);
            yield return Capture(dir, "dlg_sellcount.png");
            hud.Shop.Cancel();
            s.Buy("cap_leather", out _);
            hud.Shop.SelectTab(0); hud.Shop.SelectSell(0);
            if (s.Bag.Count > 0) { hud.Shop.RequestSell(s); yield return Capture(dir, "dlg_sell.png"); hud.Shop.Cancel(); }
            hud.Shop.SelectTab(1);
            yield return Capture(dir, "shop_potion.png");
            foreach (var etc in s.Items.etcs) { s.AddEtc(etc.id); s.AddEtc(etc.id); }
            hud.Shop.SelectTab(2);
            yield return Capture(dir, "shop_etc.png");
            hud.CloseShop();

            // 퀘스트: 교관과의 대화, 퀘스트창, 보상
            var trainer = Fantasy.World.QuestNpc.All[0];
            yield return Capture(dir, "quest_npc.png");
            hud.OpenTalk(trainer);
            yield return Capture(dir, "quest_offer.png");
            hud.Talk.Accept(s.Quests);
            hud.CloseTalk();
            // 레벨 3 이라 수련 I 을 받고 나면 시작할 것이 없어 진행 중 아이콘이 뜬다.
            yield return Capture(dir, "mark_doing.png");
            var first = s.Quests.Db.Find("training_1");
            for (int i = 0; i < 4; i++) s.Quests.CountKill("snail");
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Q)); yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null;
            QuestWindow.Tab = 1;
            yield return Capture(dir, "quest_window.png");
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Q)); yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState()); yield return null;
            for (int i = 0; i < first.goals[0].count; i++) s.Quests.CountKill("snail");
            hud.OpenTalk(trainer);
            yield return Capture(dir, "quest_reward.png");
            hud.CloseTalk();
            yield return Capture(dir, "mark_ready.png");

            // 획득 알림은 1초 뒤에 사라지므로 얻자마자 찍는다.
            s.AddPotion("potion_elixir"); s.AddExp(105); s.AddMeso(52);
            yield return Capture(dir, "feed.png");
            int hp = s.Hp;
            s.Hp = 0;
            yield return new WaitForSeconds(0.5f);
            yield return Capture(dir, "ghost.png");
            s.Hp = hp;
            yield return new WaitForSeconds(0.2f);
            // 착용 조건을 잠깐 올려 장착 불가 안내창을 띄운다.
            if (s.Bag.Count == 0) s.Buy("cap_leather", out _);
            var heavy = s.Bag[0];
            heavy.reqStr = 999;
            Assert.IsFalse(s.Equip(0));
            yield return Capture(dir, "notice.png");
            heavy.reqStr = 0;
            s.DismissRefusal();
            // 전직: 전직관과의 대화, 직업 고르기, 확인
            var keep = s.ToSave();
            var here = s.transform.position;
            s.StartNew("beginner", "새싹");
            var maps = Fantasy.World.MapLoader.Instance;
            string before = maps.CurrentId;
            maps.Load("lith");
            s.Level = 10;
            yield return new WaitForSeconds(0.5f);
            yield return Capture(dir, "job_npc.png");
            hud.OpenTalk(Fantasy.World.QuestNpc.All.Find(n => n.jobMaster));
            yield return Capture(dir, "job_choose.png");
            ((JobDialog)hud.Talk).Pick(1);
            yield return Capture(dir, "job_confirm.png");
            hud.CloseTalk();
            // 럭키세븐: 표창 두 개와 두 줄 피해
            maps.Load("forest");
            s.StartNew("thief");
            FieldHelper.Learn(s);
            s.Level = 3;
            yield return new WaitForSeconds(0.3f);
            var dummy = new GameObject("Dummy").AddComponent<Fantasy.Combat.Enemy>();
            dummy.speed = 0f; dummy.touchDamage = 0; dummy.maxHp = 100000;
            dummy.transform.position = s.transform.position + s.transform.forward * 4f;
            yield return null;
            var keepRoll = Fantasy.Combat.CombatRules.Roll;
            Fantasy.Combat.CombatRules.Roll = () => 0.99f;
            s.GetComponent<Fantasy.Player.PlayerSkills>().TryCast(0);
            yield return new WaitForSeconds(0.3f);
            yield return Capture(dir, "lucky.png");
            Fantasy.Combat.CombatRules.Roll = keepRoll;
            Object.DestroyImmediate(dummy.gameObject);
            s.StartNew("warrior");
            FieldHelper.Learn(s);
            yield return new WaitForSeconds(0.6f);
            s.GetComponent<Fantasy.Player.PlayerCombat>().TryAttack();
            yield return new WaitForSeconds(0.08f);
            yield return Capture(dir, "slash.png");
            maps.Load(before, here);
            s.ApplySave(keep);

            foreach (var id in new[] { "s06", "s05", "s08" })
            {
                var map = JsonUtility.FromJson<Fantasy.World.MapData>(Resources.Load<TextAsset>("Maps/" + id).text);
                var at = map.monsters[0];
                loader.Go(id, new Vector3(at.x - 2.2f, 1.6f, at.z));
                yield return new WaitForSeconds(1.2f);
                foreach (var enemy in Fantasy.Combat.Enemy.All) { enemy.speed = 0f; enemy.touchDamage = 0; }
                yield return new WaitForSeconds(2f);
                yield return Capture(dir, "mon_" + id + ".png");
            }

            foreach (var (id, x, file) in new[] { ("henesys", -28f, "lith_portal.png"), ("lith", 26f, "lith_east.png"), ("lith", -10f, "lith_ship.png") })
            {
                loader.Go(id, new Vector3(x, 1.1f, 0f));
                yield return new WaitForSeconds(3f);
                yield return Capture(dir, file);
            }
            loader.Go("henesys", new Vector3(-8f, 1.1f, 0f));
            yield return new WaitForSeconds(3f);
            foreach (var id in new[] { "mage", "archer", "thief" })
            {
                s.StartNew(id, "시그마");
                FieldHelper.Learn(s);
                yield return new WaitForSeconds(0.6f);
                yield return Capture(dir, "class_" + id + ".png");
            }
            InputSystem.RemoveDevice(kb);
        }

        static IEnumerator Capture(string dir, string file)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, file), tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }

    /// <summary>화면 캡처용: 툴팁 네 개를 나란히 그린다.</summary>
    public class TooltipProbe : MonoBehaviour
    {
        public Fantasy.Player.PlayerStats player;

        void OnGUI()
        {
            Fantasy.UI.UiFont.Apply();
            GUI.depth = -10;
            float s = Screen.height / 1024f; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
            float w = Screen.width / s;
            Fantasy.UI.Tooltip.Of(player.Items.FindPotion("potion_orange")).Draw(new Vector2(20, 20), w, 1024);
            // 착용 조건이 모자란 모습을 보이려고 잠깐 조건을 올린다.
            var cape = player.Items.Find("shoes_leather");
            cape.reqDex = 85;
            Fantasy.UI.Tooltip.Of(cape, player).Draw(new Vector2(440, 20), w, 1024);
            cape.reqDex = 0;
            Fantasy.UI.Tooltip.OfSkill(player, 0).Draw(new Vector2(20, 260), w, 1024);
            Fantasy.UI.Tooltip.OfSkill(player, 1).Draw(new Vector2(440, 260), w, 1024);
        }
    }
}
