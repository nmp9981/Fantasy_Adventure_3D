using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>단순 적: 평소에는 처음 자리 주변을 돌아다니고, 가까이 오면 추적하고 접촉하면 피해. 죽으면 경험치를 주고 메소를 떨어뜨리며 잠시 뒤 부활한다.</summary>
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
        /// <summary>회피율.</summary>
        public float evasion;
        /// <summary>언데드는 힐에 피해를 입는다.</summary>
        public bool undead;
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
            knockbackDamage = m.knockback; evasion = m.evasion; undead = m.undead;
            speed = db.WorldSpeed(m, playerSpeed);
            mesoMin = db.MesoMin(m); mesoMax = db.MesoMax(m); mesoChance = m.mesoChance;
            attackRange = Mathf.Max(attackRange, db.WorldHeight(m) * 0.5f + 0.8f);
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>맞은 직후의 경직 중인가. 이동과 공격을 멈춘다.</summary>
        public bool Stunned => Time.time < _stunUntil;
        float _weakUntil, _weak, _poisonAt;
        int _poisonTick, _poisonLeft;
        PlayerStats _poisonBy;

        /// <summary>seconds 동안 공격력이 percent(0.2 = 20%)만큼 떨어진다.</summary>
        public void Weaken(float percent, float seconds) { _weak = percent; _weakUntil = Time.time + seconds; }
        /// <summary>지금 공격하면 주는 피해.</summary>
        public int AttackPower => Mathf.RoundToInt(touchDamage * (Time.time < _weakUntil ? 1f - _weak : 1f));
        /// <summary>seconds 동안 움직이지도 공격하지도 못한다.</summary>
        public void Freeze(float seconds) => _stunUntil = Mathf.Max(_stunUntil, Time.time + seconds);
        /// <summary>1초마다 tick 피해를 seconds 번 받는다.</summary>
        public void Poison(int tick, float seconds, PlayerStats by)
        {
            _poisonTick = tick; _poisonLeft = Mathf.RoundToInt(seconds); _poisonBy = by; _poisonAt = Time.time + 1f;
        }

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
            if (_poisonLeft > 0 && !Dead && Time.time >= _poisonAt)
            {
                _poisonLeft--; _poisonAt += 1f;
                TakeDamage(_poisonTick, _poisonBy, react: false);
            }
            if (Dead)
            {
                _poisonLeft = 0; _weakUntil = 0f;
                UpdateDeath();
                return;
            }
            UpdateSquash();
            UpdateKnockback();
            if (Stunned) return;

            Vector3 to = Vector3.zero;
            float d = float.MaxValue;
            if (_player != null && _player.Ready && !_player.Dead)
            {
                to = _player.transform.position - transform.position; to.y = 0;
                d = to.magnitude;
            }
            if (d > sightRange) Wander();
            else if (d > attackRange)
            {
                Step(to.normalized * speed * Time.deltaTime);
                transform.rotation = Quaternion.LookRotation(to);
            }
            else if (d <= attackRange && Time.time >= _nextAttack)
            {
                _nextAttack = Time.time + attackCooldown;
                _player.ReceiveAttack(AttackPower);
            }
        }

        Vector3 _wanderTarget; bool _wandering; float _wanderAt;

        /// <summary>처음 자리 주변의 한 곳까지 천천히 걸어가고, 잠시 쉰 뒤 다시 고른다. 모습이 있는 몬스터만 움직인다.</summary>
        void Wander()
        {
            if (_motion == null || speed <= 0f) return;
            var v = MonsterMotion.Values;
            if (!_wandering)
            {
                if (Time.time < _wanderAt) return;
                float angle = Random.value * Mathf.PI * 2f, reach = v.wanderRadius * Random.Range(0.4f, 1f);
                _wanderTarget = _home + new Vector3(Mathf.Cos(angle) * reach, 0f, Mathf.Sin(angle) * reach);
                var loader = Fantasy.World.MapLoader.Instance;
                if (loader != null && loader.Current != null)
                {
                    _wanderTarget.x = Mathf.Clamp(_wanderTarget.x, -loader.Current.halfWidth + 1f, loader.Current.halfWidth - 1f);
                    _wanderTarget.z = Mathf.Clamp(_wanderTarget.z, -loader.Current.halfDepth + 1f, loader.Current.halfDepth - 1f);
                }
                _wandering = true;
            }
            Vector3 way = _wanderTarget - transform.position; way.y = 0;
            float step = speed * v.wanderSpeed * Time.deltaTime;
            if (way.magnitude <= step)
            {
                _wandering = false;
                _wanderAt = Time.time + Random.Range(v.wanderPauseMin, v.wanderPauseMax);
                return;
            }
            if (!Step(way.normalized * step))
            {
                _wandering = false;                              // 막혔으면 잠시 뒤 다른 곳으로
                _wanderAt = Time.time + v.wanderPauseMin;
                return;
            }
            transform.rotation = Quaternion.LookRotation(way);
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

        /// <summary>플레이어의 공격 한 번. 명중·치명타를 판정하고 방어력을 적용해 피해를 준다. int 를 넘기면 그 크기의 물리 공격이다.</summary>
        public void Hit(Blow blow, PlayerStats by, int line = 0)
        {
            if (Dead) return;
            var rules = CombatRules.Values;
            bool known = by != null && by.Ready;
            int gap = known ? DamageFormula.LevelGap(level, by.Level) : 0;
            float hit = known ? DamageFormula.HitChance(by.Accuracy, DamageFormula.RequiredAccuracy(gap, evasion)) : 1f;
            if (CombatRules.Chance(1f - hit))
            {
                DamageText.ShowMiss(TextPosition + Vector3.up * (LineHeight * line), DamageKind.MissAttack);
                return;
            }
            bool crit = CombatRules.Chance(known ? by.CritChance : rules.critChance);
            float dealt = DamageFormula.Damage(blow, gap, defense, magicDefense, CombatRules.Roll());
            if (crit) dealt *= DamageFormula.CritFactor(blow, known ? by.CritDamage : rules.critMultiplier);
            TakeDamage(Mathf.Max(1, Mathf.RoundToInt(dealt)), by, crit, line);
        }

        Vector3 TextPosition => transform.position + Vector3.up * (Radius + 0.8f);
        /// <summary>피해 숫자 한 줄의 높이(m).</summary>
        const float LineHeight = 0.85f;

        /// <summary>켜져 있는 동안에는 타격 구슬을 띄우지 않는다. 자기 이펙트가 있는 스킬이 가려지지 않게 한다.</summary>
        public static bool QuietHit { get; set; }

        /// <summary>판정 없이 피해를 그대로 적용하고 숫자를 띄운다.</summary>
        public void TakeDamage(int dmg, PlayerStats by, bool crit = false, int line = 0, bool react = true)
        {
            if (Dead) return;
            DamageText.Show(TextPosition + Vector3.up * (LineHeight * line), dmg, crit ? DamageKind.Crit : DamageKind.Normal);
            Hp = Mathf.Max(0, Hp - dmg);
            _flashUntil = Time.time + 0.1f;
            var rules = CombatRules.Values;
            if (react)      // 중독 피해는 움찔하거나 밀려나지 않는다
            {
                _squashUntil = Time.time + SquashSeconds;
                _stunUntil = Mathf.Max(_stunUntil, Time.time + rules.hitStunSeconds);
                if (dmg >= knockbackDamage) Knockback(by.transform.position, rules.knockbackDistance, rules.knockbackSeconds);
            }
            if (_bar == null) _bar = EnemyHpBar.Create(transform);
            _bar.Set((float)Hp / maxHp);
            if (!QuietHit) Fx.Burst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.9f, 0.5f), 1.6f);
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
                DropEquips(ground);
                DropEtcs(ground);
                DropScrolls(ground);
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

        /// <summary>드롭 표의 장비를 하나씩 판정해, 성공한 것을 메소 뒤쪽에 늘어놓는다.</summary>
        void DropEquips(Vector3 ground)
        {
            var table = Fantasy.Data.DropTable.Values;
            int count = 0;
            foreach (var drop in table.Of(kind))
                if (CombatRules.Chance(table.Chance(drop)))
                {
                    EquipDrop.Spawn(ground + new Vector3((count % 5 - 2) * 0.6f, 0f, 0.7f + count / 5 * 0.6f), drop.id);
                    count++;
                }
        }

        /// <summary>드롭 표의 주문서를 하나씩 판정해, 장비 뒤쪽에 늘어놓는다.</summary>
        void DropScrolls(Vector3 ground)
        {
            var table = Fantasy.Data.DropTable.Values;
            int count = 0;
            foreach (var drop in table.ScrollsOf(kind))
                if (CombatRules.Chance(table.Chance(drop)))
                {
                    ScrollDrop.Spawn(ground + new Vector3((count % 5 - 2) * 0.6f, 0f, -1.3f - count / 5 * 0.6f), drop.id);
                    count++;
                }
        }

        /// <summary>몬스터의 전리품과 원석을 하나씩 판정해, 메소 앞쪽에 늘어놓는다.</summary>
        void DropEtcs(Vector3 ground)
        {
            var table = Fantasy.Data.DropTable.Values;
            int count = 0;
            foreach (var drop in table.EtcOf(kind))
                if (CombatRules.Chance(table.EtcChance(drop)))
                    EtcDrop.Spawn(ground + new Vector3((count++ - 1) * 0.6f, 0f, -0.7f), drop.id);
            foreach (var drop in table.OresOf(kind))
                if (CombatRules.Chance(table.OreChance(drop)))
                    EtcDrop.Spawn(ground + new Vector3((count++ - 1) * 0.6f, 0f, -0.7f), drop.id);
        }

        static readonly Collider[] Hits = new Collider[16];

        /// <summary>지형지물을 피해 delta 만큼 옮긴다. 비스듬히 막히면 한 축으로만 미끄러진다. 전혀 못 움직이면 false.</summary>
        bool Step(Vector3 delta)
        {
            Vector3 from = transform.position;
            foreach (var move in new[] { delta, new Vector3(delta.x, 0f, 0f), new Vector3(0f, 0f, delta.z) })
            {
                if (move.sqrMagnitude < 1e-10f || Blocked(from, from + move)) continue;
                transform.position = from + move;
                return true;
            }
            return false;
        }

        /// <summary>to 에 서면 지형지물과 겹치는가. 이미 겹쳐 있는 것은 빠져나올 수 있게 무시한다.</summary>
        bool Blocked(Vector3 from, Vector3 to)
        {
            // 큰 몬스터는 몸의 가운데 부분만 막힌다.
            float half = Mathf.Clamp(Radius * 0.6f, 0.2f, 0.9f);
            float y = _home.y - (_baseScale.y > 0f ? _baseScale.y : transform.localScale.y) * 0.5f + 0.7f;
            var extents = new Vector3(half, 0.35f, half);
            int n = Physics.OverlapBoxNonAlloc(new Vector3(to.x, y, to.z), extents, Hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            var now = new Bounds(new Vector3(from.x, y, from.z), extents * 2f);
            for (int i = 0; i < n; i++)
                if (Hits[i].TryGetComponent<Fantasy.World.Obstacle>(out _) && !Hits[i].bounds.Intersects(now)) return true;
            return false;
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
            Step(p - transform.position);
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
                _wandering = false;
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
