using UnityEngine;
using Fantasy.Data;

namespace Fantasy.Player
{
    /// <summary>플레이어의 직업·레벨·HP/MP·경험치와 저장/불러오기.</summary>
    public class PlayerStats : MonoBehaviour
    {
        public ClassDatabase Db { get; private set; }
        public ExpTable Exp { get; private set; }
        public ClassData Class { get; private set; }
        public StatBlock Stats { get; private set; }
        public int Level = 1;
        public long CurExp;
        public int Hp, Mp;
        public bool Ready => Class != null;
        public bool Dead => Ready && Hp <= 0;
        public int MaxHp => Stats.hp;
        public int MaxMp => Stats.mp;

        void Awake()
        {
            Db = ClassDatabase.Load();
            Exp = ExpTable.Load(Db.maxLevel);
        }

        public void StartNew(string classId)
        {
            Class = Db.Find(classId);
            Level = 1; CurExp = 0;
            Recalc(true);
        }

        void Start()
        {
            // 포탈로 넘어온 경우 이전 맵의 플레이어 데이터를 이어받는다
            if (Fantasy.World.MapTransition.TryConsume(out var carried)) ApplySave(carried);
        }

        public bool LoadSaved()
        {
            var s = SaveSystem.Load();
            if (s == null || Db.Find(s.classId) == null) return false;
            // 저장한 맵이 지금 맵과 다르면 그 맵으로 가서 이어받는다
            string cur = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(s.mapId) && !string.Equals(s.mapId, cur, System.StringComparison.OrdinalIgnoreCase)
                && Fantasy.World.MapTransition.Go(s, s.mapId)) return true;
            ApplySave(s);
            return true;
        }

        /// <summary>저장 데이터(직업·레벨·경험치·HP/MP·위치)를 적용한다.</summary>
        public void ApplySave(PlayerSave s)
        {
            Class = Db.Find(s.classId);
            Level = Mathf.Clamp(s.level, 1, Db.maxLevel); CurExp = s.exp;
            Recalc(true);
            Hp = Mathf.Clamp(s.hp, 1, MaxHp); Mp = Mathf.Clamp(s.mp, 0, MaxMp);
            var cc = GetComponent<CharacterController>();
            cc.enabled = false; transform.position = new Vector3(s.posX, s.posY, s.posZ); cc.enabled = true;
        }

        /// <summary>현재 상태를 저장 데이터로 만든다. 맵 이름은 지금 장면 이름.</summary>
        public PlayerSave ToSave()
        {
            var p = transform.position;
            return new PlayerSave
            {
                classId = Class.id, level = Level, exp = CurExp, hp = Hp, mp = Mp,
                mapId = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                posX = p.x, posY = p.y, posZ = p.z
            };
        }

        public void Save()
        {
            if (!Ready) return;
            SaveSystem.Save(ToSave());
        }

        void Recalc(bool fill)
        {
            Stats = Class.StatsAt(Level);
            var model = GetComponent<HumanoidModel>();
            if (model != null) model.Apply(Fantasy.Combat.Fx.Parse(Class.attack.fxColor));
            if (fill) { Hp = MaxHp; Mp = MaxMp; }
        }

        public void AddExp(long gain)
        {
            int before = Level;
            int lv = Level; long ex = CurExp;
            Exp.AddExp(ref lv, ref ex, gain);
            Level = lv; CurExp = ex;
            if (Level != before)
            {
                Recalc(true);
                Fantasy.Combat.Fx.LevelUp(transform);
            }
        }

        float _mpAcc;

        void Update()
        {
            // MP 자연 회복: 초당 최대 MP 의 2%(최소 1)
            if (!Ready || Dead) return;
            _mpAcc += Mathf.Max(1f, MaxMp * 0.02f) * Time.deltaTime;
            int whole = (int)_mpAcc;
            if (whole > 0) { Mp = Mathf.Min(MaxMp, Mp + whole); _mpAcc -= whole; }
        }

        /// <summary>MP 가 충분하면 소모하고 true.</summary>
        public bool SpendMp(int amount)
        {
            if (!Ready || Mp < amount) return false;
            Mp -= amount;
            return true;
        }

        /// <summary>받는 피해 배율. 0.5 = 몬스터 피해 절반.</summary>
        public float DamageTakenScale = 0.5f;
        /// <summary>피격 직후 무적 시간(초).</summary>
        public float InvincibleSeconds = 1f;
        float _invincibleUntil;
        public bool Invincible => Time.time < _invincibleUntil;

        /// <summary>피해를 받는다. 무적 중이면 무시하고, 피해를 받으면 InvincibleSeconds 동안 무적이 된다.</summary>
        public void TakeDamage(int dmg)
        {
            if (!Ready || Dead || dmg <= 0 || Invincible) return;
            int real = Mathf.Max(1, Mathf.RoundToInt(dmg * DamageTakenScale));
            Hp = Mathf.Max(0, Hp - real);
            if (Hp > 0) _invincibleUntil = Time.time + InvincibleSeconds;
        }

        public void Respawn()
        {
            if (!Dead) return;
            Hp = Mathf.Max(1, MaxHp / 2); Mp = MaxMp / 2;      // 부활 시 HP·MP 50%
            var cc = GetComponent<CharacterController>();
            cc.enabled = false; transform.position = new Vector3(0, 1.1f, 0); cc.enabled = true;
        }

        public int AttackDamage() =>
            Mathf.Max(1, Mathf.RoundToInt(Class.MainStat(Stats) * Class.attack.power * Random.Range(0.9f, 1.1f)));
    }
}
