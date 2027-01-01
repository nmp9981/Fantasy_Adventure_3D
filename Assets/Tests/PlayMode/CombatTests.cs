using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Fantasy.Combat;
using Fantasy.Player;

namespace Fantasy.Tests
{
    public class CombatTests
    {
        GameObject _player;
        PlayerStats _stats;
        PlayerCombat _combat;

        void MakePlayer(string classId)
        {
            CombatRules.Roll = () => 0.99f;     // 빗나감·치명타 없이 고정
            _player = new GameObject("TestPlayer");
            _player.AddComponent<CharacterController>();
            _stats = _player.AddComponent<PlayerStats>();
            _combat = _player.AddComponent<PlayerCombat>();
            _stats.StartNew(classId);          // 플레이어는 원점에서 +Z 를 본다
            FieldHelper.Learn(_stats);
        }

        int Attacks() => _stats.Skills.FindAll(k => !k.HasTable).Count;

        void SecondJob(string jobId)
        {
            _stats.Level = 30;
            Assert.IsTrue(_stats.AdvanceSecond(jobId), jobId);
            FieldHelper.Learn(_stats);
        }

        [UnityTest]
        public IEnumerator SecondJobs_EachHasTwoCastableSkills()
        {
            MakePlayer("warrior");
            var skills = _player.AddComponent<PlayerSkills>();
            yield return null;
            var db = _stats.Db;
            int jobs = 0;
            foreach (var c in db.classes)
                foreach (var j in c.jobs ?? new System.Collections.Generic.List<Fantasy.Data.JobData>())
                {
                    _stats.StartNew(c.id);
                    FieldHelper.Learn(_stats);
                    Assert.AreEqual(2, Attacks());
                    SecondJob(j.id);
                    Assert.AreEqual(4, Attacks(), j.id);
                    if (j.id == "bandit") { _stats.Level = 30; _stats.AddEquip("dagger_doruko"); Assert.IsTrue(_stats.Equip(_stats.Bag.Count - 1)); }
                    for (int i = 2; i < 4; i++)
                    {
                        _stats.Mp = _stats.MaxMp; _stats.Hp = _stats.MaxHp / 2;
                        yield return new WaitForSeconds(1.2f);
                        _stats.Mp = _stats.MaxMp; _stats.Hp = _stats.MaxHp / 2;
                        Assert.IsTrue(skills.TryCast(i), j.id + " " + skills.Get(i).id);
                    }
                    jobs++;
                }
            Assert.AreEqual(10, jobs);
        }

        [UnityTest]
        public IEnumerator Buffs_ChangeStats_AndHealRestoresHp()
        {
            MakePlayer("warrior");
            SecondJob("spearman");
            var skills = _player.AddComponent<PlayerSkills>();
            yield return null;
            int hp = _stats.MaxHp, defense = _stats.Defense;
            Assert.IsTrue(skills.TryCast(2));                  // 하이퍼 바디
            Assert.IsTrue(skills.TryCast(3));                  // 아이언 월
            Assert.AreEqual(Mathf.RoundToInt(hp * 1.2f), _stats.MaxHp);
            Assert.AreEqual(defense + 20, _stats.Defense);

            _stats.StartNew("mage");
            FieldHelper.Learn(_stats);
            Assert.AreEqual(0, _stats.SkillBuffs.Count, "새 캐릭터에는 버프가 없다");
            SecondJob("cleric");
            yield return new WaitForSeconds(1.2f);
            _stats.Hp = _stats.MaxHp; int mp = _stats.Mp;
            Assert.IsFalse(skills.TryCast(3), "HP 가 가득 차면 힐을 쓰지 않는다");
            Assert.AreEqual(mp, _stats.Mp);
            _stats.Hp = 1;
            Assert.IsTrue(skills.TryCast(3));
            var heal = _stats.HealBlow(1, skills.Get(3).power);
            Assert.That(_stats.Hp, Is.InRange(1 + Mathf.Max(1, Mathf.FloorToInt(heal.min)), 1 + Mathf.CeilToInt(heal.max)), "INT·LUK·마력으로 정한 만큼 회복한다");
        }

        [UnityTest]
        public IEnumerator PoisonBreath_KeepsDamaging_AndThreaten_WeakensEnemies()
        {
            MakePlayer("mage");
            SecondJob("fire_poison_wizard");
            var skills = _player.AddComponent<PlayerSkills>();
            var e = MakeEnemy(new Vector3(0, 0.5f, 4f), 100000);
            yield return null;
            Assert.IsTrue(skills.TryCast(3));
            yield return new WaitForSeconds(0.6f);
            int after = e.Hp;
            Assert.Less(after, e.maxHp);
            yield return new WaitForSeconds(1.2f);
            Assert.Less(e.Hp, after, "중독 피해가 이어져야 한다");

            _stats.StartNew("warrior");
            FieldHelper.Learn(_stats);
            SecondJob("page");
            e.touchDamage = 100;
            e.transform.position = new Vector3(0, 0, 3f);
            Assert.IsTrue(skills.TryCast(2));
            Assert.AreEqual(80, e.AttackPower);
        }

        [UnityTest]
        public IEnumerator ArrowBomb_HitsNeighbours_AndDrain_Heals()
        {
            MakePlayer("archer");
            SecondJob("hunter");
            var skills = _player.AddComponent<PlayerSkills>();
            var a = MakeEnemy(new Vector3(0, 0.5f, 6f), 100000);
            var beside = MakeEnemy(new Vector3(1.8f, 0.5f, 6f), 100000);
            var apart = MakeEnemy(new Vector3(6f, 0.5f, 6f), 100000);
            yield return null;
            Assert.IsTrue(skills.TryCast(2));
            yield return new WaitForSeconds(0.8f);
            Assert.Less(a.Hp, a.maxHp);
            Assert.Less(beside.Hp, beside.maxHp, "폭발에 휘말려야 한다");
            Assert.AreEqual(apart.maxHp, apart.Hp);

            _stats.StartNew("thief");
            FieldHelper.Learn(_stats);
            SecondJob("assassin");
            _stats.Hp = 1; a.transform.position = new Vector3(0, 0.5f, 4f); beside.transform.position = new Vector3(9f, 0, 0);
            Assert.IsTrue(skills.TryCast(2));
            yield return new WaitForSeconds(0.8f);
            Assert.Greater(_stats.Hp, 1, "준 피해의 일부를 되찾는다");
        }

        Enemy MakeEnemy(Vector3 pos, int hp = 60)
        {
            var go = new GameObject("TestEnemy");
            go.transform.position = pos;
            var e = go.AddComponent<Enemy>();
            e.maxHp = hp; e.speed = 0f; e.touchDamage = 0;
            return e;
        }

        [TearDown]
        public void Cleanup()
        {
            CombatRules.Roll = CombatRules.DefaultRoll;
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (go != null) Object.DestroyImmediate(go);
        }

        [UnityTest]
        public IEnumerator Melee_HitsEnemyInFront_NotBehindOrFar()
        {
            MakePlayer("warrior");
            var front = MakeEnemy(new Vector3(0, 0, 2f));
            var behind = MakeEnemy(new Vector3(0, 0, -2f));
            var far = MakeEnemy(new Vector3(0, 0, 8f));
            yield return null;                  // Start 실행

            Assert.IsTrue(_combat.TryAttack());
            Assert.Less(front.Hp, front.maxHp, "앞의 적이 맞아야 한다");
            Assert.AreEqual(behind.maxHp, behind.Hp, "뒤의 적은 맞지 않아야 한다");
            Assert.AreEqual(far.maxHp, far.Hp, "사거리 밖의 적은 맞지 않아야 한다");
            Assert.IsNotNull(GameObject.Find("FxSlash"), "근접 이펙트가 생겨야 한다");
        }

        [UnityTest]
        public IEnumerator Melee_HitsOnlyTheNearest_AndSlashIsAtNeckHeight()
        {
            MakePlayer("warrior");
            var near = MakeEnemy(new Vector3(0, 0, 1.5f));
            var next = MakeEnemy(new Vector3(0.4f, 0, 2.2f));
            yield return null;
            Assert.IsTrue(_combat.TryAttack());
            Assert.Less(near.Hp, near.maxHp);
            Assert.AreEqual(next.maxHp, next.Hp, "한 마리만 맞는다");
            var slash = GameObject.Find("FxSlash");
            var mesh = slash.GetComponent<MeshFilter>().sharedMesh;
            Assert.AreEqual(Fantasy.Combat.Fx.SlashHeight, mesh.bounds.center.y, 0.01f, "얼굴과 몸 사이");
        }

        [UnityTest]
        public IEnumerator Melee_VerticalReach_IsHalfOfHitHeight()
        {
            MakePlayer("warrior");                       // hitHeight 3 → 위아래 1.5m
            yield return null;
            Assert.AreEqual(3f, _stats.Class.attack.hitHeight, 0.001f);
            foreach (var (y, hit) in new[] { (1.4f, true), (-1.4f, true), (1.7f, false), (-1.7f, false) })
            {
                var e = MakeEnemy(new Vector3(0, y, 2f));
                yield return null;
                Assert.IsTrue(_combat.TryAttack());
                Assert.AreEqual(hit, e.Hp < e.maxHp, $"높이 {y}m");
                Object.DestroyImmediate(e.gameObject);
                yield return new WaitForSeconds(_stats.Class.attack.cooldown + 0.05f);
            }
        }

        [UnityTest]
        public IEnumerator Ranged_ProjectileHitsEnemy_WithTrail()
        {
            MakePlayer("archer");
            var target = MakeEnemy(new Vector3(0, 0.5f, 10f));
            yield return null;

            Assert.IsTrue(_combat.TryAttack());
            var proj = GameObject.Find("Projectile");
            Assert.IsNotNull(proj, "투사체가 생겨야 한다");
            Assert.IsNotNull(proj.GetComponent<TrailRenderer>(), "꼬리 이펙트가 있어야 한다");
            yield return new WaitForSeconds(1.0f);
            Assert.Less(target.Hp, target.maxHp, "투사체가 적을 맞혀야 한다");
        }

        [UnityTest]
        public IEnumerator Mage_Projectile_HitsEnemy()
        {
            MakePlayer("mage");
            var target = MakeEnemy(new Vector3(0, 0.5f, 9f));
            yield return null;
            _combat.TryAttack();
            yield return new WaitForSeconds(1.0f);
            Assert.Less(target.Hp, target.maxHp);
        }

        [UnityTest]
        public IEnumerator Killing_GivesExp()
        {
            MakePlayer("warrior");
            var e = MakeEnemy(new Vector3(0, 0, 2f), hp: 1);
            e.expReward = 25;
            yield return null;
            _combat.TryAttack();
            Assert.IsTrue(e.Dead);
            Assert.IsTrue(_stats.Level > 1 || _stats.CurExp > 0, "경험치가 올라야 한다");
        }

        [UnityTest]
        public IEnumerator Respawn_RestoresHalfHpMp_OnlyWhenDead()
        {
            MakePlayer("warrior");
            yield return null;
            _stats.Respawn();                                   // 살아 있으면 무시
            Assert.AreEqual(_stats.MaxHp, _stats.Hp);

            _stats.TakeDamage(_stats.MaxHp * 2);
            Assert.IsTrue(_stats.Dead);
            _stats.Respawn();
            Assert.IsFalse(_stats.Dead);
            Assert.AreEqual(_stats.MaxHp / 2, _stats.Hp);
            Assert.AreEqual(_stats.MaxMp / 2, _stats.Mp);
        }

        [UnityTest]
        public IEnumerator LevelUp_SpawnsEffect()
        {
            MakePlayer("warrior");
            yield return null;
            _stats.AddExp(1);                                   // 레벨업 아님
            Assert.IsNull(GameObject.Find("FxLevelUp"));
            _stats.AddExp(_stats.Exp.NeedFor(1));               // 정확히 레벨업
            Assert.AreEqual(2, _stats.Level);
            Assert.IsNotNull(GameObject.Find("FxLevelUp"), "레벨업 이펙트가 생겨야 한다");
        }

        [UnityTest]
        public IEnumerator Humanoid_HasFrontAndBack()
        {
            MakePlayer("warrior");
            _player.AddComponent<HumanoidModel>();
            yield return null;
            var eye = GameObject.Find("Eye_L").transform;
            var hairBack = GameObject.Find("Hair_Back").transform;
            var buckle = GameObject.Find("BeltBuckle_Front").transform;
            Assert.Greater(eye.localPosition.z, 0.2f, "눈은 앞(+Z)에 있어야 한다");
            Assert.Less(hairBack.localPosition.z, 0f, "뒷머리는 뒤(-Z)에 있어야 한다");
            Assert.Greater(buckle.localPosition.z, 0.2f, "허리띠 버클은 앞에 있어야 한다");
            Assert.AreEqual(0, _player.transform.Find("Model").GetComponentsInChildren<Collider>().Length,
                "모델(자식)에 충돌체가 없어야 한다");
        }

        [UnityTest]
        public IEnumerator Camera_FindsPlayer_WhenTargetUnassigned()
        {
            MakePlayer("warrior");
            _player.AddComponent<PlayerController>();
            _player.transform.position = new Vector3(5, 1.1f, 0);
            var camGo = new GameObject("Cam");
            camGo.AddComponent<Camera>();
            camGo.AddComponent<FollowCamera>();            // target 을 비워 둔다
            yield return null; yield return null;

            Vector3 toPlayer = _player.transform.position - camGo.transform.position;
            Assert.Greater(toPlayer.magnitude, 3f, "카메라가 플레이어에서 떨어져 있어야 한다");
            Assert.Less(Vector3.Angle(camGo.transform.forward, toPlayer), 30f, "카메라가 플레이어를 향해야 한다");
            Assert.AreEqual(5f, camGo.transform.position.x, 0.5f, "옆면 시점이라 X 가 플레이어를 따라가야 한다");
        }

        [UnityTest]
        public IEnumerator Hud_FindsPlayer_WhenUnassigned()
        {
            MakePlayer("warrior");
            var hud = new GameObject("HUD").AddComponent<Fantasy.UI.GameHUD>();   // player 를 비워 둔다
            yield return null;
            Assert.IsNotNull(hud.player, "HUD 가 플레이어를 스스로 찾아야 한다");
        }

        [UnityTest]
        public IEnumerator Skill_Burst_HitsInsideRadiusOnly_AndSpendsMp()
        {
            MakePlayer("mage");              // 맞은 적이 죽으면 레벨업으로 MP 가 차므로 체력을 넉넉히 준다
            SecondJob("ice_lightning_wizard");
            var skills = _player.AddComponent<PlayerSkills>();
            var near = MakeEnemy(new Vector3(3f, 0, 0), 1000);       // 반경 4 안
            var behindNear = MakeEnemy(new Vector3(-3f, 0, 0), 1000); // 범위 스킬은 뒤쪽도 맞는다
            var far = MakeEnemy(new Vector3(7f, 0, 0));        // 반경 밖
            var high = MakeEnemy(new Vector3(2f, 2.5f, 0));    // 세로 판정(±1.5) 밖
            yield return null;

            int mp0 = _stats.Mp;
            Assert.IsTrue(skills.TryCast(3));                  // 썬더 볼트
            Assert.AreEqual(mp0 - skills.Get(3).mpCost, _stats.Mp);
            Assert.Less(near.Hp, near.maxHp);
            Assert.Less(behindNear.Hp, behindNear.maxHp);
            Assert.AreEqual(far.maxHp, far.Hp, "반경 밖은 맞지 않아야 한다");
            Assert.AreEqual(high.maxHp, high.Hp, "세로 범위 밖은 맞지 않아야 한다");
        }

        [UnityTest]
        public IEnumerator PowerStrike_HitsOnlyTheNearestEnemyInFront()
        {
            MakePlayer("warrior");           // +Z 를 본다
            var skills = _player.AddComponent<PlayerSkills>();
            var near = MakeEnemy(new Vector3(0, 0, 1.5f), 100000);
            var next = MakeEnemy(new Vector3(0, 0, 2.5f), 100000);
            var behind = MakeEnemy(new Vector3(0, 0, -1.5f), 100000);
            yield return null;

            Assert.AreEqual("power_strike", skills.Get(0).id);
            int mp0 = _stats.Mp;
            Assert.IsTrue(skills.TryCast(0));
            Assert.AreEqual(mp0 - skills.Get(0).mpCost, _stats.Mp);
            Assert.Less(near.Hp, near.maxHp);
            Assert.AreEqual(next.maxHp, next.Hp, "한 마리만 친다");
            Assert.AreEqual(behind.maxHp, behind.Hp, "뒤는 치지 않는다");
        }

        [UnityTest]
        public IEnumerator SlashBlast_HitsUpToSix_AndCostsHpAndMp()
        {
            MakePlayer("warrior");
            var skills = _player.AddComponent<PlayerSkills>();
            var front = new System.Collections.Generic.List<Enemy>();
            for (int i = 0; i < 7; i++) front.Add(MakeEnemy(new Vector3(0, 0, 1f + i * 0.3f), 100000));
            var far = MakeEnemy(new Vector3(0, 0, 6f), 100000);
            yield return null;
            _stats.Level = 2;

            var sk = skills.Get(1);
            Assert.AreEqual("slash_blast", sk.id);
            _stats.Hp = sk.hpCost; int mp0 = _stats.Mp;
            Assert.IsFalse(skills.TryCast(1), "HP 가 모자라면 쓸 수 없다");
            Assert.AreEqual(mp0, _stats.Mp);

            _stats.Hp = _stats.MaxHp;
            Assert.IsTrue(skills.TryCast(1));
            Assert.AreEqual(_stats.MaxHp - sk.hpCost, _stats.Hp);
            Assert.AreEqual(mp0 - sk.mpCost, _stats.Mp);
            for (int i = 0; i < 6; i++) Assert.Less(front[i].Hp, front[i].maxHp, i.ToString());
            Assert.AreEqual(front[6].maxHp, front[6].Hp, "일곱 번째는 맞지 않는다");
            Assert.AreEqual(far.maxHp, far.Hp);
        }

        [UnityTest]
        public IEnumerator FirstJobShots_HitOnlyOneEnemy([Values("archer", "mage")] string cls)
        {
            MakePlayer(cls);
            var skills = _player.AddComponent<PlayerSkills>();
            var a = MakeEnemy(new Vector3(0, 0.5f, 5f), 100000);
            var b = MakeEnemy(new Vector3(0, 0.5f, 7f), 100000);
            yield return null;
            _stats.Level = 2; _stats.Mp = 100;

            Assert.IsTrue(skills.TryCast(1));                  // 더블 샷 · 매직 클로
            Assert.AreEqual(2, Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None).Length);
            yield return new WaitForSeconds(1f);
            Assert.Less(a.Hp, a.maxHp);
            Assert.AreEqual(b.maxHp, b.Hp, "두 발 모두 같은 한 마리만 맞힌다");
        }

        [UnityTest]
        public IEnumerator DoubleStab_NeedsDagger()
        {
            MakePlayer("thief");                               // 아대를 끼고 시작한다
            var skills = _player.AddComponent<PlayerSkills>();
            var e = MakeEnemy(new Vector3(0, 0, 1.5f), 100000);
            yield return null;
            _stats.Level = 2; _stats.Mp = 100;

            Assert.AreEqual("double_stab", skills.Get(1).id);
            Assert.IsFalse(skills.TryCast(1), "아대로는 쓸 수 없다");
            Assert.AreEqual(100, _stats.Mp);
            Assert.AreEqual(e.maxHp, e.Hp);
        }

        [UnityTest]
        public IEnumerator DoubleStab_HitsNearestOnly_WhenArmReaches()
        {
            MakePlayer("thief");
            _stats.Level = 30;                                 // 단검 착용 레벨
            _stats.AddEquip("dagger_doruko"); Assert.IsTrue(_stats.Equip(_stats.Bag.Count - 1));
            var skills = _player.AddComponent<PlayerSkills>();
            var near = MakeEnemy(new Vector3(0, 0, 1.5f), 100000);
            var next = MakeEnemy(new Vector3(0, 0, 2.3f), 100000);
            yield return null;
            _stats.Mp = 100;

            Assert.IsTrue(skills.TryCast(1));
            Assert.AreEqual(near.maxHp, near.Hp, "팔이 뻗기 전에는 맞지 않는다");
            yield return new WaitForSeconds(0.5f);
            Assert.Less(near.Hp, near.maxHp);
            Assert.AreEqual(next.maxHp, next.Hp, "한 마리만 찌른다");
        }

        [UnityTest]
        public IEnumerator Skill_Cooldown_Mp_And_UnlockLevel_AreEnforced()
        {
            MakePlayer("mage");
            var skills = _player.AddComponent<PlayerSkills>();
            yield return null;

            Assert.IsFalse(skills.IsUnlocked(1), "레벨 1 에서는 2번 스킬이 잠겨 있어야 한다");
            Assert.IsFalse(skills.TryCast(1));

            Assert.IsTrue(skills.TryCast(0));
            Assert.IsFalse(skills.TryCast(0), "쿨다운 중에는 시전되지 않아야 한다");
            Assert.Greater(skills.CooldownLeft(0), 0f);

            yield return new WaitForSeconds(skills.Get(0).cooldown + 0.1f);
            _stats.Mp = 0;
            Assert.IsFalse(skills.TryCast(0), "MP 가 부족하면 시전되지 않아야 한다");

            _stats.Mp = _stats.MaxMp;
            _stats.Level = 2;
            Assert.IsTrue(skills.IsUnlocked(1), "레벨 2 가 되면 2번 스킬이 해금된다");
        }

        [UnityTest]
        public IEnumerator Skill_PiercingShot_HitsAllInLine_ButNormalShotStopsAtFirst()
        {
            MakePlayer("archer");
            SecondJob("crossbowman");
            var skills = _player.AddComponent<PlayerSkills>();
            var a = MakeEnemy(new Vector3(0, 0.5f, 5f));
            var b = MakeEnemy(new Vector3(0, 0.5f, 9f));
            yield return null;

            Assert.IsTrue(skills.TryCast(2));                  // 아이언 애로우
            yield return new WaitForSeconds(1.2f);
            Assert.Less(a.Hp, a.maxHp, "첫 번째 적이 맞아야 한다");
            Assert.Less(b.Hp, b.maxHp, "관통하므로 두 번째 적도 맞아야 한다");
        }

        [UnityTest]
        public IEnumerator Mp_RegeneratesOverTime()
        {
            MakePlayer("warrior");
            yield return null;
            _stats.Mp = 0;
            yield return new WaitForSeconds(1.2f);
            Assert.Greater(_stats.Mp, 0, "MP 가 자연 회복되어야 한다");
        }

        [UnityTest]
        public IEnumerator Cooldown_BlocksSecondAttack()
        {
            MakePlayer("warrior");
            MakeEnemy(new Vector3(0, 0, 2f));
            yield return null;
            Assert.IsTrue(_combat.TryAttack());
            Assert.IsFalse(_combat.TryAttack(), "쿨다운 중에는 공격되지 않아야 한다");
        }
    }
}
