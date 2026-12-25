using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>단순 적: 가까이 오면 추적하고 접촉하면 피해. 죽으면 경험치를 주고 메소를 떨어뜨리며 잠시 뒤 부활한다.</summary>
    public class Enemy : MonoBehaviour
    {
        public static readonly List<Enemy> All = new List<Enemy>();

        public int maxHp = 60, touchDamage = 8, expReward = 25;
        /// <summary>쓰러질 때 떨어뜨리는 메소의 범위.</summary>
        public int mesoMin = 10, mesoMax = 60;
        /// <summary>메소를 떨어뜨릴 확률.</summary>
        public float mesoChance = 1f;
        public int level = 1, mp;
        /// <summary>받는 피해에서 빼는 물리·마법 방어력.</summary>
        public int defense, magicDefense;
        /// <summary>한 번의 피해가 이 값 이상이면 밀려난다.</summary>
        public int knockbackDamage;
        /// <summary>회피율(%).</summary>
        public float evasion;
        /// <summary>쓰러질 때 물약을 떨어뜨릴 확률과 그 종류(items.json 의 id). 종류가 없으면 떨어뜨리지 않는다.</summary>
        public float potionChance;
        public string[] potions;
        /// <summary>전리품(기타 아이템)을 떨어뜨릴 확률과 그 id.</summary>
        public float etcChance;
        public string etc;
        /// <summary>몬스터 종류(맵의 monsterKind). 퀘스트의 처치 수를 세는 데 쓴다.</summary>
        public string kind;
        public float speed = 2.5f, sightRange = 12f, attackRange = 1.4f, attackCooldown = 1.0f, respawnDelay = 8f;

        public int Hp { get; private set; }
        public bool Dead => Hp <= 0;
        /// <summary>몸통의 가로 반지름(m). 맞아서 납작해진 동안에도 원래 크기를 쓴다.</summary>
        public float Radius => (_baseScale.x > 0f ? _baseScale.x : transform.localScale.x) * 0.5f;
        Vector3 _home; float _nextAttack, _respawnAt;
        PlayerStats _player;
        Renderer[] _renderers = new Renderer[0];
        MonsterMotion _motion;

        /// <summary>몬스터 종류의 능력치를 옮겨 담는다. 생성 직후(Start 전)에 부른다.</summary>
        public void Apply(Fantasy.Data.MonsterData m, Fantasy.Data.MonsterDatabase db, float playerSpeed)
        {
            kind = m.kind; level = m.level; maxHp = m.hp; mp = m.mp; expReward = m.exp;
            touchDamage = m.attack; defense = m.defense; magicDefense = m.magicDefense;
            knockbackDamage = m.knockback; evasion = m.evasion;
            speed = db.WorldSpeed(m, playerSpeed);
            mesoMin = db.MesoMin(m); mesoMax = db.MesoMax(m); mesoChance = m.mesoChance;
            attackRange = Mathf.Max(attackRange, db.WorldHeight(m) * 0.5f + 0.8f);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>맞은 직후의 경직 중인가. 이동과 공격을 멈춘다.</summary>
        public bool Stunned => Time.time < _stunUntil;
        /// <summary>머리 위 HP 바. 맞기 전에는 null.</summary>
        public EnemyHpBar HpBar => _bar;

        const float DeathSeconds = 0.25f, SquashSeconds = 0.18f;
        float _stunUntil, _squashUntil, _diedAt, _knockUntil;
        Vector3 _baseScale, _knockVelocity;
        EnemyHpBar _bar;

        void OnDestroy()
        {
            if (_bar != null) Destroy(_bar.gameObject);
        }

        void Start()
        {
            _baseScale = transform.localScale;
            _home = transform.position; Hp = maxHp;
            _player = FindFirstObjectByType<PlayerStats>();
            _renderers = GetComponentsInChildren<Renderer>();
            _motion = GetComponent<MonsterMotion>();
        }

        void Update()
        {
            UpdateFlash();
            if (Dead)
            {
                UpdateDeath();
                return;
            }
            UpdateSquash();
            UpdateKnockback();
            if (Stunned) return;
            if (_player == null || !_player.Ready || _player.Dead) return;

            Vector3 to = _player.transform.position - transform.position; to.y = 0;
            float d = to.magnitude;
            if (d <= sightRange && d > attackRange)
            {
                transform.position += to.normalized * speed * Time.deltaTime;
                transform.rotation = Quaternion.LookRotation(to);
            }
            else if (d <= attackRange && Time.time >= _nextAttack)
            {
                _nextAttack = Time.time + attackCooldown;
                _player.ReceiveAttack(touchDamage);
            }
        }

        /// <summary>조건에 맞는 살아 있는 몬스터 중 from 에서 가장 가까운 하나. 없으면 null. 한 마리만 맞히는 공격에 쓴다.</summary>
        public static Enemy Nearest(Vector3 from, System.Predicate<Enemy> fits)
        {
            Enemy best = null; float bestDistance = float.MaxValue;
            foreach (var e in All)
            {
                if (e.Dead || !fits(e)) continue;
                float distance = (e.transform.position - from).sqrMagnitude;
                if (distance < bestDistance) { best = e; bestDistance = distance; }
            }
            return best;
        }

        /// <summary>플레이어의 공격 한 번. 빗나감과 치명타를 판정한 뒤 피해를 준다.</summary>
        public void Hit(int damage, PlayerStats by, int line = 0)
        {
            if (Dead) return;
            var rules = CombatRules.Values;
            if (CombatRules.Chance(rules.attackMissChance + evasion / 100f))
            {
                DamageText.ShowMiss(TextPosition + Vector3.up * (LineHeight * line), DamageKind.MissAttack);
                return;
            }
            bool crit = CombatRules.Chance(rules.critChance);
            int raw = crit ? Mathf.RoundToInt(damage * rules.critMultiplier) : damage;
            // 마법사의 공격은 마법 방어력으로, 나머지는 물리 방어력으로 줄인다.
            int guard = by != null && by.Ready && by.Class.id == "mage" ? magicDefense : defense;
            TakeDamage(Mathf.Max(1, raw - guard), by, crit, line);
        }

        Vector3 TextPosition => transform.position + Vector3.up * (Radius + 0.8f);
        /// <summary>피해 숫자 한 줄의 높이(m).</summary>
        const float LineHeight = 0.85f;

        /// <summary>판정 없이 피해를 그대로 적용하고 숫자를 띄운다.</summary>
        public void TakeDamage(int dmg, PlayerStats by, bool crit = false, int line = 0)
        {
            if (Dead) return;
            DamageText.Show(TextPosition + Vector3.up * (LineHeight * line), dmg, crit ? DamageKind.Crit : DamageKind.Normal);
            Hp = Mathf.Max(0, Hp - dmg);
            _flashUntil = Time.time + 0.1f;
            var rules = CombatRules.Values;
            _squashUntil = Time.time + SquashSeconds;
            _stunUntil = Time.time + rules.hitStunSeconds;
            if (dmg >= knockbackDamage) Knockback(by.transform.position, rules.knockbackDistance, rules.knockbackSeconds);
            if (_bar == null) _bar = EnemyHpBar.Create(transform);
            _bar.Set((float)Hp / maxHp);
            Fx.Burst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.9f, 0.5f), 1.6f);
            if (Hp == 0)
            {
                by.AddExp(expReward);
                by.Quests.CountKill(kind);
                var ground = new Vector3(transform.position.x, _home.y - _baseScale.y * 0.5f, transform.position.z);
                if (mesoChance >= 1f || CombatRules.Chance(mesoChance))
                    MesoDrop.Spawn(ground, MesoDrop.RollAmount(mesoMin, mesoMax));
                DropPotion(ground);
                if (!string.IsNullOrEmpty(etc) && CombatRules.Chance(etcChance))
                    EtcDrop.Spawn(ground + new Vector3(-0.7f, 0f, 0f), etc);
                _respawnAt = Time.time + respawnDelay;
                _diedAt = Time.time;
                _bar.Hide();
            }
        }

        /// <summary>확률에 따라 물약 하나를 메소 옆에 떨어뜨린다.</summary>
        void DropPotion(Vector3 ground)
        {
            if (potions == null || potions.Length == 0 || !CombatRules.Chance(potionChance)) return;
            int pick = Mathf.Min(potions.Length - 1, (int)(CombatRules.Roll() * potions.Length));
            PotionDrop.Spawn(ground + new Vector3(0.7f, 0f, 0f), potions[pick]);
        }

        /// <summary>때린 쪽 반대 방향으로 짧게 밀려난다(수평).</summary>
        void Knockback(Vector3 from, float distance, float seconds)
        {
            Vector3 away = transform.position - from; away.y = 0;
            if (away.sqrMagnitude < 0.0001f || seconds <= 0f) return;
            _knockVelocity = away.normalized * (distance / seconds);
            _knockUntil = Time.time + seconds;
        }

        void UpdateKnockback()
        {
            if (Time.time >= _knockUntil) return;
            Vector3 p = transform.position + _knockVelocity * Time.deltaTime;
            var loader = Fantasy.World.MapLoader.Instance;
            if (loader != null && loader.Current != null)      // 맵 밖으로 밀려나지 않게
            {
                p.x = Mathf.Clamp(p.x, -loader.Current.halfWidth, loader.Current.halfWidth);
                p.z = Mathf.Clamp(p.z, -loader.Current.halfDepth, loader.Current.halfDepth);
            }
            transform.position = p;
        }

        /// <summary>맞으면 납작해졌다가 돌아온다.</summary>
        void UpdateSquash()
        {
            float k = Mathf.Clamp01((_squashUntil - Time.time) / SquashSeconds);   // 1 → 0
            float s = Mathf.Sin(k * Mathf.PI);
            transform.localScale = Vector3.Scale(_baseScale, new Vector3(1f + 0.25f * s, 1f - 0.3f * s, 1f + 0.25f * s));
        }

        /// <summary>쓰러지면 동작을 보인 뒤 사라지고(모습이 없으면 줄어들기만 한다), 시간이 지나면 처음 자리에서 되살아난다.</summary>
        void UpdateDeath()
        {
            if (Time.time >= _respawnAt)
            {
                Hp = maxHp; transform.position = _home; transform.localScale = _baseScale;
                _stunUntil = _squashUntil = _knockUntil = 0f;
                if (_motion != null) _motion.SetDeadTime(-1f);
                SetVisible(true);
                return;
            }
            float t = Time.time - _diedAt;
            UpdateKnockback();
            if (_motion != null)
            {
                transform.localScale = _baseScale;
                _motion.SetDeadTime(t);
                if (t >= MonsterMotion.Values.deathSeconds) SetVisible(false);
                return;
            }
            float k = Mathf.Clamp01(t / DeathSeconds);
            transform.localScale = _baseScale * (1f - k);
            if (k >= 1f) SetVisible(false);
        }

        void SetVisible(bool v) { foreach (var r in _renderers) if (r != null) r.enabled = v; }

        float _flashUntil; bool _flashing; MaterialPropertyBlock _mpb;

        /// <summary>맞은 직후 0.1초 동안 흰색으로 번쩍인다.</summary>
        void UpdateFlash()
        {
            bool on = Time.time < _flashUntil;
            if (on == _flashing) return;
            _flashing = on;
            if (on) { _mpb ??= new MaterialPropertyBlock(); _mpb.SetColor("_BaseColor", Color.white); }
            foreach (var r in _renderers) if (r != null) r.SetPropertyBlock(on ? _mpb : null);
        }
    }
}
