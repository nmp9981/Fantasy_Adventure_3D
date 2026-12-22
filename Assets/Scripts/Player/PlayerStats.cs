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
        public const string DefaultName = "모험가";
        public const int MaxNameLength = 12;
        /// <summary>캐릭터 이름. 비어 있으면 DefaultName.</summary>
        public string CharacterName { get; private set; } = DefaultName;
        public int Level = 1;
        public long CurExp;
        public int Hp, Mp;
        int _apStr, _apDex, _apInt, _apLuk;
        int[] _skillUps = new int[0];

        /// <summary>가지고 있는 메소.</summary>
        public long Meso { get; private set; }

        public void AddMeso(int amount)
        {
            if (amount > 0) Meso += amount;
        }
        /// <summary>아직 나눠 주지 않은 능력치 포인트.</summary>
        public int AbilityPoints => Db.apPerLevel * (Level - 1) - (_apStr + _apDex + _apInt + _apLuk);
        public bool Ready => Class != null;
        public bool Dead => Ready && Hp <= 0;
        public int MaxHp => Stats.hp;
        public int MaxMp => Stats.mp;

        void Awake()
        {
            Db = ClassDatabase.Load();
            Exp = ExpTable.Load(Db.maxLevel);
        }

        /// <summary>입력한 이름을 다듬는다. 앞뒤 공백을 없애고 길이를 제한하며, 비면 DefaultName.</summary>
        public static string CleanName(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength);
            return name.Length == 0 ? DefaultName : name;
        }

        public void StartNew(string classId, string characterName = null)
        {
            CharacterName = CleanName(characterName);
            Class = Db.Find(classId);
            Level = 1; CurExp = 0;
            _apStr = _apDex = _apInt = _apLuk = 0;
            _skillUps = new int[Class.skills.Count];
            Meso = 0;
            Recalc(true);
        }

        public bool LoadSaved()
        {
            var s = SaveSystem.Load();
            if (s == null || Db.Find(s.classId) == null) return false;
            ApplySave(s);
            // 저장한 맵이 지금 맵과 다르면 그 맵으로 옮긴다(화면 암전 후 저장 위치에서 시작)
            var loader = Fantasy.World.MapLoader.Instance;
            if (loader != null && !string.IsNullOrEmpty(s.mapId) && s.mapId != loader.CurrentId && Fantasy.World.MapLoader.Exists(s.mapId))
                loader.Go(s.mapId, new Vector3(s.posX, s.posY, s.posZ));
            return true;
        }

        /// <summary>저장 데이터(직업·레벨·경험치·HP/MP·위치)를 적용한다.</summary>
        public void ApplySave(PlayerSave s)
        {
            Class = Db.Find(s.classId);
            CharacterName = CleanName(s.name);
            Level = Mathf.Clamp(s.level, 1, Db.maxLevel); CurExp = s.exp;
            Meso = System.Math.Max(0L, s.meso);
            // 저장 값이 레벨로 받을 수 있는 포인트를 넘지 않게 차례로 자른다.
            int left = Db.apPerLevel * (Level - 1);
            int Take(int v) { int t = Mathf.Clamp(v, 0, left); left -= t; return t; }
            _apStr = Take(s.apStr); _apDex = Take(s.apDex); _apInt = Take(s.apInt); _apLuk = Take(s.apLuk);
            _skillUps = new int[Class.skills.Count];
            int sp = Db.skillPointsPerLevel * (Level - 1);
            for (int i = 0; s.skillUps != null && i < _skillUps.Length && i < s.skillUps.Length; i++)
            {
                _skillUps[i] = Mathf.Clamp(s.skillUps[i], 0, Mathf.Min(sp, Db.skillMaxLevel - 1));
                sp -= _skillUps[i];
            }
            Recalc(true);
            Hp = Mathf.Clamp(s.hp, 1, MaxHp); Mp = Mathf.Clamp(s.mp, 0, MaxMp);
            var cc = GetComponent<CharacterController>();
            cc.enabled = false; transform.position = new Vector3(s.posX, s.posY, s.posZ); cc.enabled = true;
        }

        /// <summary>현재 상태를 저장 데이터로 만든다. mapId 는 지금 맵 id(맵 로더가 없으면 장면 이름).</summary>
        public PlayerSave ToSave()
        {
            var p = transform.position;
            return new PlayerSave
            {
                classId = Class.id, name = CharacterName, level = Level, exp = CurExp, hp = Hp, mp = Mp,
                apStr = _apStr, apDex = _apDex, apInt = _apInt, apLuk = _apLuk,
                skillUps = (int[])_skillUps.Clone(),
                meso = Meso,
                mapId = Fantasy.World.MapLoader.Instance != null ? Fantasy.World.MapLoader.Instance.CurrentId : UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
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
            RefreshStats();
            var model = GetComponent<HumanoidModel>();
            if (model != null)
            {
                model.Apply(Fantasy.Combat.Fx.Parse(Class.attack.fxColor));
                model.Equip(Class.weapon?.kind);
            }
            if (fill) { Hp = MaxHp; Mp = MaxMp; }
        }

        void RefreshStats()
        {
            Stats = Class.StatsAt(Level);
            Stats.str += _apStr; Stats.dex += _apDex; Stats.intel += _apInt; Stats.luk += _apLuk;
        }

        /// <summary>능력치 포인트 1 을 stat("STR", "DEX", "INT", "LUK")에 쓴다. 남은 포인트가 없으면 false.</summary>
        public bool AddStat(string stat)
        {
            if (!Ready || Dead || AbilityPoints <= 0) return false;
            switch (stat)
            {
                case "STR": _apStr++; break;
                case "DEX": _apDex++; break;
                case "INT": _apInt++; break;
                case "LUK": _apLuk++; break;
                default: return false;
            }
            RefreshStats();
            return true;
        }

        /// <summary>남은 포인트를 직업의 autoAp 순서대로 모두 나눠 주고, 쓴 개수를 돌려준다.</summary>
        public int AutoAssign()
        {
            if (!Ready || Class.autoAp == null || Class.autoAp.Count == 0) return 0;
            int used = 0;
            while (AddStat(Class.autoAp[used % Class.autoAp.Count])) used++;
            return used;
        }

        /// <summary>아직 쓰지 않은 스킬 포인트.</summary>
        public int SkillPoints
        {
            get
            {
                int left = Db.skillPointsPerLevel * (Level - 1);
                foreach (int u in _skillUps) left -= u;
                return left;
            }
        }

        /// <summary>슬롯 i 스킬의 레벨(1부터).</summary>
        public int SkillLevel(int i) => i >= 0 && i < _skillUps.Length ? 1 + _skillUps[i] : 1;

        /// <summary>스킬 레벨을 반영한 위력 배율.</summary>
        public float SkillPower(int i) => Class.skills[i].power * (1f + Db.skillPowerPerLevel * (SkillLevel(i) - 1));

        /// <summary>슬롯 i 를 올릴 수 있는가: 포인트가 있고, 해금됐고, 상한 전이어야 한다.</summary>
        public bool CanRaiseSkill(int i) =>
            Ready && !Dead && i >= 0 && i < _skillUps.Length && SkillPoints > 0
            && Level >= Class.skills[i].unlockLevel && SkillLevel(i) < Db.skillMaxLevel;

        /// <summary>스킬 포인트 1 로 슬롯 i 의 레벨을 올린다.</summary>
        public bool RaiseSkill(int i)
        {
            if (!CanRaiseSkill(i)) return false;
            _skillUps[i]++;
            return true;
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

        /// <summary>몬스터의 공격 한 번. 빗나감을 판정한 뒤 피해를 받는다.</summary>
        public void ReceiveAttack(int dmg)
        {
            if (!Ready || Dead || dmg <= 0 || Invincible) return;
            if (Fantasy.Combat.CombatRules.Chance(Fantasy.Combat.CombatRules.Values.enemyMissChance))
            {
                _invincibleUntil = Time.time + InvincibleSeconds;
                Fantasy.Combat.DamageText.ShowMiss(TextPosition, Fantasy.Combat.DamageKind.MissHurt);
                return;
            }
            TakeDamage(dmg);
        }

        Vector3 TextPosition => transform.position + Vector3.up * 1.6f;

        /// <summary>피해를 받는다. 무적 중이면 무시하고, 피해를 받으면 InvincibleSeconds 동안 무적이 된다.</summary>
        public void TakeDamage(int dmg)
        {
            if (!Ready || Dead || dmg <= 0 || Invincible) return;
            int real = Mathf.Max(1, Mathf.RoundToInt(dmg * DamageTakenScale));
            Hp = Mathf.Max(0, Hp - real);
            Fantasy.Combat.DamageText.Show(TextPosition, real, Fantasy.Combat.DamageKind.Hurt);
            if (Hp > 0) _invincibleUntil = Time.time + InvincibleSeconds;
        }

        public void Respawn()
        {
            if (!Dead) return;
            Hp = Mathf.Max(1, MaxHp / 2); Mp = MaxMp / 2;      // 부활 시 HP·MP 50%
            var cc = GetComponent<CharacterController>();
            cc.enabled = false; transform.position = new Vector3(0, 1.1f, 0); cc.enabled = true;
        }

        public int AttackDamage() => DamageAt(Random.Range(0.9f, 1.1f));

        /// <summary>기본 공격 한 번의 피해 범위(치명타 제외).</summary>
        public void AttackRange(out int min, out int max) { min = DamageAt(0.9f); max = DamageAt(1.1f); }

        int DamageAt(float roll) => Mathf.Max(1, Mathf.RoundToInt(Class.MainStat(Stats) * Class.attack.power * roll));
    }
}
