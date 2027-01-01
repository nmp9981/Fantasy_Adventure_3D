using System.Collections.Generic;
using UnityEngine;
using Fantasy.Data;

namespace Fantasy.Player
{
    /// <summary>플레이어의 직업·레벨·HP/MP·경험치와 저장/불러오기.</summary>
    public partial class PlayerStats : MonoBehaviour
    {
        public ClassDatabase Db { get; private set; }
        public ExpTable Exp { get; private set; }
        public ClassData Class { get; private set; }
        public StatBlock Stats { get; private set; }
        /// <summary>2차 전직으로 고른 직업. 전직 전이면 null.</summary>
        public JobData Job { get; private set; }
        /// <summary>지금 직업의 스킬: 공격 스킬(1차 Z·X, 2차 C·V) 뒤에 1차, 2차의 패시브·버프.</summary>
        public List<SkillData> Skills { get; private set; } = new List<SkillData>();

        // 직업이 바뀔 때마다 부른다.
        void RefreshSkills()
        {
            Skills = new List<SkillData>(Class.skills);
            if (Job?.skills != null) Skills.AddRange(Job.skills);
            if (Class.extras != null) Skills.AddRange(Class.extras);
            if (Job?.extras != null) Skills.AddRange(Job.extras);
        }

        /// <summary>걸려 있는 스킬 버프 하나.</summary>
        public class SkillBuff
        {
            public SkillData data;
            public float power, until;
            public int level;
        }

        readonly List<SkillBuff> _skillBuffs = new List<SkillBuff>();
        /// <summary>남은 시간이 있는 스킬 버프.</summary>
        public IReadOnlyList<SkillBuff> SkillBuffs => _skillBuffs;

        /// <summary>스킬 버프를 건다. 같은 것을 올리는 버프는 새것으로 바뀐다.</summary>
        public void AddSkillBuff(SkillData sk, float power, int level = 1)
        {
            _skillBuffs.RemoveAll(k => k.data.buff == sk.buff);
            float seconds = sk.HasTable ? sk.Value("seconds", level) : sk.seconds;
            _skillBuffs.Add(new SkillBuff { data = sk, power = power, level = level, until = Time.time + seconds });
        }

        public void RemoveSkillBuff(string stat) => _skillBuffs.RemoveAll(k => k.data.buff == stat);

        /// <summary>걸려 있는 버프들의 key 값 합.</summary>
        public float BuffValue(string key)
        {
            float total = 0f;
            foreach (var k in _skillBuffs) if (Time.time < k.until) total += k.data.Value(key, k.level);
            return total;
        }

        /// <summary>배운 패시브 중 지금 무기에 통하는 것의 key 값 합.</summary>
        public float PassiveValue(string key)
        {
            float total = 0f;
            for (int i = 0; i < Skills.Count; i++)
                if (Skills[i].Passive && Skills[i].Allows(WeaponKind)) total += Skills[i].Value(key, SkillLevel(i));
            return total;
        }

        /// <summary>다크 사이트처럼 숨은 상태. 공격받지 않고 공격하지 못한다.</summary>
        public bool Hidden => BuffValue("hide") > 0f;

        /// <summary>사정거리 패시브의 배율. 원작 값 400 을 지금 사거리만큼으로 본다.</summary>
        public float RangeScale => 1f + PassiveValue("range") / 400f;

        /// <summary>크리티컬 확률. 패시브는 기본 확률에 더한다.</summary>
        public float CritChance => Fantasy.Combat.CombatRules.Values.critChance + PassiveValue("critChance") / 100f;

        float BuffPower(string stat)
        {
            float total = 0f;
            foreach (var k in _skillBuffs) if (k.data.buff == stat && Time.time < k.until) total += k.power;
            return total;
        }

        /// <summary>기본 공격 간격에 곱하는 배율(부스터).</summary>
        public float AttackCooldownScale => 1f - BuffPower("booster");

        /// <summary>HP 를 회복한다.</summary>
        public void Heal(int amount) { if (Ready && !Dead) Hp = Mathf.Min(MaxHp, Hp + Mathf.Max(0, amount)); }
        /// <summary>화면에 보이는 직업 이름.</summary>
        public string JobName => Job != null ? Job.name : Class.name;
        /// <summary>전직 차수. 초보자는 0.</summary>
        public int Tier => !Ready || Class.id == Db.startClass ? 0 : Job == null ? 1 : 2;
        /// <summary>지금 전직할 수 있는가.</summary>
        public bool CanAdvance => Ready && !Dead &&
            (Tier == 0 ? Level >= Db.LowestFirstJobLevel : Tier == 1 && Level >= Db.secondJobLevel);
        public const string DefaultName = "모험가";
        public const int MaxNameLength = 12;
        /// <summary>캐릭터 이름. 비어 있으면 DefaultName.</summary>
        public string CharacterName { get; private set; } = DefaultName;
        public int Level = 1;
        public long CurExp;
        public int Hp, Mp;
        int _apStr, _apDex, _apInt, _apLuk;
        readonly System.Collections.Generic.Dictionary<string, int> _skillLevels = new System.Collections.Generic.Dictionary<string, int>();

        public ItemDatabase Items { get; private set; }
        /// <summary>받은 퀘스트와 진행.</summary>
        public QuestLog Quests { get; private set; }
        readonly List<ItemData> _bag = new List<ItemData>();
        readonly Dictionary<string, ItemData> _equipped = new Dictionary<string, ItemData>();

        /// <summary>가방에 든(착용하지 않은) 장비.</summary>
        public IReadOnlyList<ItemData> Bag => _bag;
        /// <summary>slot("WEAPON", "CAP" …)에 착용 중인 장비. 없으면 null.</summary>
        public ItemData Equipped(string slot) => _equipped.TryGetValue(slot, out var item) ? item : null;
        /// <summary>착용 중인 무기의 모양. 무기를 벗었으면 null.</summary>
        public string WeaponKind => Equipped("WEAPON")?.weaponKind;

        /// <summary>조건이 모자라 착용하지 못한 장비. 안내창을 닫으면 null.</summary>
        public ItemData Refused { get; private set; }

        public void DismissRefusal() => Refused = null;

        /// <summary>레벨과 능력치가 장비의 착용 조건을 채우는가.</summary>
        public bool MeetsRequirements(ItemData item) =>
            Ready && Level >= item.reqLevel && Stats.str >= item.reqStr && Stats.dex >= item.reqDex
            && Stats.intel >= item.reqInt && Stats.luk >= item.reqLuk;

        /// <summary>물리방어력: (3×STR + DEX) / 9 + 장비 물리방어력. 능력치는 장비를 더한 총합이다.</summary>
        public int Defense => (Ready ? (3 * Stats.str + Stats.dex) / 9 : 0) + Sum(i => i.defense) + Buff(p => p.defense) + Mathf.RoundToInt(BuffPower("defense") * 100f + BuffValue("pdef"));
        /// <summary>마법방어력: INT + 장비 마법방어력.</summary>
        public int MagicDefense => (Ready ? Stats.intel : 0) + Sum(i => i.magicDefense) + Buff(p => p.magicDefense) + Mathf.RoundToInt(BuffValue("mdef"));
        /// <summary>마력: INT + 장비 마력.</summary>
        public int MagicPower => Stats.intel + EquipMagicAttack + Buff(p => p.magicAttack) + Mathf.RoundToInt(BuffValue("matk"));
        /// <summary>명중률: 궁수·도적은 DEX×0.6 + LUK×0.3, 그 밖은 DEX×0.8 + LUK×0.5. 여기에 장비·버프 명중률.</summary>
        public float Accuracy => (Class != null && (Class.attack.mainStat == "dex" || Class.attack.mainStat == "luk")
            ? 0.6f * Stats.dex + 0.3f * Stats.luk : 0.8f * Stats.dex + 0.5f * Stats.luk) + Sum(i => i.accuracy) + Buff(p => p.accuracy) + PassiveValue("acc") + BuffValue("acc");
        /// <summary>회피율: DEX×0.25 + LUK×0.5. 여기에 장비·버프 회피율.</summary>
        public float Evasion => 0.25f * Stats.dex + 0.5f * Stats.luk + Sum(i => i.evasion) + Buff(p => p.evasion) + PassiveValue("eva") + BuffValue("eva");
        /// <summary>손재주: 네 능력치 합 / 4.</summary>
        public int Handicraft => (Stats.str + Stats.dex + Stats.intel + Stats.luk) / 4;
        /// <summary>총 공격력: 장비(무기·장갑) 공격력에, 아대를 끼면 표창 공격력을 더한다.</summary>
        public int TotalAttack => EquipAttack + Buff(p => p.attack) + (WeaponKind == "claw" ? StarAttack : 0);

        /// <summary>지금 쓰는 표창: 가방에 있고 레벨이 되는 것 중 가장 센 것. 없으면 null.</summary>
        public ItemData Star
        {
            get
            {
                ItemData best = null;
                foreach (var item in _bag)
                    if (item.slot == "STAR" && Level >= item.reqLevel && (best == null || item.attack > best.attack)) best = item;
                return best;
            }
        }

        /// <summary>표창 공격력. 가진 표창이 없어도 기본 표창(combat.json 의 shurikenAttack)은 던진다.</summary>
        public int StarAttack => Mathf.Max(Fantasy.Combat.CombatRules.Values.shurikenAttack, Star?.attack ?? 0);
        public int EquipAttack => Sum(i => i.attack);
        public int EquipMagicAttack => Sum(i => i.magicAttack);

        int Sum(System.Func<ItemData, int> value)
        {
            int total = 0;
            foreach (var item in _equipped.Values) total += value(item);
            return total;
        }

        /// <summary>가방의 index 번째 장비를 착용한다. 같은 부위에 입고 있던 것은 그 자리로 돌아온다.</summary>
        public bool Equip(int index)
        {
            if (!Ready || Dead || index < 0 || index >= _bag.Count) return false;
            var item = _bag[index];
            if (item.slot == "STAR") return false;          // 표창은 착용하지 않고 가방에서 바로 쓴다
            if (!MeetsRequirements(item)) { Refused = item; return false; }
            if (!item.Fits(Class.id)) return false;
            // 같은 부위의 것과 함께 입을 수 없는 것을 벗어 가방에 돌려놓는다. 넣을 자리가 모자라면 착용하지 않는다.
            var off = new List<ItemData>();
            var old = Equipped(item.slot);
            if (old != null) off.Add(old);
            off.AddRange(Conflicts(item));
            if (_bag.Count - 1 + off.Count > Items.bagSize) return false;
            foreach (var other in off) _equipped.Remove(other.slot);
            _equipped[item.slot] = item;
            _bag.RemoveAt(index);
            _bag.InsertRange(index, off);
            OnEquipmentChanged();
            return true;
        }

        // 다른 부위지만 item 과 함께 입을 수 없는 착용 장비: 한벌옷과 상·하의, 두손 무기와 방패.
        IEnumerable<ItemData> Conflicts(ItemData item)
        {
            foreach (var other in _equipped.Values)
                if ((item.slot == "OVERALL" && (other.slot == "CLOTHES" || other.slot == "PANTS"))
                    || (other.slot == "OVERALL" && (item.slot == "CLOTHES" || item.slot == "PANTS"))
                    || (item.slot == "SHIELD" && other.slot == "WEAPON" && other.twoHanded)
                    || (item.slot == "WEAPON" && item.twoHanded && other.slot == "SHIELD"))
                    yield return other;
        }

        /// <summary>slot 의 장비를 벗어 가방에 넣는다. 가방이 가득 차면 벗지 않는다.</summary>
        public bool Unequip(string slot)
        {
            var item = Equipped(slot);
            if (!Ready || Dead || item == null || _bag.Count >= Items.bagSize) return false;
            _equipped.Remove(slot);
            _bag.Add(item);
            OnEquipmentChanged();
            return true;
        }

        void OnEquipmentChanged()
        {
            RefreshStats();
            Hp = Mathf.Min(Hp, MaxHp); Mp = Mathf.Min(Mp, MaxMp);      // 최대치를 올려 주던 장비를 벗었을 때
            var model = GetComponent<HumanoidModel>();
            if (model != null) RefreshLook(model);
        }

        /// <summary>착용 중인 무기와 방어구를 캐릭터 모습에 반영한다.</summary>
        void RefreshLook(HumanoidModel model)
        {
            model.Equip(WeaponKind, Equipped("WEAPON"));
            model.Wear(Equipped);
        }

        /// <summary>처음 장비: 직업 무기는 착용하고, 방어구는 가방에 넣는다.</summary>
        void GiveStartItems()
        {
            _bag.Clear(); _equipped.Clear();
            var weapon = Items.items.Find(i => i.slot == "WEAPON" && i.classId == Class.id);
            if (weapon != null) _equipped["WEAPON"] = weapon;
            foreach (var id in Items.startArmor)
            {
                var item = Items.Find(id);
                if (item != null) _bag.Add(item);
            }
        }

        void LoadItems(PlayerSave s)
        {
            if (!s.hasItems) { GiveStartItems(); return; }
            _bag.Clear(); _equipped.Clear();
            for (int i = 0; s.equipped != null && i < s.equipped.Length; i++)
            {
                var item = Restore(Items.Find(s.equipped[i]), s.equippedUpgrades, i);
                if (item != null && item.Fits(Class.id) && Equipped(item.slot) == null) _equipped[item.slot] = item;
            }
            for (int i = 0; s.bag != null && i < s.bag.Length; i++)
            {
                var item = Restore(Items.Find(s.bag[i]), s.bagUpgrades, i);
                if (item != null && _bag.Count < Items.bagSize) _bag.Add(item);
            }
        }

        readonly List<PotionStack> _potions = new List<PotionStack>();
        /// <summary>가방의 물약. 다 마신 칸은 없어진다.</summary>
        public IReadOnlyList<PotionStack> Potions => _potions;

        /// <summary>가방에 남은 id 물약의 수.</summary>
        public int PotionCount(string id) => _potions.Find(k => k.data.id == id)?.count ?? 0;

        /// <summary>id 물약을 하나 쓴다. 가방에 없으면 false.</summary>
        public bool UsePotion(string id) => UsePotion(_potions.FindIndex(k => k.data.id == id));

        /// <summary>index 번째 소비 아이템을 하나 쓴다. 효과가 없을 상황(가득 참, 마을에서 귀환)이면 쓰지 않는다.</summary>
        public bool UsePotion(int index)
        {
            if (!Ready || Dead || index < 0 || index >= _potions.Count) return false;
            var stack = _potions[index];
            var data = stack.data;
            if (data.returnTown)
            {
                if (!ReturnToTown()) return false;
            }
            else
            {
                int hp = data.hp + MaxHp * data.hpPercent / 100, mp = data.mp + MaxMp * data.mpPercent / 100;
                bool needHp = hp > 0 && Hp < MaxHp, needMp = mp > 0 && Mp < MaxMp;
                bool buff = false;
                foreach (var _ in data.Buffs()) buff = true;
                if (!needHp && !needMp && !buff) return false;
                Hp = Mathf.Min(MaxHp, Hp + hp);
                Mp = Mathf.Min(MaxMp, Mp + mp);
                if (buff) AddBuff(data);
                Fantasy.Combat.Fx.Burst(transform.position + Vector3.up * 0.4f,
                    buff ? new Color(1f, 0.85f, 0.35f) : needHp ? new Color(1f, 0.45f, 0.45f) : new Color(0.45f, 0.65f, 1f), 1.4f);
            }
            if (--stack.count <= 0) _potions.Remove(stack);
            return true;
        }

        bool ReturnToTown()
        {
            var loader = Fantasy.World.MapLoader.Instance;
            var world = WorldMapData.Load();
            if (loader == null || world == null) return false;
            var town = world.NearestTown(loader.CurrentId);
            if (town == null || town == loader.CurrentId) return false;
            loader.Go(town);
            return true;
        }

        /// <summary>걸려 있는 버프 하나.</summary>
        public class ActiveBuff
        {
            public PotionData data;
            public float until;
        }

        readonly List<ActiveBuff> _buffs = new List<ActiveBuff>();
        /// <summary>남은 시간이 있는 버프.</summary>
        public IReadOnlyList<ActiveBuff> Buffs => _buffs;

        // 같은 능력을 올리는 버프는 겹치지 않고 새것으로 바뀐다.
        void AddBuff(PotionData data)
        {
            var stats = new HashSet<string>();
            foreach (var (stat, _) in data.Buffs()) stats.Add(stat);
            _buffs.RemoveAll(k => { foreach (var (stat, _) in k.data.Buffs()) if (stats.Contains(stat)) return true; return false; });
            _buffs.Add(new ActiveBuff { data = data, until = Time.time + data.seconds });
        }

        /// <summary>시간이 지난 버프를 없앤다. 죽으면 모두 사라진다.</summary>
        public void ExpireBuffs(float now)
        {
            if (Dead) { _buffs.Clear(); _skillBuffs.Clear(); }
            else
            {
                _buffs.RemoveAll(k => now >= k.until);
                _skillBuffs.RemoveAll(k => now >= k.until);
            }
        }

        int Buff(System.Func<PotionData, int> value)
        {
            int total = 0;
            foreach (var k in _buffs) if (Time.time < k.until) total += value(k.data);
            return total;
        }

        /// <summary>장비가 올려 주는 점프력(%).</summary>
        public int JumpBonus => Sum(i => i.jump);

        /// <summary>버프로 오른 이동속도(%).</summary>
        public int SpeedBonus => Sum(i => i.speed) + Buff(p => p.speed) + Mathf.RoundToInt(BuffPower("speed") * 100f - BuffValue("slow"));

        /// <summary>화면에 띄울 획득 알림.</summary>
        public LootFeed Feed { get; } = new LootFeed();

        /// <summary>장비 가방에 빈 칸이 있는가.</summary>
        public bool HasBagRoom => _bag.Count < Items.bagSize;

        /// <summary>장비 하나를 얻는다. 모르는 id 이거나 가방이 가득 차면 false.</summary>
        public bool AddEquip(string id)
        {
            var item = Items.Find(id);
            if (item == null || !HasBagRoom) return false;
            _bag.Add(item);
            Feed.Add($"아이템을 얻었습니다 ({item.name})", Time.time);
            return true;
        }

        /// <summary>물약 하나를 얻는다. 가방에 넣고 알림을 띄운다.</summary>
        public bool AddPotion(string id)
        {
            if (!PutPotion(id)) return false;
            Feed.Add($"아이템을 얻었습니다 ({Items.FindPotion(id).name})", Time.time);
            return true;
        }

        // 산 물약은 얻은 것이 아니므로 알림 없이 넣는다. 같은 물약이 있으면 개수만 늘린다.
        bool PutPotion(string id)
        {
            var data = Items.FindPotion(id);
            if (data == null) return false;
            var stack = _potions.Find(k => k.data.id == id);
            if (stack != null) stack.count++;
            else _potions.Add(new PotionStack { data = data, count = 1 });
            return true;
        }

        void GiveStartPotions()
        {
            _potions.Clear();
            foreach (var data in Items.potions)
                if (data.startCount > 0) _potions.Add(new PotionStack { data = data, count = data.startCount });
        }

        void LoadPotions(PlayerSave s)
        {
            if (!s.hasPotions) { GiveStartPotions(); return; }
            _potions.Clear();
            for (int i = 0; s.potions != null && s.potionCounts != null && i < s.potions.Length && i < s.potionCounts.Length; i++)
            {
                var data = Items.FindPotion(s.potions[i]);
                if (data != null && s.potionCounts[i] > 0) _potions.Add(new PotionStack { data = data, count = s.potionCounts[i] });
            }
        }

        readonly List<EtcStack> _etcs = new List<EtcStack>();
        /// <summary>가방의 전리품(기타 아이템).</summary>
        public IReadOnlyList<EtcStack> Etcs => _etcs;

        /// <summary>전리품 하나를 가방에 넣는다. 같은 것이 있으면 개수만 늘린다.</summary>
        public bool AddEtc(string id)
        {
            var data = Items.FindEtc(id);
            if (data == null) return false;
            var stack = _etcs.Find(k => k.data.id == id);
            if (stack != null) stack.count++;
            else _etcs.Add(new EtcStack { data = data, count = 1 });
            Feed.Add($"아이템을 얻었습니다 ({data.name})", Time.time);
            return true;
        }

        /// <summary>index 번째 전리품을 count 개 판다. 가진 수보다 많이는 팔 수 없다.</summary>
        public bool SellEtc(int index, int count = 1)
        {
            if (!Ready || Dead || index < 0 || index >= _etcs.Count) return false;
            var stack = _etcs[index];
            if (count < 1 || count > stack.count) return false;
            Meso += (long)SellPrice(stack.data.price) * count;
            if ((stack.count -= count) <= 0) _etcs.RemoveAt(index);
            return true;
        }

        // 전리품이 없던 저장 파일은 빈 목록이 된다.
        void LoadEtcs(PlayerSave s)
        {
            _etcs.Clear();
            for (int i = 0; s.etcs != null && s.etcCounts != null && i < s.etcs.Length && i < s.etcCounts.Length; i++)
            {
                var data = Items.FindEtc(s.etcs[i]);
                if (data != null && s.etcCounts[i] > 0) _etcs.Add(new EtcStack { data = data, count = s.etcCounts[i] });
            }
        }

        /// <summary>가지고 있는 메소.</summary>
        public long Meso { get; private set; }

        public void AddMeso(int amount)
        {
            if (amount <= 0) return;
            Meso += amount;
            Feed.Add($"메소를 얻었습니다 (+{amount})", Time.time);
        }
        /// <summary>상점이 내 직업에게 파는 물건. 다른 직업 전용 장비는 뺀다.</summary>
        public List<ShopGoods> ShopStock()
        {
            var goods = new List<ShopGoods>();
            foreach (var id in Items.shopStock)
            {
                var potion = Items.FindPotion(id);
                var item = Items.Find(id);
                var scroll = Fantasy.Data.ScrollDatabase.Values.Find(id);
                if (scroll != null)
                {
                    if (SellsToMe(scroll)) goods.Add(new ShopGoods { id = id, name = scroll.name, icon = scroll.icon, price = scroll.price });
                }
                else if (potion != null) goods.Add(new ShopGoods { id = id, name = potion.name, icon = potion.icon, price = potion.price });
                else if (item != null && item.Fits(Class.id)) goods.Add(new ShopGoods { id = id, name = item.name, icon = item.icon, price = item.price });
            }
            return goods;
        }

        /// <summary>물건 하나를 산다. 못 사면 reason 에 까닭을 담는다.</summary>
        public bool Buy(string id, out string reason) => Buy(id, 1, out reason);

        /// <summary>물건을 count 개 산다. 장비는 하나씩만 산다. 값이 모자라면 하나도 사지 않는다.</summary>
        public bool Buy(string id, int count, out string reason)
        {
            reason = "";
            var goods = Ready && !Dead ? ShopStock().Find(g => g.id == id) : null;
            if (goods == null) { reason = "살 수 없는 물건입니다"; return false; }
            var item = Items.Find(id);
            if (count < 1 || (item != null && count > 1)) { reason = "살 수 없는 수량입니다"; return false; }
            long total = (long)goods.price * count;
            if (Meso < total) { reason = "메소가 부족합니다"; return false; }
            if (item != null && _bag.Count >= Items.bagSize) { reason = "장비 가방이 가득 찼습니다"; return false; }
            Meso -= total;
            if (item != null) _bag.Add(item);
            else if (!PutScroll(id, count)) for (int i = 0; i < count; i++) PutPotion(id);
            return true;
        }

        /// <summary>살 때 값이 price 인 물건을 팔면 받는 메소.</summary>
        public int SellPrice(int price) => Mathf.FloorToInt(price * Items.sellRate);

        /// <summary>가방의 index 번째 장비를 판다. 착용 중인 장비는 가방에 없으므로 팔 수 없다.</summary>
        public bool SellItem(int index)
        {
            if (!Ready || Dead || index < 0 || index >= _bag.Count) return false;
            Meso += SellPrice(_bag[index].price);
            _bag.RemoveAt(index);
            return true;
        }

        /// <summary>index 번째 물약을 count 개 판다. 가진 수보다 많이는 팔 수 없다.</summary>
        public bool SellPotion(int index, int count = 1)
        {
            if (!Ready || Dead || index < 0 || index >= _potions.Count) return false;
            var stack = _potions[index];
            if (count < 1 || count > stack.count) return false;
            Meso += (long)SellPrice(stack.data.price) * count;
            if ((stack.count -= count) <= 0) _potions.RemoveAt(index);
            return true;
        }

        /// <summary>아직 나눠 주지 않은 능력치 포인트.</summary>
        public int AbilityPoints => Db.apPerLevel * (Level - 1) - (_apStr + _apDex + _apInt + _apLuk);
        public bool Ready => Class != null;
        public bool Dead => Ready && Hp <= 0;
        public int MaxHp => Mathf.RoundToInt(Stats.hp * (1f + BuffPower("hp")));
        public int MaxMp => Mathf.RoundToInt(Stats.mp * (1f + BuffPower("hp")));

        void Awake()
        {
            Db = ClassDatabase.Load();
            Exp = ExpTable.Load(Db.maxLevel);
            Items = ItemDatabase.Load();
            Quests = new QuestLog(this, QuestDatabase.Load());
            gameObject.AddComponent<PlayerGhost>();
        }

        /// <summary>입력한 이름을 다듬는다. 앞뒤 공백을 없애고 길이를 제한하며, 비면 DefaultName.</summary>
        public static string CleanName(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length > MaxNameLength) name = name.Substring(0, MaxNameLength);
            return name.Length == 0 ? DefaultName : name;
        }

        /// <summary>새 캐릭터: 초보자로 시작 마을에서 시작한다.</summary>
        public void CreateCharacter(string characterName)
        {
            SaveSystem.Current = -1;
            StartNew(Db.startClass, characterName);
            Level = Db.startLevel;
            Recalc(true);
            var loader = Fantasy.World.MapLoader.Instance;
            if (loader != null) loader.Load(Db.startMap);
        }

        /// <summary>
        /// 1차 전직. 직업 무기를 받고 능력치를 다시 나눈다:
        /// 부스탯 8, 주·부스탯이 아닌 것은 4, 지금까지 받은 나머지는 모두 주스탯.
        /// </summary>
        public bool AdvanceFirst(string classId)
        {
            var next = Db.Find(classId);
            if (Tier != 0 || !CanAdvance || next == null || next.id == Db.startClass || Level < Db.FirstJobLevel(next)) return false;
            Grow();
            var old = Class;
            Class = next;
            Add(next.advance);
            _apStr = _apDex = _apInt = _apLuk = 0;
            int points = AbilityPoints;
            switch (Class.attack.mainStat)
            {
                case "dex": _apDex = points; break;
                case "intel": _apInt = points; break;
                case "luk": _apLuk = points; break;
                default: _apStr = points; break;
            }
            Job = null;
            RefreshSkills();
            _skillLevels.Clear();
            _bag.RemoveAll(i => i.classId == old.id);
            var held = Equipped("WEAPON");
            if (held != null && !held.Fits(Class.id)) _equipped.Remove("WEAPON");
            var weapon = Items.items.Find(i => i.slot == "WEAPON" && i.classId == Class.id);
            if (weapon != null)
            {
                foreach (var other in new List<ItemData>(Conflicts(weapon)))
                {
                    _equipped.Remove(other.slot);
                    _bag.Add(other);
                }
                _equipped["WEAPON"] = weapon;
            }
            Recalc(true);
            Fantasy.Combat.Fx.LevelUp(transform);
            return true;
        }

        /// <summary>2차 전직: 지금 직업의 세부 직업을 고른다.</summary>
        public bool AdvanceSecond(string jobId)
        {
            var next = Ready ? Class.jobs?.Find(j => j.id == jobId) : null;
            if (Tier != 1 || !CanAdvance || next == null) return false;
            Grow();
            Job = next;
            Add(next.advance);
            RefreshSkills();
            Recalc(true);
            Fantasy.Combat.Fx.LevelUp(transform);
            return true;
        }

        public void StartNew(string classId, string characterName = null)
        {
            CharacterName = CleanName(characterName);
            Class = Db.Find(classId);
            Job = null;
            RefreshSkills();
            _skillBuffs.Clear();
            Level = 1; CurExp = 0;
            _apStr = _apDex = _apInt = _apLuk = 0;
            _skillLevels.Clear();
            Meso = 0;
            ReplayGrowth();
            GiveStartItems();
            GiveStartPotions();
            _scrolls.Clear();
            _buffs.Clear();
            _etcs.Clear();
            Quests.Clear();
            Feed.Clear();
            Refused = null;
            Recalc(true);
        }

        /// <summary>저장한 index 번째 캐릭터로 시작한다.</summary>
        public bool LoadCharacter(int index)
        {
            SaveSystem.Current = index;
            return LoadSaved();
        }

        public bool LoadSaved()
        {
            var s = SaveSystem.Load();
            if (s == null || Db.Find(s.classId) == null) return false;
            if (SaveSystem.Current < 0) SaveSystem.Current = 0;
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
            Job = Class.jobs?.Find(j => j.id == s.jobId);
            CharacterName = CleanName(s.name);
            Level = Mathf.Clamp(s.level, 1, Db.maxLevel); CurExp = s.exp;
            Meso = System.Math.Max(0L, s.meso);
            // 저장 값이 레벨로 받을 수 있는 포인트를 넘지 않게 차례로 자른다.
            int left = Db.apPerLevel * (Level - 1);
            int Take(int v) { int t = Mathf.Clamp(v, 0, left); left -= t; return t; }
            _apStr = Take(s.apStr); _apDex = Take(s.apDex); _apInt = Take(s.apInt); _apLuk = Take(s.apLuk);
            RefreshSkills();
            _skillBuffs.Clear();
            _skillLevels.Clear();
            int sp = EarnedSkillPoints;
            bool byId = s.skillIds != null && s.skillIds.Length > 0;
            int attacks = Class.skills.Count + (Job?.skills?.Count ?? 0);
            for (int i = 0; s.skillUps != null && i < s.skillUps.Length; i++)
            {
                int slot = byId ? (i < s.skillIds.Length ? Skills.FindIndex(k => k.id == s.skillIds[i]) : -1) : (i < attacks ? i : -1);
                if (slot < 0) continue;
                int level = Mathf.Clamp(s.skillUps[i], 0, Mathf.Min(sp, SkillMaxLevel(slot)));
                _skillLevels[Skills[slot].id] = level;
                sp -= level;
            }
            _hpGain = s.hpGain; _mpGain = s.mpGain; _grownLevel = s.grownLevel;
            if (_grownLevel < 1) ReplayGrowth();
            LoadItems(s);
            LoadPotions(s);
            _buffs.Clear();
            LoadEtcs(s);
            LoadScrolls(s);
            Quests.Load(s.quests);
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
                classId = Class.id, jobId = Job != null ? Job.id : "", name = CharacterName, level = Level, exp = CurExp, hp = Hp, mp = Mp,
                apStr = _apStr, apDex = _apDex, apInt = _apInt, apLuk = _apLuk,
                skillIds = Skills.ConvertAll(k => k.id).ToArray(),
                skillUps = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, Skills.Count), SkillLevel)),
                hpGain = _hpGain, mpGain = _mpGain, grownLevel = _grownLevel,
                meso = Meso,
                quests = Quests.Save(),
                hasItems = true,
                hasPotions = true,
                potions = _potions.ConvertAll(k => k.data.id).ToArray(),
                potionCounts = _potions.ConvertAll(k => k.count).ToArray(),
                etcs = _etcs.ConvertAll(k => k.data.id).ToArray(),
                etcCounts = _etcs.ConvertAll(k => k.count).ToArray(),
                bag = _bag.ConvertAll(i => i.id).ToArray(),
                equipped = new List<ItemData>(_equipped.Values).ConvertAll(i => i.id).ToArray(),
                bagUpgrades = _bag.ConvertAll(Record).ToArray(),
                equippedUpgrades = new List<ItemData>(_equipped.Values).ConvertAll(Record).ToArray(),
                scrolls = _scrolls.ConvertAll(k => k.data.id).ToArray(),
                scrollCounts = _scrolls.ConvertAll(k => k.count).ToArray(),
                mapId = Fantasy.World.MapLoader.Instance != null ? Fantasy.World.MapLoader.Instance.CurrentId : UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                posX = p.x, posY = p.y, posZ = p.z
            };
        }

        /// <summary>지금 캐릭터를 저장한다. 저장할 자리가 없으면 false.</summary>
        public bool Save() => Ready && SaveSystem.Save(ToSave());

        int _hpGain, _mpGain, _grownLevel = 1;

        static int Pick(int min, int max) =>
            min + Mathf.Min(max - min, (int)(Fantasy.Combat.CombatRules.Roll() * (max - min + 1)));

        void Add(Fantasy.Data.Growth g)
        {
            _hpGain += Pick(g.hpMin, g.hpMax);
            _mpGain += Pick(g.mpMin, g.mpMax);
        }

        // 아직 더하지 않은 레벨의 HP·MP 를 지금 직업의 범위에서 뽑아 더한다.
        void Grow()
        {
            while (_grownLevel < Level) GrowOne(Class);
        }

        void GrowOne(Fantasy.Data.ClassData job)
        {
            _grownLevel++;
            Add(job.levelUp);
            _hpGain += (int)PassiveValue("hpUp"); _mpGain += (int)PassiveValue("mpUp");    // HP·MP 증가량 향상
            if (job.levelUp.intMp) _mpGain += (job.baseStats.intel + _apInt) / 10;
        }

        // 기록이 없는 캐릭터(예전 저장, 직업을 지정해 새로 만든 경우)는 초보자부터 지나온 것으로 치고 다시 뽑는다.
        void ReplayGrowth()
        {
            _hpGain = _mpGain = 0;
            _grownLevel = 1;
            if (Class.id == Db.startClass) return;
            var beginner = Db.Find(Db.startClass);
            while (_grownLevel < Mathf.Min(Level, Db.FirstJobLevel(Class))) GrowOne(beginner);
            Add(Class.advance);
            if (Job == null) return;
            while (_grownLevel < Mathf.Min(Level, Db.secondJobLevel)) GrowOne(Class);
            Add(Job.advance);
        }

        void Recalc(bool fill)
        {
            RefreshStats();
            var model = GetComponent<HumanoidModel>();
            if (model != null)
            {
                model.Apply(Fantasy.Combat.Fx.Parse(Class.attack.fxColor));
                RefreshLook(model);
            }
            if (fill) { Hp = MaxHp; Mp = MaxMp; }
        }

        void RefreshStats()
        {
            Grow();
            Stats = Class.Base();
            var start = Db.Find(Db.startClass).baseStats;           // HP·MP 는 초보자에서 시작해 쌓아 온 값이다
            Stats.hp = start.hp + _hpGain; Stats.mp = start.mp + _mpGain;
            Stats.str += _apStr + Sum(i => i.str); Stats.dex += _apDex + Sum(i => i.dex);
            Stats.intel += _apInt + Sum(i => i.intel); Stats.luk += _apLuk + Sum(i => i.luk);
            Stats.hp += Sum(i => i.hp); Stats.mp += Sum(i => i.mp);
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

        /// <summary>
        /// 지금까지 받은 스킬 포인트. 초보자는 없다. 전직할 때마다 1, 1차 전직 레벨을 넘은 레벨마다 skillPointsPerLevel.
        /// </summary>
        int EarnedSkillPoints =>
            Tier == 0 ? 0 : Tier + Db.skillPointsPerLevel * Mathf.Max(0, Level - Db.FirstJobLevel(Class));

        /// <summary>아직 쓰지 않은 스킬 포인트.</summary>
        public int SkillPoints
        {
            get
            {
                int left = EarnedSkillPoints;
                foreach (int u in _skillLevels.Values) left -= u;
                return Mathf.Max(0, left);
            }
        }

        /// <summary>슬롯 i 스킬의 레벨. 배우기 전에는 0.</summary>
        public int SkillLevel(int i) => i >= 0 && i < Skills.Count && _skillLevels.TryGetValue(Skills[i].id, out var lv) ? lv : 0;

        public int SkillMaxLevel(int i) => Skills[i].maxLevel > 0 ? Skills[i].maxLevel : Db.skillMaxLevel;

        /// <summary>슬롯 i 를 키에 놓을 때의 동작 이름. 공격 스킬은 칸 번호, 버프는 id 로 적는다.</summary>
        public string SkillAction(int i) => Skills[i].HasTable ? KeyBindings.Buff(Skills[i].id) : KeyBindings.Skill(i);

        /// <summary>동작 이름이 가리키는 스킬 칸. 지금 직업에 없으면 -1.</summary>
        public int SkillIndex(string action)
        {
            int slot = KeyBindings.SkillSlot(action);
            if (slot >= 0) return slot < Skills.Count && !Skills[slot].HasTable ? slot : -1;
            string id = KeyBindings.BuffId(action);
            return id == null ? -1 : Skills.FindIndex(k => k.id == id);
        }

        /// <summary>스킬 레벨을 반영한 위력 배율. 배우기 전에는 1레벨의 값을 보여 준다.</summary>
        public float SkillPower(int i) => Skills[i].power * (1f + Db.skillPowerPerLevel * Mathf.Max(0, SkillLevel(i) - 1));

        /// <summary>슬롯 i 의 해금 레벨과 선행 스킬 조건을 채웠는가.</summary>
        public bool SkillUnlocked(int i)
        {
            if (!Ready || i < 0 || i >= Skills.Count || Level < Skills[i].unlockLevel) return false;
            var sk = Skills[i];
            if (string.IsNullOrEmpty(sk.requires)) return true;
            int j = Skills.FindIndex(k => k.id == sk.requires);
            return j >= 0 && Level >= Skills[j].unlockLevel && SkillLevel(j) >= sk.requiresLevel;
        }

        /// <summary>슬롯 i 를 올릴 수 있는가: 포인트가 있고, 해금됐고, 상한 전이어야 한다.</summary>
        public bool CanRaiseSkill(int i) =>
            !Dead && SkillPoints > 0 && SkillUnlocked(i) && SkillLevel(i) < SkillMaxLevel(i);

        /// <summary>스킬 포인트 1 로 슬롯 i 의 레벨을 올린다.</summary>
        public bool RaiseSkill(int i)
        {
            if (!CanRaiseSkill(i)) return false;
            _skillLevels[Skills[i].id] = SkillLevel(i) + 1;
            return true;
        }

        public void AddExp(long gain)
        {
            // 최대 레벨에서는 경험치가 늘지 않지만, 알림은 띄운다.
            if (gain > 0) Feed.Add($"경험치를 얻었습니다 (+{gain})", Time.time);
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
            ExpireBuffs(Time.time);
            // MP 자연 회복: 초당 최대 MP 의 2%(최소 1)
            if (!Ready || Dead) return;
            Hp = Mathf.Min(Hp, MaxHp); Mp = Mathf.Min(Mp, MaxMp);     // 하이퍼 바디가 끝나면 넘친 만큼 줄인다
            _mpAcc += Mathf.Max(1f, MaxMp * 0.02f) * Time.deltaTime;
            int whole = (int)_mpAcc;
            if (whole > 0) { Mp = Mathf.Min(MaxMp, Mp + whole); _mpAcc -= whole; }
            Recover(Time.deltaTime);
        }

        float _stillFor, _mpRecFor, _endureFor;
        Vector3 _lastPosition;

        /// <summary>회복 패시브: 서 있으면 5초마다 HP, 10초마다 MP, 인듀어는 정해진 간격마다.</summary>
        public void Recover(float seconds)
        {
            bool still = (transform.position - _lastPosition).sqrMagnitude < 0.0004f;
            _lastPosition = transform.position;
            _stillFor = still ? _stillFor + seconds : 0f;
            if (_stillFor >= 5f) { _stillFor -= 5f; Restore(PassiveValue("hpRec"), 0f); }
            _mpRecFor += seconds;
            if (_mpRecFor >= 10f) { _mpRecFor -= 10f; Restore(0f, Level * PassiveValue("perLevel")); }
            float tick = PassiveValue("tick");
            _endureFor = tick > 0f ? _endureFor + seconds : 0f;
            if (tick > 0f && _endureFor >= tick) { _endureFor -= tick; Restore(PassiveValue("hpTick"), PassiveValue("mpTick")); }
        }

        void Restore(float hp, float mp)
        {
            if (hp > 0f) Hp = Mathf.Min(MaxHp, Hp + Mathf.FloorToInt(hp));
            if (mp > 0f) Mp = Mathf.Min(MaxMp, Mp + Mathf.FloorToInt(mp));
        }

        /// <summary>파이널 어택: 공격 스킬이 맞은 적을 확률에 따라 한 번 더 친다.</summary>
        public void FinalAttack(Fantasy.Combat.Enemy target, int line)
        {
            float chance = PassiveValue("chance") / 100f;
            if (PassiveValue("finalDamage") <= 0f || target == null || target.Dead || !Fantasy.Combat.CombatRules.Chance(chance)) return;
            target.Hit(MakeBlow(PassiveValue("finalDamage") / 100f), this, line);
        }

        /// <summary>MP 이터: 마법 스킬이 맞은 적의 MP 를 확률에 따라 흡수한다.</summary>
        public void EatMp(Fantasy.Combat.Enemy target)
        {
            if (!UsesMagic || target == null || target.mp <= 0 || PassiveValue("absorb") <= 0f
                || !Fantasy.Combat.CombatRules.Chance(PassiveValue("chance") / 100f)) return;
            Restore(0f, Mathf.Max(1f, target.mp * PassiveValue("absorb") / 100f));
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
            if (!Ready || Dead || dmg <= 0 || Invincible || Hidden) return;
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
            float reduced = dmg * DamageTakenScale * (1f - BuffPower("guard")) * (1f - BuffValue("guard") / 100f) - Defense * Fantasy.Combat.CombatRules.Values.damagePerDefense;
            int real = Mathf.Max(1, Mathf.RoundToInt(reduced));
            // 매직 가드: 일부를 MP 가 대신 받는다. MP 가 모자라면 남은 만큼 HP 가 깎인다.
            int toMp = Mathf.Min(Mp, Mathf.RoundToInt(real * BuffValue("magicGuard") / 100f));
            Mp -= toMp;
            Hp = Mathf.Max(0, Hp - (real - toMp));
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

        /// <summary>크리티컬 퍼뎀(1.5 = 150%). 아대를 낀 어쌔신은 직업 값(200%)을 쓴다.</summary>
        public float CritDamage => Mathf.Max(PassiveValue("critDamage") / 100f, Job != null && Job.critDamage > 0f && WeaponKind == "claw"
            ? Job.critDamage : Fantasy.Combat.CombatRules.Values.critMultiplier);

        /// <summary>자신을 포함해 targets 명에게 거는 percent 짜리 힐 한 번. 회복량과 언데드 피해가 같은 식이다.</summary>
        public Fantasy.Combat.Blow HealBlow(int targets, float percent) => new Fantasy.Combat.Blow(
            Fantasy.Combat.DamageFormula.HealMin(Stats.intel, Stats.luk, MagicPower, targets, percent),
            Fantasy.Combat.DamageFormula.HealMax(Stats.intel, Stats.luk, MagicPower, targets, percent), 1f, true, percent);

        /// <summary>마력으로 때리는 직업인가.</summary>
        public bool UsesMagic => Class.attack.mainStat == "intel";

        // 부스탯: 주스탯이 STR 이면 DEX, DEX 면 STR, LUK(도적의 단검·아대)이면 STR 과 DEX.
        float SubStat => Class.attack.mainStat == "dex" ? Stats.str : Class.attack.mainStat == "luk" ? Stats.str + Stats.dex : Stats.dex;

        /// <summary>
        /// 착용 무기의 스탯 공격력. stab 은 찌르기(true)·베기(false)이고, null 이면 능력치창처럼
        /// 최소에는 최소 상수, 최대에는 최대 상수를 쓴다.
        /// </summary>
        public void StatAttack(out float min, out float max, bool? stab = null)
        {
            var weapon = Fantasy.Combat.CombatRules.Constants(WeaponKind);
            float low = weapon.min, high = weapon.max;
            float mastery = Mathf.Max(Fantasy.Combat.CombatRules.Values.mastery, PassiveValue("mastery") / 100f);
            if (stab.HasValue) low = high = stab.Value == weapon.stabUsesMax ? weapon.max : weapon.min;
            float main = Class.MainStat(Stats), attack = TotalAttack * (1f + BuffPower("attack"));
            min = Fantasy.Combat.DamageFormula.StatMin(main, low, mastery, SubStat, attack);
            max = Fantasy.Combat.DamageFormula.StatMax(main, high, SubStat, attack);
        }

        /// <summary>스킬 공격력 skillAttack 인 마법의 데미지 범위(방어 전).</summary>
        public Fantasy.Combat.Blow MagicBlow(float skillAttack)
        {
            float magic = MagicPower, scale = 1f + BuffPower("attack");
            return new Fantasy.Combat.Blow(
                Fantasy.Combat.DamageFormula.MagicMin(magic, Stats.intel, Fantasy.Combat.CombatRules.Values.mastery, skillAttack) * scale,
                Fantasy.Combat.DamageFormula.MagicMax(magic, Stats.intel, skillAttack) * scale, 1f, true,
                skillAttack / Fantasy.Combat.CombatRules.Values.magicSkillBase);
        }

        /// <summary>
        /// percent(1.0 = 100%)짜리 공격 한 번. 마법 직업은 마법 데미지 식, 나머지는 스탯 공격력 식이다.
        /// 무기를 벗으면 주 능력치에 주먹 위력을 곱한다.
        /// </summary>
        public Fantasy.Combat.Blow MakeBlow(float percent = 1f, bool? stab = false)
        {
            var rules = Fantasy.Combat.CombatRules.Values;
            if (WeaponKind == null)
            {
                float fist = Class.MainStat(Stats) * rules.unarmedPower;
                return new Fantasy.Combat.Blow(fist * 0.9f, fist * 1.1f, percent);
            }
            if (UsesMagic) return MagicBlow(percent * rules.magicSkillBase);
            StatAttack(out float min, out float max, stab);
            return new Fantasy.Combat.Blow(min, max, percent);
        }

        /// <summary>럭키세븐 표창 한 발. 방어력을 먼저 빼고 스킬 퍼데미지를 곱한다.</summary>
        public Fantasy.Combat.Blow LuckyBlow(float percent)
        {
            LuckyRange(1f, out float min, out float max);
            return new Fantasy.Combat.Blow(min, max, percent);
        }

        /// <summary>기본 공격 한 번의 피해 범위(방어·치명타 제외).</summary>
        public void AttackRange(out int min, out int max)
        {
            var blow = MakeBlow(1f, null);
            min = Mathf.Max(1, Mathf.RoundToInt(blow.min)); max = Mathf.Max(1, Mathf.RoundToInt(blow.max));
        }

        /// <summary>
        /// 럭키세븐 표창 한 발의 피해 범위: (2.5 ~ 5.0 × LUK × 총 공격력 × 스킬 퍼데미지) / 100.
        /// percent 는 비율이다(150% = 1.5).
        /// </summary>
        public void LuckyRange(float percent, out float min, out float max)
        {
            var rules = Fantasy.Combat.CombatRules.Values;
            float basis = Stats.luk * TotalAttack * percent / 100f * (1f + BuffPower("attack"));
            min = rules.luckyMin * basis; max = rules.luckyMax * basis;
        }

        public int LuckyDamage(float percent)
        {
            LuckyRange(percent, out float min, out float max);
            return Mathf.Max(1, Mathf.RoundToInt(Random.Range(min, max)));
        }

    }
}
