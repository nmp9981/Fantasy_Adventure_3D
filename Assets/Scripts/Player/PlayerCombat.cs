using UnityEngine;
using UnityEngine.InputSystem;
using Fantasy.Combat;

namespace Fantasy.Player
{
    /// <summary>왼쪽 Ctrl 로 기본 공격(누르고 있으면 쿨다운마다 반복). 근접은 전방 부채꼴, 원거리는 투사체.</summary>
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
            if (!_s.Ready || _s.Dead || Time.time < _next) return false;
            var a = _s.Class.attack;
            _next = Time.time + a.cooldown;
            AttackCount++;

            if (!PlayerController.SideScroll && Camera.main != null)
            {
                var f = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up);
                if (f.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(f);
            }

            GetComponent<HumanoidModel>()?.PlayAttack();
            Color col = Fx.Parse(a.fxColor);
            if (a.ranged)
            {
                Vector3 muzzle = transform.position + transform.forward * 0.9f;
                // 활을 들면 화살 한 발을 활 높이에서 쏜다.
                bool arrow = _s.Class.weapon?.kind == "bow";
                if (arrow) muzzle += Vector3.up * 0.2f;
                else Fx.Burst(muzzle, col, 1.2f);
                Projectile.Spawn(muzzle, transform.forward, a.range, _s.AttackDamage(), _s, col, false, arrow);
            }
            else
            {
                Fx.Slash(transform.position, transform.forward, a.range, a.hitHeight, col);
                foreach (var e in Enemy.All.ToArray())
                {
                    if (e.Dead) continue;
                    Vector3 to = e.transform.position - transform.position;
                    float dy = to.y; to.y = 0;
                    if (Mathf.Abs(dy) <= a.hitHeight * 0.5f && to.magnitude <= a.range
                        && Vector3.Angle(transform.forward, to) <= 70f)
                        e.Hit(_s.AttackDamage(), _s);
                }
            }
            return true;
        }
    }
}
