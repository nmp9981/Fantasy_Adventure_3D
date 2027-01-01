using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Player;

namespace Fantasy.Tests
{
    /// <summary>가상 키보드로 실제 키 입력(왼쪽 Ctrl, 방향키)이 동작하는지 확인한다.</summary>
    public class InputTests
    {
        Keyboard _kb;
        GameObject _player;
        PlayerStats _stats;

        [SetUp]
        public void Setup()
        {
            // 배치 모드에는 창 포커스가 없어서 기본 설정이면 키 입력이 버려진다.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            // 배치 모드는 프레임이 수천 개씩 돌아 입력이 대부분 건너뛰어진다. 실제 게임처럼 60fps 로 맞춘다.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            _kb = InputSystem.AddDevice<Keyboard>();
            CombatRules.Roll = () => 0.99f;                 // 빗나감·치명타가 나지 않게 고정
        }

        [TearDown]
        public void Cleanup()
        {
            CombatRules.Roll = CombatRules.DefaultRoll;
            if (_kb != null) InputSystem.RemoveDevice(_kb);
            foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        void Hold(params Key[] keys) => InputSystem.QueueStateEvent(_kb, new KeyboardState(keys));

        /// <summary>배치 모드에서는 키 상태가 한 프레임 뒤 풀릴 수 있어, 매 프레임 다시 눌러 준다.</summary>
        int _frames; float _lastDt;
        IEnumerator HoldFor(float seconds, params Key[] keys)
        {
            float end = Time.time + seconds; _frames = 0;
            while (Time.time < end) { Hold(keys); _frames++; _lastDt = Time.deltaTime; yield return null; }
            Hold();
            yield return null;
        }
        string Diag() => $"frames={_frames} dt={_lastDt:F4} pos={_player.transform.position} cur={(Keyboard.current == _kb ? "added" : "OTHER")} up={_kb.upArrowKey.isPressed}";

        void MakePlayer(string classId)
        {
            _player = new GameObject("TestPlayer");
            _player.AddComponent<CharacterController>();
            _stats = _player.AddComponent<PlayerStats>();
            _player.AddComponent<PlayerCombat>();
            _player.AddComponent<PlayerController>();     // Awake 에서 +X 를 본다
            _stats.StartNew(classId);
            FieldHelper.Learn(_stats);
        }

        [UnityTest]
        public IEnumerator UpArrow_MovesAlongZ_RightArrow_MovesAlongX()
        {
            MakePlayer("warrior");
            _player.transform.position = new Vector3(0, 1.1f, 0);
            yield return null;

            yield return HoldFor(0.5f, Key.UpArrow);
            Assert.Greater(_player.transform.position.z, 1.5f, "위 방향키로 +Z 로 움직여야 한다 / " + Diag());
            Assert.AreEqual(0f, _player.transform.position.x, 0.3f);

            float z1 = _player.transform.position.z;
            yield return HoldFor(0.5f, Key.DownArrow);
            Assert.Less(_player.transform.position.z, z1 - 1.5f, "아래 방향키로 -Z 로 움직여야 한다");

            yield return HoldFor(0.5f, Key.RightArrow);
            Assert.Greater(_player.transform.position.x, 1.5f, "오른쪽 방향키로 +X 로 움직여야 한다");
        }

        [UnityTest]
        public IEnumerator F1_TogglesFirstPerson_ArrowsTurnAndWalk()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0, -0.5f, 0); floor.transform.localScale = new Vector3(50, 1, 50);
            MakePlayer("warrior");
            _player.transform.position = new Vector3(0, 1.1f, 0);
            yield return new WaitForSeconds(0.6f);          // 바닥에 안착
            var camGo = new GameObject("Cam") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<FollowCamera>();
            float fov = cam.fieldOfView;
            yield return null; yield return null;
            var model = _player.GetComponent<HumanoidModel>();
            var face = model.Head.GetComponentInChildren<Renderer>();
            var shadow = face.shadowCastingMode;

            yield return HoldFor(0.1f, Key.F1);
            Assert.IsTrue(FollowCamera.FirstPerson, "F1 로 1인칭이 되어야 한다");
            Assert.Less(Vector3.Distance(cam.transform.position, model.EyePosition), 0.05f, "카메라가 눈 위치여야 한다");
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, face.shadowCastingMode, "머리는 숨겨야 한다");

            float yaw0 = _player.transform.eulerAngles.y;
            yield return HoldFor(0.4f, Key.RightArrow);
            Assert.Greater(Mathf.DeltaAngle(yaw0, _player.transform.eulerAngles.y), 30f, "오른쪽 방향키로 돌아야 한다");

            Vector3 from = _player.transform.position, facing = _player.transform.forward;
            yield return HoldFor(0.4f, Key.UpArrow);
            Vector3 moved = _player.transform.position - from; moved.y = 0;
            Assert.Greater(Vector3.Dot(moved, facing), 1f, "위 방향키로 보는 쪽으로 걸어야 한다 / " + Diag());

            yield return HoldFor(0.1f, Key.F1);
            Assert.IsFalse(FollowCamera.FirstPerson, "F1 을 다시 누르면 3인칭");
            Assert.AreEqual(fov, cam.fieldOfView, 0.01f);
            Assert.AreEqual(shadow, face.shadowCastingMode, "머리가 다시 보여야 한다");
            Assert.AreEqual(1f, Mathf.Abs(_player.transform.forward.x), 0.01f, "옆면 시점에서는 좌우를 본다");
        }

        [UnityTest]
        public IEnumerator O_OpensSoundWindow_EscClosesIt()
        {
            MakePlayer("warrior");
            var hud = new GameObject("Hud").AddComponent<Fantasy.UI.GameHUD>();
            yield return null;
            yield return HoldFor(0.1f, Key.O);
            Assert.IsTrue(hud.SoundOpen);
            yield return HoldFor(0.1f, Key.Escape);
            Assert.IsFalse(hud.SoundOpen);
        }

        [UnityTest]
        public IEnumerator Alt_And_Space_Both_Jump()
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0, -0.5f, 0); floor.transform.localScale = new Vector3(50, 1, 50);
            MakePlayer("warrior");
            _player.transform.position = new Vector3(0, 1.2f, 0);
            yield return new WaitForSeconds(0.6f);          // 바닥에 안착
            float ground = _player.transform.position.y;

            foreach (var key in new[] { Key.LeftAlt, Key.Space })
            {
                float peak = ground;
                float end = Time.time + 0.5f;
                Hold(key); yield return null;
                while (Time.time < end) { Hold(); peak = Mathf.Max(peak, _player.transform.position.y); yield return null; }
                Assert.Greater(peak - ground, 0.8f, $"{key} 로 점프해야 한다");
                yield return new WaitForSeconds(0.9f);       // 착지
            }
        }

        [UnityTest]
        public IEnumerator SkillKey_Z_CastsAndSpendsMp()
        {
            MakePlayer("warrior");
            var go = new GameObject("TestEnemy"); go.transform.position = new Vector3(2f, 0, 0);
            var e = go.AddComponent<Enemy>(); e.speed = 0; e.touchDamage = 0;
            e.expReward = 0;                                // 적이 죽어도 레벨업으로 MP 가 다시 차지 않게
            yield return null;
            int mp0 = _stats.Mp;
            yield return HoldFor(0.1f, Key.Z);
            Assert.Less(_stats.Mp, mp0, "Z 키로 스킬이 나가 MP 가 줄어야 한다");
            Assert.Less(e.Hp, e.maxHp, "범위 스킬이 적을 맞혀야 한다");
        }

        [UnityTest]
        public IEnumerator BoundKeys_CastSkill_AndDrinkPotion()
        {
            string saved = PlayerPrefs.HasKey(KeyBindings.PrefKey) ? PlayerPrefs.GetString(KeyBindings.PrefKey) : null;
            KeyBindings.ResetToDefault();
            KeyBindings.Set(Key.F, KeyBindings.Skill(0));
            KeyBindings.Set(Key.Delete, KeyBindings.Potion("potion_red"));
            try
            {
                MakePlayer("warrior");
                yield return null;
                int mp0 = _stats.Mp;
                yield return HoldFor(0.1f, Key.Z);
                Assert.AreEqual(mp0, _stats.Mp, "옮긴 뒤의 Z 는 비어 있다");
                yield return HoldFor(0.1f, Key.F);
                Assert.Less(_stats.Mp, mp0, "F 로 스킬이 나가야 한다");
                _stats.Hp = 1;
                int count = _stats.PotionCount("potion_red");
                yield return HoldFor(0.1f, Key.Delete);
                Assert.AreEqual(count - 1, _stats.PotionCount("potion_red"), "Delete 로 물약을 마셔야 한다");
                Assert.Greater(_stats.Hp, 1);
            }
            finally
            {
                if (saved == null) PlayerPrefs.DeleteKey(KeyBindings.PrefKey); else PlayerPrefs.SetString(KeyBindings.PrefKey, saved);
                KeyBindings.Reload();
            }
        }

        [UnityTest]
        public IEnumerator LeftCtrl_Attacks_Enemy()
        {
            MakePlayer("warrior");
            _player.transform.position = new Vector3(0, 0, 0);
            var go = new GameObject("TestEnemy");
            go.transform.position = new Vector3(2f, 0, 0);       // 플레이어가 보는 +X 쪽
            var e = go.AddComponent<Enemy>();
            e.speed = 0f; e.touchDamage = 0;
            yield return null;

            Hold(Key.LeftCtrl);
            yield return null; yield return null;           // 입력 처리 후 공격이 일어난 직후(이펙트 수명 0.22초 이내)
            Assert.IsNotNull(GameObject.Find("FxSlash"), "이펙트가 나와야 한다");
            yield return HoldFor(0.2f, Key.LeftCtrl);
            Assert.Less(e.Hp, e.maxHp, "왼쪽 Ctrl 로 적이 맞아야 한다");
        }

        [UnityTest]
        public IEnumerator Invincibility_BlocksHitsForOneSecond_AndDamageIsHalved()
        {
            MakePlayer("warrior");
            yield return null;
            int hp0 = _stats.Hp;
            _stats.TakeDamage(8);
            Assert.AreEqual(hp0 - 4, _stats.Hp, "피해가 절반(8→4)이어야 한다");
            Assert.IsTrue(_stats.Invincible);

            _stats.TakeDamage(8);
            Assert.AreEqual(hp0 - 4, _stats.Hp, "무적 중에는 피해가 없어야 한다");

            yield return new WaitForSeconds(1.1f);
            Assert.IsFalse(_stats.Invincible);
            _stats.TakeDamage(8);
            Assert.AreEqual(hp0 - 8, _stats.Hp, "무적이 끝나면 다시 맞아야 한다");
        }

        [UnityTest]
        public IEnumerator GameScene_PlayerHasExactlyOneOfEachComponent()
        {
            yield return SceneManager.LoadSceneAsync("TestPlateau");
            yield return null; yield return null;
            var player = UnityEngine.Object.FindFirstObjectByType<PlayerStats>().gameObject;
            Assert.AreEqual(1, player.GetComponents<PlayerStats>().Length, "PlayerStats 는 1개여야 한다");
            Assert.AreEqual(1, player.GetComponents<PlayerCombat>().Length, "PlayerCombat 은 1개여야 한다");
            Assert.AreEqual(1, player.GetComponents<PlayerController>().Length, "PlayerController 는 1개여야 한다");
            Assert.AreEqual(1, player.GetComponents<CharacterController>().Length, "CharacterController 는 1개여야 한다");
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<PlayerStats>(FindObjectsSortMode.None).Length);
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<FollowCamera>());
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<Fantasy.UI.GameHUD>());
        }

        [UnityTest]
        public IEnumerator Screenshot_GameScene()
        {
            string path = Environment.GetEnvironmentVariable("FANTASY_SHOT");
            if (string.IsNullOrEmpty(path)) Assert.Ignore("FANTASY_SHOT 이 없어 건너뜀");

            yield return SceneManager.LoadSceneAsync("TestPlateau");
            yield return null; yield return null;
            var stats = UnityEngine.Object.FindFirstObjectByType<PlayerStats>();
            Assert.IsNotNull(stats, "게임 장면에 플레이어가 있어야 한다");
            stats.StartNew("warrior");
            var e = UnityEngine.Object.FindFirstObjectByType<Enemy>();
            e.transform.position = stats.transform.position + new Vector3(2f, -0.6f, 0);
            yield return new WaitForSeconds(0.3f);
            // 공격 직후 이펙트가 살아 있는 동안 캡처한다. (배치 모드는 WaitForEndOfFrame 을 지원하지 않는다)
            // 이펙트가 실제로 생성될 때까지 기다린다(최대 1초). 생성 직후의 모습을 찍는다.
            float limit = Time.time + 1f;
            while (GameObject.Find("FxSlash") == null && Time.time < limit) { Hold(Key.LeftCtrl); yield return null; }
            var combat = stats.GetComponent<PlayerCombat>();
            string direct = "";
            if (GameObject.Find("FxSlash") == null)
            {
                bool ok = combat.TryAttack();
                var names = new System.Text.StringBuilder();
                foreach (var p in UnityEngine.Object.FindObjectsByType<PlayerStats>(FindObjectsSortMode.None))
                    names.Append($"[{p.name} id={p.GetInstanceID()} scene={p.gameObject.scene.name}/{p.gameObject.scene.handle} ready={p.Ready} pos={p.transform.position} stats#={p.GetComponents<PlayerStats>().Length}]");
                names.Append(" roots:");
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    var sc = SceneManager.GetSceneAt(i);
                    names.Append($" <{sc.name}/{sc.handle} loaded={sc.isLoaded}:");
                    foreach (var r in sc.GetRootGameObjects()) names.Append(r.name + ",");
                    names.Append(">");
                }
                direct = $"attackCount={combat.AttackCount} next={combat.NextAttackTime:F2} {names} directTryAttack={ok} fxAfter={(GameObject.Find("FxSlash") != null)} players={UnityEngine.Object.FindObjectsByType<PlayerStats>(FindObjectsSortMode.None).Length} combats={UnityEngine.Object.FindObjectsByType<PlayerCombat>(FindObjectsSortMode.None).Length} ";
            }
            Assert.IsNotNull(GameObject.Find("FxSlash"),
                $"공격 이펙트가 생성되어야 한다 / {direct}ready={stats.Ready} dead={stats.Dead} hp={stats.Hp} combat={(combat != null)} " +
                $"combatEnabled={(combat != null && combat.enabled)} cur={(Keyboard.current == _kb ? "added" : "OTHER")} " +
                $"ctrl={_kb.leftCtrlKey.isPressed} t={Time.time:F2} class={stats.Class?.id} atk={stats.Class?.attack?.cooldown}");
            yield return null; yield return null; yield return null;
            // 배치 모드에서는 ScreenCapture 가 동작하지 않아, 카메라를 이미지로 직접 렌더링한다(IMGUI 는 포함되지 않음).
            var cam = Camera.main;
            var rt = new RenderTexture(1920, 1024, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            cam.targetTexture = null; RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            yield return HoldFor(0.6f, Key.LeftCtrl);
            Assert.IsTrue(File.Exists(path), "스크린샷이 저장되어야 한다");
        }
    }
}
