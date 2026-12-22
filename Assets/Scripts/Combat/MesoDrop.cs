using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>몬스터가 떨어뜨린 메소. 금액에 따라 모양이 다르다.</summary>
    public class MesoDrop : Drop
    {
        public static readonly List<MesoDrop> All = new List<MesoDrop>();

        public int Amount { get; private set; }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>ground(바닥 위치)에 amount 메소를 떨어뜨린다.</summary>
        public static MesoDrop Spawn(Vector3 ground, int amount)
        {
            if (amount <= 0) return null;
            var drop = Create<MesoDrop>("Meso_" + amount, ground);
            drop.Amount = amount;
            MesoModel.Build(MesoModel.KindFor(amount), drop.transform);
            return drop;
        }

        /// <summary>min 이상 max 이하의 금액을 고른다.</summary>
        public static int RollAmount(int min, int max)
        {
            if (max < min) max = min;
            return min + Mathf.FloorToInt(CombatRules.Roll() * (max - min + 1));
        }

        protected override void Collect(PlayerStats player) => player.AddMeso(Amount);
    }
}
