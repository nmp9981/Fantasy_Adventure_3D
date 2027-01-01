using UnityEngine;
using UnityEngine.InputSystem;
using Fantasy.Combat;

namespace Fantasy.Player
{
    /// <summary>왼쪽 Ctrl 로 기본 공격(누르고 있으면 쿨다운마다 반복). 근접은 전방 부채꼴, 원거리는 투사체(closeRange 안의 적은 휘둘러 친다). 무기를 벗으면 주먹으로 친다.</summary>
    // 주의: [RequireComponent(typeof(PlayerStats))] 를 붙이지 않는다. 장면 로드 순서에 따라 PlayerStats 가
    // 자동으로 하나 더 생겨, 이 스크립트가 직업이 정해지지 않은 쪽을 참조하게 되는 문제가 있었다.
    public class PlayerCombat : MonoBehaviour
    {
        PlayerStats _s;
        float _next;

        /// <summary>지금까지 실제로 일어난 공격 횟수. 진단과 테스트용.</summary>
        public int AttackCount { get; private set; }
        public float NextAttackTime => _next;

        void Awake() => _s = GetComponent<PlayerStats>();

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.leftCtrlKey.isPressed) TryAttack();
        }

        /// <summary>쿨다운이 지났으면 공격하고 true. 입력과 분리해 테스트할 수 있게 공개한다.</summary>
        public bool TryAttack()
        {
            if (!_s.Ready || _s.Dead || _s.Hidden || Time.time < _next) return false;
            var a = _s.Class.attack;
            _next = Time.time + a.cooldown * _s.AttackCooldownScale;
            AttackCount++;

            if (!PlayerController.SideScroll && Camera.main != null)
            {
                var f = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up);
                if (f.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(f);
            }

            string weapon = _s.WeaponKind;
            // 도끼·둔기·폴암·창은 찌르기와 베기의 무기 상수가 다르다.
            var constants = CombatRules.Constants(weapon);
            bool stab = constants.min != constants.max && Random.value < CombatRules.Values.stabChance;
            if (stab) GetComponent<HumanoidModel>()?.PlayStab(1);
            else GetComponent<HumanoidModel>()?.PlayAttack();
            Color col = Fx.Parse(a.fxColor);
            if (weapon == null) { Strike(CombatRules.Values.unarmedRange, a.hitHeight, col, stab); return true; }
            if (weapon == "dagger") { Strike(CombatRules.Values.daggerRange, a.hitHeight, col, stab); return true; }
            if (a.closeRange > 0f && SwingAtClose(a, col)) { GetComponent<HumanoidModel>()?.PlaySwing(); return true; }   // 붙은 적은 던지지 않고 휘둘러 친다
            if (a.ranged)
            {
                Vector3 muzzle = transform.position + transform.forward * 0.9f;
                // 활·석궁은 화살, 아대는 표창을 한 발 던진다. 나머지는 빛 구슬.
                var shape = weapon == "bow" || weapon == "crossbow" ? Projectile.Shape.Arrow : weapon == "claw" ? Projectile.Shape.Shuriken : Projectile.Shape.Orb;
                if (shape == Projectile.Shape.Orb) Fx.Burst(muzzle, col, 1.2f);
                else muzzle += Vector3.up * 0.2f;
                Projectile.Spawn(muzzle, transform.forward, a.range * _s.RangeScale, _s.MakeBlow(), _s, col, false, shape);
            }
            else Strike(a.range, a.hitHeight, col, stab);
            return true;
        }

        /// <summary>전방 부채꼴에서 가장 가까운 적 하나를 친다.</summary>
        void Strike(float range, float hitHeight, Color col, bool stab)
        {
            Fx.Slash(transform.position, transform.forward, range, hitHeight, col);
            var target = Enemy.Nearest(transform.position, e =>
            {
                Vector3 to = e.transform.position - transform.position;
                float dy = to.y; to.y = 0;
                return Mathf.Abs(dy) <= hitHeight * 0.5f && to.magnitude <= range && Vector3.Angle(transform.forward, to) <= 70f;
            });
            if (target != null) target.Hit(_s.MakeBlow(1f, stab), _s);
        }

        /// <summary>앞쪽에 틈이 closeRange 이하인 적이 있으면 휘둘러 치고 true.</summary>
        bool SwingAtClose(Fantasy.Data.AttackData a, Color col)
        {
            var body = GetComponent<CharacterController>();
            float myRadius = body != null ? body.radius : 0.5f;
            var target = Enemy.Nearest(transform.position, e =>
            {
                Vector3 to = e.transform.position - transform.position;
                float dy = to.y; to.y = 0;
                float gap = to.magnitude - myRadius - e.Radius;
                // 겹쳐 있으면 방향을 따지지 않는다.
                bool front = to.magnitude <= myRadius || Vector3.Dot(transform.forward, to) >= 0f;
                return Mathf.Abs(dy) <= a.hitHeight * 0.5f && gap <= a.closeRange && front;
            });
            if (target == null) return false;
            Fx.Slash(transform.position, transform.forward, 1.4f, a.hitHeight, col);
            target.Hit(_s.MakeBlow(a.closePower), _s);
            return true;
        }
    }
}
