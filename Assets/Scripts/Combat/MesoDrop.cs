using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>
    /// 몬스터가 떨어뜨린 메소. 살짝 튀어 올랐다가 바닥에서 돌고, 플레이어가 닿으면 자동으로 줍는다.
    /// 금액에 따라 모양이 다르다. 줍지 않으면 combat.json 의 mesoLifetime 초 뒤에 사라진다.
    /// </summary>
    public class MesoDrop : MonoBehaviour
    {
        public static readonly List<MesoDrop> All = new List<MesoDrop>();

        /// <summary>바닥에서 떠 있는 높이(m).</summary>
        public const float Hover = 0.38f;
        /// <summary>떨어지는 모습이 보이도록, 이 시간이 지나기 전에는 줍지 않는다.</summary>
        public const float PickupDelay = 0.45f;
        const float PopHeight = 1.1f;

        public int Amount { get; private set; }
        Vector3 _ground;
        float _age;
        PlayerStats _player;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>ground(바닥 위치)에 amount 메소를 떨어뜨린다. 맵이 있으면 맵과 함께 치워진다.</summary>
        public static MesoDrop Spawn(Vector3 ground, int amount)
        {
            if (amount <= 0) return null;
            var go = new GameObject("Meso_" + amount);
            var loader = Fantasy.World.MapLoader.Instance;
            if (loader != null && loader.Root != null) go.transform.SetParent(loader.Root, false);
            go.transform.position = ground + Vector3.up * Hover;
            var drop = go.AddComponent<MesoDrop>();
            drop.Amount = amount;
            drop._ground = ground;
            MesoModel.Build(MesoModel.KindFor(amount), go.transform);
            return drop;
        }

        /// <summary>min 이상 max 이하의 금액을 고른다.</summary>
        public static int RollAmount(int min, int max)
        {
            if (max < min) max = min;
            return min + Mathf.FloorToInt(CombatRules.Roll() * (max - min + 1));
        }

        void Update()
        {
            _age += Time.deltaTime;
            var rules = CombatRules.Values;
            if (_age >= rules.mesoLifetime) { Destroy(gameObject); return; }

            float pop = _age < PickupDelay ? Mathf.Sin(_age / PickupDelay * Mathf.PI) * PopHeight : 0f;
            float bob = Mathf.Sin(_age * 3f) * 0.06f;
            transform.position = _ground + Vector3.up * (Hover + pop + bob);
            transform.rotation = Quaternion.Euler(0f, _age * 120f, 0f);

            if (_age < PickupDelay) return;
            if (_player == null) _player = FindFirstObjectByType<PlayerStats>();
            if (_player == null || !_player.Ready || _player.Dead) return;
            Vector3 d = _player.transform.position - _ground;
            float height = d.y; d.y = 0;
            if (d.magnitude > rules.mesoPickupRadius || Mathf.Abs(height) > 2f) return;

            _player.AddMeso(Amount);
            Fx.Burst(transform.position, new Color(1f, 0.9f, 0.4f), 0.8f);
            Amount = 0;
            enabled = false;          // 같은 프레임에 두 번 줍지 않게 목록에서도 바로 뺀다
            Destroy(gameObject);
        }
    }
}
