using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Data
{
    /// <summary>장비 하나. slot 은 부위 이름(CAP, CLOTHES, PANTS, OVERALL, GLOVES, SHOES, WEAPON, EARRING, SHIELD, CAPE)이다.</summary>
    [Serializable]
    public class ItemData
    {
        public string id, name, slot;
        /// <summary>무기 모양(sword1h, sword, axe1h … staff). 무기가 아니면 빈 값.</summary>
        public string weaponKind = "";
        /// <summary>무기의 세부 모양. 검: broad, katana, kukri, jewel, whip. 단검: razor, katar, trident, claw, curve.
        /// 아대: spike, fang, ring, wing, beetle. 도끼·둔기·창·폴암은 WeaponModel.NamedHaft 의 머리 모양.
        /// 활·석궁·완드·스태프는 WeaponModel 의 NamedBow, NamedCrossbow, NamedRod 모양.
        /// 비우면 기본 모양. 무기는 color 가 있을 때만 쓴다.
        /// 방어구: 모자 helm, cone, hood, band, brim, feather. 상의 armor, 한벌옷 robe, 하의 skirt, 신발 boots, sandal,
        /// 장갑 gauntlet, 귀고리 ring, star, 방패 tall, small, 망토 tank.</summary>
        public string look = "";
        /// <summary>두 손으로 드는 무기. 방패와 함께 착용할 수 없다.</summary>
        public bool twoHanded;
        /// <summary>착용할 수 있는 직업 id. 비어 있으면 누구나.</summary>
        public string classId = "";
        /// <summary>Resources/UI 의 아이콘 파일 이름.</summary>
        public string icon;
        /// <summary>캐릭터에 입혔을 때의 바탕색과 장식색(#RRGGBB). 검은 날 색과 손잡이 장식 색.</summary>
        public string color = "", trim = "";
        /// <summary>상점에서 살 때의 값(메소).</summary>
        public int price;
        public int attack, magicAttack, defense, magicDefense, str, dex, intel, luk;
        /// <summary>장비가 더하는 명중률, 회피율, 이동속도(%).</summary>
        public int accuracy, evasion, speed;
        /// <summary>장비가 더하는 최대 HP·MP.</summary>
        public int hp, mp;
        /// <summary>툴팁에 보일 장비 분류(예: 대검, 모자).</summary>
        public string category = "";
        /// <summary>장비가 더하는 점프력.</summary>
        public int jump;
        /// <summary>주문서를 바른 횟수와 그중 성공한 횟수. 가진 장비마다 다르다.</summary>
        public int upgrades, successes;
        /// <summary>착용 조건. 0 이면 조건이 없다.</summary>
        public int reqLevel, reqStr, reqDex, reqInt, reqLuk;

        public bool Fits(string playerClass) => string.IsNullOrEmpty(classId) || classId == playerClass;

        /// <summary>강화할 때 쓰는 이 장비만의 사본.</summary>
        public ItemData Copy() => (ItemData)MemberwiseClone();
    }

    /// <summary>마시면 HP·MP 를 채우는 물약.</summary>
    [Serializable]
    public class PotionData
    {
        public string id, name, icon;
        public int hp, mp;
        /// <summary>최대치의 몇 %를 채우는가(0~100).</summary>
        public int hpPercent, mpPercent;
        /// <summary>마시면 seconds 초 동안 오르는 능력. speed 는 이동속도 %.</summary>
        public int attack, magicAttack, accuracy, evasion, speed, defense, magicDefense;
        public float seconds;
        /// <summary>가까운 마을로 돌아가는 주문서.</summary>
        public bool returnTown;

        public bool Heals => hp > 0 || mp > 0 || hpPercent > 0 || mpPercent > 0;
        /// <summary>오르는 능력의 (이름, 값). 없으면 비어 있다.</summary>
        public IEnumerable<(string stat, int value)> Buffs()
        {
            if (attack != 0) yield return ("공격력", attack);
            if (magicAttack != 0) yield return ("마력", magicAttack);
            if (accuracy != 0) yield return ("명중률", accuracy);
            if (evasion != 0) yield return ("회피율", evasion);
            if (speed != 0) yield return ("이동속도", speed);
            if (defense != 0) yield return ("물리방어력", defense);
            if (magicDefense != 0) yield return ("마법방어력", magicDefense);
        }
        /// <summary>상점에서 살 때의 값(메소).</summary>
        public int price;
        /// <summary>3D 모양의 액체 색. ribbon 이 있으면 그 색의 끈을 두른다.</summary>
        public string color = "#c40d12", ribbon = "";
        /// <summary>새 캐릭터가 받는 개수.</summary>
        public int startCount;
    }

    /// <summary>몬스터가 떨어뜨리는 전리품(기타 아이템). 상점에 파는 것 말고는 쓸 데가 없다.</summary>
    [Serializable]
    public class EtcData
    {
        public string id, name, icon;
        public string color = "#FFFFFF";
        /// <summary>기준 값(메소). 팔 때는 sellRate 를 곱해 받는다.</summary>
        public int price;
    }

    /// <summary>가방의 전리품 한 칸.</summary>
    public class EtcStack
    {
        public EtcData data;
        public int count;
    }

    /// <summary>상점이 파는 물건 하나.</summary>
    public class ShopGoods
    {
        public string id, name, icon;
        public int price;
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
        /// <summary>팔 때 받는 값의 비율(살 때 값 대비).</summary>
        public float sellRate = 0.5f;
        /// <summary>상점이 파는 물약·장비의 id. 이 순서로 보인다.</summary>
        public List<string> shopStock = new List<string>();
        /// <summary>새 캐릭터의 가방에 넣어 주는 장비.</summary>
        public List<string> startArmor = new List<string>();
        public List<ItemData> items = new List<ItemData>();
        public List<PotionData> potions = new List<PotionData>();
        public List<EtcData> etcs = new List<EtcData>();

        public static ItemDatabase Load()
        {
            var asset = Resources.Load<TextAsset>("Game/items");
            if (asset == null) throw new InvalidOperationException("Resources/Game/items.json 이 없습니다.");
            return JsonUtility.FromJson<ItemDatabase>(asset.text);
        }

        public ItemData Find(string id) => items.Find(i => i.id == id);
        public PotionData FindPotion(string id) => potions.Find(p => p.id == id);
        public EtcData FindEtc(string id) => etcs.Find(e => e.id == id);
    }
}
