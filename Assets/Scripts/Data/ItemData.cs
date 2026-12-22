using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Data
{
    /// <summary>장비 하나. slot 은 장비창의 칸 이름(WEAPON, CAP, CLOTHES, PANTS, SHOES, GLOVES)이다.</summary>
    [Serializable]
    public class ItemData
    {
        public string id, name, slot;
        /// <summary>착용할 수 있는 직업 id. 비어 있으면 누구나.</summary>
        public string classId = "";
        /// <summary>Resources/UI 의 아이콘 파일 이름.</summary>
        public string icon;
        /// <summary>캐릭터에 입혔을 때의 바탕색과 장식색(#RRGGBB). 무기는 쓰지 않는다.</summary>
        public string color = "", trim = "";
        public int attack, magicAttack, defense, magicDefense, str, dex, intel, luk;

        public bool Fits(string playerClass) => string.IsNullOrEmpty(classId) || classId == playerClass;

        /// <summary>이름표에 보일 설명. 0 이 아닌 능력치만 적는다.</summary>
        public string Describe()
        {
            var text = name;
            void Add(string label, int v) { if (v != 0) text += $"\n{label} +{v}"; }
            Add("공격력", attack); Add("마력", magicAttack); Add("물리방어력", defense); Add("마법방어력", magicDefense);
            Add("STR", str); Add("DEX", dex); Add("INT", intel); Add("LUK", luk);
            return text;
        }
    }

    /// <summary>마시면 HP·MP 를 채우는 물약.</summary>
    [Serializable]
    public class PotionData
    {
        public string id, name, icon;
        public int hp, mp;
        /// <summary>3D 모양의 액체 색. ribbon 이 있으면 그 색의 끈을 두른다.</summary>
        public string color = "#c40d12", ribbon = "";
        /// <summary>새 캐릭터가 받는 개수.</summary>
        public int startCount;

        public string Describe()
        {
            var text = name;
            if (hp > 0) text += $"\nHP {hp} 회복";
            if (mp > 0) text += $"\nMP {mp} 회복";
            return text + "\n더블클릭해서 사용";
        }
    }

    /// <summary>가방의 물약 한 칸.</summary>
    public class PotionStack
    {
        public PotionData data;
        public int count;
    }

    /// <summary>Resources/Game/items.json.</summary>
    [Serializable]
    public class ItemDatabase
    {
        public int bagSize = 24;
        /// <summary>새 캐릭터의 가방에 넣어 주는 장비.</summary>
        public List<string> startArmor = new List<string>();
        public List<ItemData> items = new List<ItemData>();
        public List<PotionData> potions = new List<PotionData>();

        public static ItemDatabase Load()
        {
            var asset = Resources.Load<TextAsset>("Game/items");
            if (asset == null) throw new InvalidOperationException("Resources/Game/items.json 이 없습니다.");
            return JsonUtility.FromJson<ItemDatabase>(asset.text);
        }

        public ItemData Find(string id) => items.Find(i => i.id == id);
        public PotionData FindPotion(string id) => potions.Find(p => p.id == id);
    }
}
