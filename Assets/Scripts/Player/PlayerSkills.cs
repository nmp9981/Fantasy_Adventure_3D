using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Fantasy.Combat;
using Fantasy.Data;

namespace Fantasy.Player
{
    /// <summary>
    /// 직업별 스킬. classes.json 의 skills 순서대로 슬롯 0,1,… 이고, KeyBindings 에 배치한 키로 시전한다(물약도 같다).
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

        public int Count => _s != null && _s.Ready ? _s.Skills.Count : 0;
        public SkillData Get(int i) => i >= 0 && i < Count ? _s.Skills[i] : null;
        public bool IsUnlocked(int i) { var sk = Get(i); return sk != null && _s.Level >= sk.unlockLevel && MetRequirement(sk); }

        /// <summary>선행 스킬을 해금했고 필요한 레벨에 닿았는가.</summary>
        bool MetRequirement(SkillData sk)
        {
            if (string.IsNullOrEmpty(sk.requires)) return true;
            int j = _s.Skills.FindIndex(k => k.id == sk.requires);
            return j >= 0 && _s.Level >= _s.Skills[j].unlockLevel && _s.SkillLevel(j) >= sk.requiresLevel;
        }
        public float CooldownLeft(int i) => Mathf.Max(0f, _readyAt[i] - Time.time);

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !_s.Ready || KeyBindings.Blocked) return;
            foreach (var key in KeyBindings.Bindable)
                if (kb[key].wasPressedThisFrame) Run(KeyBindings.Get(key));
        }

        /// <summary>키에 배치한 동작 하나를 한다: 스킬 시전 또는 물약 사용.</summary>
        void Run(string action)
        {
            int slot = KeyBindings.SkillSlot(action);
            if (slot >= 0) TryCast(slot);
            else if (KeyBindings.PotionId(action) is string id) _s.UsePotion(id);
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
            if (sk.type == "heal" && _s.Hp >= _s.MaxHp) return false;      // 가득 차 있으면 MP 를 쓰지 않는다
            // HP 를 쓰는 스킬로 죽지는 않는다. HP 가 모자라면 MP 도 쓰지 않는다.
            if (_s.Hp <= sk.hpCost || !_s.SpendMp(sk.mpCost)) return false;
            _s.Hp -= sk.hpCost;
            _readyAt[i] = Time.time + sk.cooldown;
            Sfx.Play(sk.id);

            bool stab = sk.shape == "stab";
            if (stab) GetComponent<HumanoidModel>()?.PlayStab(sk.shots);
            else GetComponent<HumanoidModel>()?.PlayAttack();
            Color col = Fx.Parse(sk.fxColor);
            int dmg = Damage(i, sk);

            if (sk.type == "buff")
            {
                _s.AddSkillBuff(sk, _s.SkillPower(i));
                SkillFx.Buff(transform, sk.buff, col);
            }
            else if (sk.type == "heal")
            {
                _s.Heal(Mathf.RoundToInt(_s.MaxHp * _s.SkillPower(i)));
                SkillFx.Heal(transform, col);
            }
            else if (sk.type == "debuff")
            {
                var scared = InRadius(sk.radius);
                SkillFx.Threaten(transform, sk.radius, col, scared);
                foreach (var e in scared) e.Weaken(_s.SkillPower(i), sk.seconds);
            }
            else if (sk.type == "burst")
            {
                bool bolt = sk.shape == "bolt";
                if (!bolt) Fx.Burst(transform.position + Vector3.up * 0.2f, col, sk.radius * 2f);
                var targets = InRadius(sk.radius);
                for (int n = 0; n < Mathf.Min(Mathf.Max(1, sk.maxTargets), targets.Count); n++)
                {
                    if (bolt) SkillFx.Lightning(targets[n].transform.position + Vector3.up * 0.3f, col);
                    Enemy.QuietHit = bolt;
                    targets[n].Hit(n == 0 ? dmg : Damage(i, sk), _s);
                    Enemy.QuietHit = false;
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
                else if (!claw && string.IsNullOrEmpty(sk.fx)) Fx.Burst(muzzle, col, 1.4f);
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
                    shot.Dress(sk.fx);
                    if (!string.IsNullOrEmpty(sk.effect)) shot.OnHit = (e, dealt) => OnShotHit(sk, col, each, e, dealt);
                }
            }
            return true;
        }

        /// <summary>반경 안의 살아 있는 적. 가까운 것부터.</summary>
        System.Collections.Generic.List<Enemy> InRadius(float radius)
        {
            float halfH = _s.Class.attack.hitHeight * 0.5f;
            var list = Enemy.All.FindAll(e =>
            {
                Vector3 d = e.transform.position - transform.position;
                float dy = d.y; d.y = 0;
                return !e.Dead && d.magnitude <= radius && Mathf.Abs(dy) <= halfH;
            });
            list.Sort((a, b) => (a.transform.position - transform.position).sqrMagnitude.CompareTo((b.transform.position - transform.position).sqrMagnitude));
            return list;
        }

        /// <summary>추가 효과가 있는 투사체가 target 에 dealt 만큼 피해를 줬을 때.</summary>
        void OnShotHit(SkillData sk, Color col, int dmg, Enemy target, int dealt)
        {
            switch (sk.effect)
            {
                case "poison": target.Poison(Mathf.Max(1, dealt / 4), sk.seconds, _s); break;
                case "freeze": target.Freeze(sk.seconds); break;
                case "leech": _s.Heal(Mathf.Min(Mathf.Max(1, dealt / 2), _s.MaxHp / 4)); break;
                case "splash":
                    var near = Enemy.All.FindAll(e => e != target && !e.Dead && (e.transform.position - target.transform.position).magnitude <= sk.radius);
                    for (int n = 0; n < Mathf.Min(sk.maxTargets - 1, near.Count); n++) near[n].Hit(dmg, _s);
                    break;
            }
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
                float at = HumanoidModel.StabTime(h);
                yield return new WaitForSeconds(at - waited);
                waited = at;
                if (_s.Dead) yield break;
                // 찌를 때마다 높이를 바꿔 자국이 겹치지 않게 한다.
                Fx.Stab(transform.position + transform.forward * 0.6f + Fx.Offset(0f, -0.1f + 0.22f * (h % 3), -0.3f), transform.forward, col);
                if (target == null || target.Dead) continue;
                Fx.Burst(target.transform.position + Vector3.up * 0.3f, col, 0.9f);
                target.Hit(h == 0 ? dmg : Damage(slot, sk), _s, h);
            }
        }
    }
}
