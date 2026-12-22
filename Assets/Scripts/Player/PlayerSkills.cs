using System;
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
        PlayerStats _s;
        readonly float[] _readyAt = new float[8];

        void Awake() => _s = GetComponent<PlayerStats>();

        public int Count => _s != null && _s.Ready ? _s.Class.skills.Count : 0;
        public SkillData Get(int i) => i >= 0 && i < Count ? _s.Class.skills[i] : null;
        public bool IsUnlocked(int i) { var sk = Get(i); return sk != null && _s.Level >= sk.unlockLevel; }
        public float CooldownLeft(int i) => Mathf.Max(0f, _readyAt[i] - Time.time);

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !_s.Ready) return;
            for (int i = 0; i < Count; i++)
                if (Enum.TryParse<Key>(Get(i).key, true, out var k) && kb[k].wasPressedThisFrame)
                    TryCast(i);
        }

        /// <summary>슬롯 i 의 스킬을 시전한다. 해금·MP·쿨다운 조건이 맞으면 true. 입력과 분리해 테스트할 수 있다.</summary>
        public bool TryCast(int i)
        {
            var sk = Get(i);
            if (sk == null || _s.Dead || _s.WeaponKind == null || !IsUnlocked(i) || Time.time < _readyAt[i]) return false;
            if (!_s.SpendMp(sk.mpCost)) return false;
            _readyAt[i] = Time.time + sk.cooldown;

            GetComponent<HumanoidModel>()?.PlayAttack();
            Color col = Fx.Parse(sk.fxColor);
            int dmg = Mathf.Max(1, Mathf.RoundToInt(_s.AttackDamage() * _s.SkillPower(i)));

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
            else // "shot"
            {
                Vector3 muzzle = transform.position + transform.forward * 0.9f;
                Fx.Burst(muzzle, col, 1.4f);
                Projectile.Spawn(muzzle, transform.forward, sk.range, dmg, _s, col, sk.pierce);
            }
            return true;
        }
    }
}
