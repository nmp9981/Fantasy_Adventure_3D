using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Fantasy.Combat;
using Fantasy.Data;

namespace Fantasy.Player
{
    /// <summary>
    /// 직업별 스킬. classes.json 의 skills 순서대로 슬롯 0,1,… 이고, KeyBindings 에 배치한 키로 시전한다(물약도 같다).
    /// MP 를 소모하고, 쿨다운이 있으며, unlockLevel 이 되고 SP 로 배워야(1레벨 이상) 쓸 수 있다.
    /// </summary>
    public class PlayerSkills : MonoBehaviour
    {
        /// <summary>연달아 던지는 투사체 사이의 거리(m).</summary>
        const float ShotGap = 0.7f;
        /// <summary>할퀴기는 두 자국이 차례로 보이게 더 벌린다(m).</summary>
        const float ClawGap = 2.6f;

        PlayerStats _s;
        readonly float[] _readyAt = new float[32];

        void Awake() => _s = GetComponent<PlayerStats>();

        public int Count => _s != null && _s.Ready ? _s.Skills.Count : 0;
        public SkillData Get(int i) => i >= 0 && i < Count ? _s.Skills[i] : null;
        public bool IsUnlocked(int i) => Get(i) != null && _s.SkillUnlocked(i);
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
            int slot = _s.SkillIndex(action);
            if (slot >= 0) TryCast(slot);
            else if (KeyBindings.PotionId(action) is string id) _s.UsePotion(id);
        }

        /// <summary>슬롯 i 스킬 한 번(한 발)의 공격.</summary>
        Blow Damage(int i, SkillData sk) => Damage(sk, sk.directPower > 0f ? sk.directPower : _s.SkillPower(i));

        Blow Damage(SkillData sk, float percent)
        {
            var blow = sk.formula == "lucky" ? _s.LuckyBlow(percent) : _s.MakeBlow(percent, sk.shape == "stab");
            blow.critMultiplies = sk.critMultiplies;
            return blow;
        }

        /// <summary>슬롯 i 의 스킬을 시전한다. 해금·MP·쿨다운 조건이 맞으면 true. 입력과 분리해 테스트할 수 있다.</summary>
        public bool TryCast(int i)
        {
            var sk = Get(i);
            if (sk == null || _s.Dead || _s.WeaponKind == null || (!string.IsNullOrEmpty(sk.needWeapon) && sk.needWeapon != _s.WeaponKind) || _s.SkillLevel(i) < 1 || !IsUnlocked(i) || Time.time < _readyAt[i]) return false;
            if (sk.Passive || !sk.Allows(_s.WeaponKind) && sk.HasTable) return false;
            // 숨어 있는 동안에는 공격하지 못한다. 숨는 스킬을 다시 쓰면 풀린다.
            if (_s.Hidden && sk.type != "buff") return false;
            if (_s.Hidden && sk.Value("hide", 1) > 0f) { _s.RemoveSkillBuff(sk.buff); return true; }
            int level = _s.SkillLevel(i);
            int mpCost = sk.HasTable ? (int)sk.Value("mp", level) : sk.mpCost;
            int hpCost = sk.HasTable ? (int)sk.Value("hp", level) : sk.hpCost;
            // 가득 차 있고 주변에 언데드도 없으면 MP 를 쓰지 않는다
            if (sk.type == "heal" && _s.Hp >= _s.MaxHp && Undead(sk.radius).Count == 0) return false;
            // HP 를 쓰는 스킬로 죽지는 않는다. HP 가 모자라면 MP 도 쓰지 않는다.
            if (_s.Hp <= hpCost || !_s.SpendMp(mpCost)) return false;
            _s.Hp -= hpCost;
            _readyAt[i] = Time.time + sk.cooldown;
            Sfx.Play(sk.id);

            bool stab = sk.shape == "stab";
            if (stab) GetComponent<HumanoidModel>()?.PlayStab(sk.shots);
            else GetComponent<HumanoidModel>()?.PlayAttack();
            Color col = Fx.Parse(sk.fxColor);
            Blow dmg = Damage(i, sk);

            if (sk.type == "buff")
            {
                _s.AddSkillBuff(sk, sk.HasTable ? sk.power : _s.SkillPower(i), level);
                string look = sk.Value("pdef", level) > 0f || sk.Value("guard", level) > 0f || sk.Value("magicGuard", level) > 0f ? "guard" : sk.buff;
                SkillFx.Buff(transform, look, col);
            }
            else if (sk.type == "heal")
            {
                // 대상은 자신과 주변의 언데드(가까운 순, 합쳐 6까지). 대상이 많을수록 하나당 양이 줄어든다.
                var undead = Undead(sk.radius);
                var heal = _s.HealBlow(1 + undead.Count, _s.SkillPower(i));
                _s.Heal(Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(heal.min, heal.max, CombatRules.Roll()))));
                SkillFx.Heal(transform, col);
                foreach (var e in undead)
                {
                    Fx.Burst(e.transform.position + Vector3.up * 0.3f, col, 1.4f);
                    e.Hit(heal, _s);
                }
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
                    _s.EatMp(targets[n]);
                    _s.FinalAttack(targets[n], 1);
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
                    Blow each = n == 0 ? dmg : Damage(i, sk);
                    var shot = Projectile.Spawn(muzzle - transform.forward * (gap * n), transform.forward,
                        sk.range * _s.RangeScale + gap * n, each, _s, col, sk.pierce, shape);
                    shot.Line = n;
                    shot.Volley = volley;
                    shot.Dress(sk.fx);
                    Blow around = sk.directPower > 0f ? Damage(sk, _s.SkillPower(i)) : each;     // 주변 대상의 피해
                    int line = Mathf.Max(1, sk.shots);
                    shot.OnHit = (e, dealt) =>
                    {
                        if (!string.IsNullOrEmpty(sk.effect)) OnShotHit(sk, col, around, e, dealt);
                        _s.EatMp(e);
                        _s.FinalAttack(e, line);
                    };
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

        /// <summary>힐이 닿는 언데드. 자신까지 6 대상이므로 가까운 5마리까지다.</summary>
        System.Collections.Generic.List<Enemy> Undead(float radius)
        {
            var list = InRadius(radius).FindAll(e => e.undead);
            if (list.Count > 5) list.RemoveRange(5, list.Count - 5);
            return list;
        }

        /// <summary>추가 효과가 있는 투사체가 target 에 dealt 만큼 피해를 줬을 때.</summary>
        void OnShotHit(SkillData sk, Color col, Blow dmg, Enemy target, int dealt)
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
        void Melee(SkillData sk, Color col, Blow dmg, int slot)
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
                _s.FinalAttack(targets[n], Mathf.Max(1, sk.shots));
            }
        }

        /// <summary>팔이 뻗는 순간마다 한 번씩 찌른다. 피해 숫자는 한 줄씩 위에 쌓인다.</summary>
        IEnumerator Stabs(SkillData sk, Color col, Blow dmg, int slot, Enemy target)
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
