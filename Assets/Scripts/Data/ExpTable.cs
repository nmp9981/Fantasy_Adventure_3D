using System;
using UnityEngine;

namespace Fantasy.Data
{
    /// <summary>
    /// 레벨업에 필요한 경험치 표. Resources/Game/exp.json({"exp":[레벨1→2, 레벨2→3, ...]})이
    /// 있으면 그 값을 쓰고, 없으면 임시 공식을 쓴다. EXP.pdf 값은 exp.json 으로 넣으면 된다.
    /// </summary>
    public class ExpTable
    {
        [Serializable] class Raw { public long[] exp; }

        readonly long[] _need; // _need[i] = 레벨 i+1 → i+2 에 필요한 경험치
        public int MaxLevel { get; }
        public bool FromFile { get; }

        public ExpTable(int maxLevel, TextAsset json = null)
        {
            MaxLevel = maxLevel;
            _need = new long[maxLevel - 1];
            var raw = json != null ? JsonUtility.FromJson<Raw>(json.text) : null;
            if (raw != null && raw.exp != null && raw.exp.Length >= maxLevel - 1)
            {
                Array.Copy(raw.exp, _need, maxLevel - 1);
                FromFile = true;
            }
            else
            {
                for (int i = 0; i < _need.Length; i++)
                    _need[i] = Placeholder(i + 1);
            }
        }

        public static ExpTable Load(int maxLevel) =>
            new ExpTable(maxLevel, Resources.Load<TextAsset>("Game/exp"));

        /// <summary>임시 공식: 15 × L^2.6 (L=현재 레벨). 실제 표로 교체 전용.</summary>
        static long Placeholder(int level) => (long)Math.Round(15.0 * Math.Pow(level, 2.6));

        /// <summary>현재 레벨에서 다음 레벨까지 필요한 경험치. 만렙이면 0.</summary>
        public long NeedFor(int level) =>
            level < 1 || level >= MaxLevel ? 0 : _need[level - 1];

        /// <summary>경험치를 더해 레벨업을 처리한다. 만렙에서는 경험치를 0으로 고정한다.</summary>
        public void AddExp(ref int level, ref long exp, long gain)
        {
            if (gain <= 0 || level >= MaxLevel) return;
            exp += gain;
            while (level < MaxLevel && exp >= _need[level - 1])
            {
                exp -= _need[level - 1];
                level++;
            }
            if (level >= MaxLevel) exp = 0;
        }
    }
}
