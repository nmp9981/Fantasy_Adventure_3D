using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>단순 적: 가까이 오면 추적하고 접촉하면 피해. 죽으면 경험치를 주고 잠시 뒤 부활한다.</summary>
    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        public int maxHp = 60, touchDamage = 8, expReward = 25;
        public float speed = 2.5f, sightRange = 12f, attackRange = 1.4f, attackCooldown = 1.0f, respawnDelay = 8f;

        public int Hp { get; private set; }
        public bool Dead => Hp <= 0;
        Vector3 _home; float _nextAttack, _respawnAt;
        PlayerStats _player;
        Renderer _r;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        void Start()
        {
            _home = transform.position; Hp = maxHp;
            _player = FindFirstObjectByType<PlayerStats>();
            _r = GetComponentInChildren<Renderer>();
        }

        void Update()
        {
            UpdateFlash();
            if (Dead)
            {
                if (Time.time >= _respawnAt) { Hp = maxHp; transform.position = _home; SetVisible(true); }
                return;
            }
            if (_player == null || !_player.Ready || _player.Dead) return;

            Vector3 to = _player.transform.position - transform.position; to.y = 0;
            // 횡스크롤에서는 플레이어의 레인(Z)으로 서서히 모여들고, 거리는 가로(X)만 본다.
            var pc = _player.GetComponent<PlayerController>();
            if (PlayerController.SideScroll && pc != null)
            {
                Vector3 p = transform.position;
                p.z = Mathf.MoveTowards(p.z, pc.LaneZ, speed * Time.deltaTime);
                transform.position = p;
                to.z = 0;
            }
            float d = to.magnitude;
            if (d <= sightRange && d > attackRange)
            {
                transform.position += to.normalized * speed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(to);
            }
            else if (d <= attackRange && Time.time >= _nextAttack)
            {
                _nextAttack = Time.time + attackCooldown;
                _player.TakeDamage(touchDamage);
            }
        }

        public void TakeDamage(int dmg, PlayerStats by)
        {
            if (Dead) return;
            Hp = Mathf.Max(0, Hp - dmg);
            _flashUntil = Time.time + 0.1f;
            Fx.Burst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.9f, 0.5f), 1.6f);
            if (Hp == 0)
            {
                by.AddExp(expReward);
                _respawnAt = Time.time + respawnDelay;
                SetVisible(false);
            }
        }

        void SetVisible(bool v) { if (_r != null) _r.enabled = v; }

        float _flashUntil; bool _flashing; MaterialPropertyBlock _mpb;

        /// <summary>맞은 직후 0.1초 동안 흰색으로 번쩍인다.</summary>
        void UpdateFlash()
        {
            if (_r == null) return;
            bool on = Time.time < _flashUntil;
            if (on == _flashing) return;
            _flashing = on;
            if (on) { _mpb ??= new MaterialPropertyBlock(); _mpb.SetColor("_BaseColor", Color.white); _r.SetPropertyBlock(_mpb); }
            else _r.SetPropertyBlock(null);
        }
    }
}
