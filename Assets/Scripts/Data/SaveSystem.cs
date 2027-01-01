using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Fantasy.Data
{
    /// <summary>강화한 장비 하나가 원래 장비보다 늘어난 값. upgrades 가 0 이면 강화하지 않은 것이다.</summary>
    [Serializable]
    public class ItemUpgrade
    {
        public int upgrades, successes;
        public int attack, magicAttack, defense, magicDefense, str, dex, intel, luk, accuracy, evasion, speed, jump, hp, mp;

        public static ItemUpgrade Of(ItemData now, ItemData original) => new ItemUpgrade
        {
            upgrades = now.upgrades, successes = now.successes,
            attack = now.attack - original.attack, magicAttack = now.magicAttack - original.magicAttack,
            defense = now.defense - original.defense, magicDefense = now.magicDefense - original.magicDefense,
            str = now.str - original.str, dex = now.dex - original.dex, intel = now.intel - original.intel, luk = now.luk - original.luk,
            accuracy = now.accuracy - original.accuracy, evasion = now.evasion - original.evasion,
            speed = now.speed - original.speed, jump = now.jump - original.jump, hp = now.hp - original.hp, mp = now.mp - original.mp
        };

        public void ApplyTo(ItemData item)
        {
            item.upgrades = upgrades; item.successes = successes;
            item.attack += attack; item.magicAttack += magicAttack; item.defense += defense; item.magicDefense += magicDefense;
            item.str += str; item.dex += dex; item.intel += intel; item.luk += luk;
            item.accuracy += accuracy; item.evasion += evasion; item.speed += speed; item.jump += jump; item.hp += hp; item.mp += mp;
        }
    }

    /// <summary>플레이어 저장 데이터. JSON 한 파일로 저장한다.</summary>
    [Serializable]
    public class PlayerSave
    {
        public int version = 1;
        public string name = "모험가";
        public string classId = "warrior";
        /// <summary>2차 전직 직업. 전직 전이면 빈 문자열.</summary>
        public string jobId = "";
        public int level = 1;
        public long exp;
        public int hp, mp;
        /// <summary>STR·DEX·INT·LUK 에 나눠 준 포인트. 남은 포인트는 레벨로 계산한다.</summary>
        public int apStr, apDex, apInt, apLuk;
        /// <summary>스킬 슬롯별로 올린 횟수. 남은 스킬 포인트는 레벨로 계산한다.</summary>
        public int[] skillUps = new int[0];
        /// <summary>skillUps 와 같은 순서의 스킬 id. 없는 예전 저장은 공격 스킬 순서다.</summary>
        public string[] skillIds = new string[0];
        /// <summary>레벨업과 전직으로 늘어난 HP·MP, 그리고 어느 레벨까지 더했는가. grownLevel 이 0 이면 예전 저장이다.</summary>
        public int hpGain, mpGain, grownLevel;
        public long meso;
        /// <summary>장비를 저장했는가. 장비가 없던 예전 저장이면 false 라서 처음 장비를 준다.</summary>
        public bool hasItems;
        /// <summary>가방의 장비 id 와 착용 중인 장비 id.</summary>
        public string[] bag = new string[0];
        public string[] equipped = new string[0];
        /// <summary>bag, equipped 와 같은 순서의 강화 내용. 없던 저장이면 강화가 없다.</summary>
        public ItemUpgrade[] bagUpgrades = new ItemUpgrade[0];
        public ItemUpgrade[] equippedUpgrades = new ItemUpgrade[0];
        public string[] scrolls = new string[0];
        public int[] scrollCounts = new int[0];
        /// <summary>물약을 저장했는가. 물약이 없던 예전 저장이면 false 라서 처음 물약을 준다.</summary>
        public bool hasPotions;
        public string[] potions = new string[0];
        public int[] potionCounts = new int[0];
        public string[] etcs = new string[0];
        public int[] etcCounts = new int[0];
        /// <summary>받았거나 끝낸 퀘스트.</summary>
        public Fantasy.Player.QuestSave[] quests = new Fantasy.Player.QuestSave[0];
        /// <summary>저장한 맵 id(forest, plateau). 비어 있으면 지금 맵에서 이어받는다.</summary>
        public string mapId = "";
        public float posX, posY, posZ;
    }

    /// <summary>
    /// 캐릭터 목록을 JSON 한 파일에 저장한다. 캐릭터가 하나뿐이던 예전 파일은 첫 번째 캐릭터로 읽고,
    /// 새 형식으로 처음 쓸 때 원본을 .v1.bak 으로 남긴다.
    /// </summary>
    public static class SaveSystem
    {
        public const int MaxCharacters = 6;

        [Serializable]
        class Roster
        {
            public PlayerSave[] characters = new PlayerSave[0];
        }

        /// <summary>테스트에서 경로를 바꿀 수 있다.</summary>
        public static string PathOverride;

        /// <summary>지금 플레이하는 캐릭터의 자리. -1 이면 아직 저장한 적 없는 새 캐릭터다.</summary>
        public static int Current = -1;

        public static string FilePath =>
            PathOverride ?? Path.Combine(Application.persistentDataPath, "player_save.json");

        public static bool Exists() => LoadAll().Count > 0;

        /// <summary>저장한 캐릭터들. 저장이 없거나 깨졌으면 빈 목록.</summary>
        public static List<PlayerSave> LoadAll() => Read(out _);

        static List<PlayerSave> Read(out string problem)
        {
            problem = null;
            var list = new List<PlayerSave>();
            if (!File.Exists(FilePath)) return list;
            try
            {
                string text = File.ReadAllText(FilePath);
                if (text.Contains("\"characters\"")) list.AddRange(JsonUtility.FromJson<Roster>(text).characters);
                else { list.Add(JsonUtility.FromJson<PlayerSave>(text)); problem = ".v1.bak"; }
            }
            catch (Exception e) { Debug.LogWarning("저장 파일을 읽지 못했습니다: " + e.Message); problem = ".broken"; }
            return list;
        }

        /// <summary>지금 캐릭터를 저장한다. 새 캐릭터인데 자리가 모두 찼으면 false.</summary>
        public static bool Save(PlayerSave data)
        {
            var all = Read(out var problem);
            if (Current >= 0 && Current < all.Count) all[Current] = data;
            else if (all.Count >= MaxCharacters) return false;
            else { all.Add(data); Current = all.Count - 1; }
            Write(all, problem);
            return true;
        }

        /// <summary>index 번째 캐릭터를 지운다. 되돌릴 수 없다.</summary>
        public static bool Delete(int index)
        {
            var all = Read(out var problem);
            if (index < 0 || index >= all.Count) return false;
            all.RemoveAt(index);
            Current = -1;
            Write(all, problem);
            return true;
        }

        // 임시 파일에 쓴 뒤 교체해, 쓰는 도중 꺼져도 기존 저장이 남게 한다.
        static void Write(List<PlayerSave> all, string backup)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            if (backup != null) File.Copy(FilePath, FilePath + backup, true);
            string tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(new Roster { characters = all.ToArray() }, true));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(tmp, FilePath);
        }

        /// <summary>지금 캐릭터(고른 적이 없으면 첫 번째). 없으면 null.</summary>
        public static PlayerSave Load()
        {
            var all = LoadAll();
            if (all.Count == 0) return null;
            return all[Current >= 0 && Current < all.Count ? Current : 0];
        }
    }
}
