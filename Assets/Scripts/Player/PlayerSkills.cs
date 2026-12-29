using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Fantasy.Combat;
using Fantasy.Data;

namespace Fantasy.Player
{
    /// <summary>
    /// 직업별 스킬. classes.json 의 skills 순서대로 슬롯 0,1,… 이고 각 스킬의 key(Z, X …)로 시전한다.
    /// MP 를 소모하고, 쿨다운이 있으며, unlockLevel 이 되어야 쓸 수 있다.
    /// </summary>
    public class PlayerSkills : MonoBehaviour
    {
        /// <summary>연달아 던지는 투사체 사이의 거리(m).</summary>
        const float ShotGap = 0.7f;
        /// <summary>할퀴기는 두 자국이 차례로 보이게 더 벌린다(m).</summary>
        const float ClawGap = 2.6f;

        PlayerStats _s;
        readonly float[] _readyAt = new float[8];

        void Awake() => _s = GetComponent<PlayerStats>();

        public int Count => _s != null && _s.Ready ? _s.Class.skills.Count : 0;
        public SkillData Get(int i) => i >= 0 && i < Count ? _s.Class.skills[i] : null;
        public bool IsUnlocked(int i) { var sk = Get(i); return sk != null && _s.Level >= sk.unlockLevel && MetRequirement(sk); }

        /// <summary>선행 스킬을 해금했고 필요한 레벨에 닿았는가.</summary>
        bool MetRequirement(SkillData sk)
        {
            if (string.IsNullOrEmpty(sk.requires)) return true;
            int j = _s.Class.skills.FindIndex(k => k.id == sk.requires);
            return j >= 0 && _s.Level >= _s.Class.skills[j].unlockLevel && _s.SkillLevel(j) >= sk.requiresLevel;
        }
        public float CooldownLeft(int i) => Mathf.Max(0f, _readyAt[i] - Time.time);

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !_s.Ready) return;
            for (int i = 0; i < Count; i++)
                if (Enum.TryParse<Key>(Get(i).key, true, out var k) && kb[k].wasPressedThisFrame)
                    TryCast(i);
        }

        /// <summary>슬롯 i 스킬 한 번(한 발)의 피해.</summary>
        int Damage(int i, SkillData sk) => sk.formula == "lucky"
            ? _s.LuckyDamage(_s.SkillPower(i))
            : Mathf.Max(1, Mathf.RoundToInt(_s.AttackDamage() * _s.SkillPower(i)));

        /// <summary>슬롯 i 의 스킬을 시전한다. 해금·MP·쿨다운 조건이 맞으면 true. 입력과 분리해 테스트할 수 있다.</summary>
        public bool TryCast(int i)
        {
            var sk = Get(i);
            if (sk == null || _s.Dead || _s.WeaponKind == null || (!string.IsNullOrEmpty(sk.needWeapon) && sk.needWeapon != _s.WeaponKind) || !IsUnlocked(i) || Time.time < _readyAt[i]) return false;
            // HP 를 쓰는 스킬로 죽지는 않는다. HP 가 모자라면 MP 도 쓰지 않는다.
            if (_s.Hp <= sk.hpCost || !_s.SpendMp(sk.mpCost)) return false;
            _s.Hp -= sk.hpCost;
            _readyAt[i] = Time.time + sk.cooldown;

            bool stab = sk.shape == "stab";
            if (stab) GetComponent<HumanoidModel>()?.PlayStab();
            else GetComponent<HumanoidModel>()?.PlayAttack();
            Color col = Fx.Parse(sk.fxColor);
            int dmg = Damage(i, sk);

            if (sk.type == "burst")
            {
                Fx.Burst(transform.position + Vector3.up * 0.2f, col, sk.radius * 2f);
                float halfH = _s.Class.attack.hitHeight * 0.5f;
                foreach (var e in Enemy.All.ToArray())
                {
                    if (e.Dead) continue;
                    Vector3 d = e.transform.position - transform.position;
                    float dy = d.y; d.y = 0;
                    if (d.magnitude <= sk.radius && Mathf.Abs(dy) <= halfH) e.Hit(dmg, _s);
                }
            }
            else if (sk.type == "melee") Melee(sk, col, dmg, i);
            else // "shot"
            {
                Vector3 muzzle = transform.position + transform.forward * 0.9f;
                bool shuriken = sk.shape == "shuriken";
                bool arrow = sk.shape == "arrow", claw = sk.shape == "claw";
                float gap = claw ? ClawGap : ShotGap;
                if (shuriken || arrow) muzzle += Vector3.up * 0.2f;
                else if (!claw) Fx.Burst(muzzle, col, 1.4f);
                var shape = shuriken ? Projectile.Shape.Shuriken : arrow ? Projectile.Shape.Arrow : claw ? Projectile.Shape.Claw : Projectile.Shape.Orb;
                // 뒤의 것일수록 조금 뒤에서 출발해 차례로 맞고, 숫자는 한 줄씩 위에 쌓인다.
                var volley = new Volley();
                for (int n = 0; n < Mathf.Max(1, sk.shots); n++)
                {
                    // 발마다 피해를 따로 굴린다.
                    int each = n == 0 ? dmg : Damage(i, sk);
                    var shot = Projectile.Spawn(muzzle - transform.forward * (gap * n), transform.forward,
                        sk.range + gap * n, each, _s, col, sk.pierce, shape);
                    shot.Line = n;
                    shot.Volley = volley;
                }
            }
            return true;
        }

        /// <summary>전방 부채꼴의 적을 가까운 것부터 maxTargets 마리까지 친다. 한 마리마다 피해를 따로 굴린다.</summary>
        void Melee(SkillData sk, Color col, int dmg, int slot)
        {
            float halfH = _s.Class.attack.hitHeight * 0.5f;
            bool stab = sk.shape == "stab";
            if (!stab) Fx.Slash(transform.position, transform.forward, sk.range, _s.Class.attack.hitHeight, col);
            var targets = Enemy.All.FindAll(e =>
            {
                Vector3 to = e.transform.position - transform.position;
                float dy = to.y; to.y = 0;
                return !e.Dead && Mathf.Abs(dy) <= halfH && to.magnitude <= sk.range && Vector3.Angle(transform.forward, to) <= 70f;
            });
            targets.Sort((a, b) => (a.transform.position - transform.position).sqrMagnitude.CompareTo((b.transform.position - transform.position).sqrMagnitude));
            if (stab) { StartCoroutine(Stabs(sk, col, dmg, slot, targets.Count > 0 ? targets[0] : null)); return; }
            for (int n = 0; n < Mathf.Min(Mathf.Max(1, sk.maxTargets), targets.Count); n++)
            {
                Fx.Burst(targets[n].transform.position + Vector3.up * 0.3f, col, 1.4f);
                // 여러 번 치는 스킬은 숫자를 한 줄씩 위에 쌓는다. 중간에 죽으면 멈춘다.
                for (int h = 0; h < Mathf.Max(1, sk.shots) && !targets[n].Dead; h++)
                    targets[n].Hit(n == 0 && h == 0 ? dmg : Damage(slot, sk), _s, h);
            }
        }

        /// <summary>팔이 뻗는 순간마다 한 번씩 찌른다. 피해 숫자는 한 줄씩 위에 쌓인다.</summary>
        IEnumerator Stabs(SkillData sk, Color col, int dmg, int slot, Enemy target)
        {
            float waited = 0f;
            for (int h = 0; h < Mathf.Max(1, sk.shots); h++)
            {
                float at = h == 0 ? HumanoidModel.StabFirst : HumanoidModel.StabSecond;
                yield return new WaitForSeconds(at - waited);
                waited = at;
                if (_s.Dead) yield break;
                // 두 번째는 살짝 위를 찔러 두 자국이 겹치지 않게 한다.
                Fx.Stab(transform.position + transform.forward * 0.6f + new Vector3(0f, -0.1f + 0.22f * h, -0.3f), transform.forward, col);
                if (target == null || target.Dead) continue;
                Fx.Burst(target.transform.position + Vector3.up * 0.3f, col, 0.9f);
                target.Hit(h == 0 ? dmg : Damage(slot, sk), _s, h);
            }
        }
    }
}
