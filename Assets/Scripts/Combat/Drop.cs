using UnityEngine;
using Fantasy.Player;

namespace Fantasy.Combat
{
    /// <summary>
    /// 몬스터가 떨어뜨린 것(메소, 물약, 전리품, 장비)의 공통 동작: 살짝 튀어 올랐다가 바닥에서 돌고, 플레이어가 닿으면 자동으로 줍는다.
    /// 거리와 수명은 combat.json 의 mesoPickupRadius, mesoLifetime 을 함께 쓴다.
    /// </summary>
    public abstract class Drop : MonoBehaviour
    {
        /// <summary>바닥에서 떠 있는 높이(m).</summary>
        public const float Hover = 0.38f;
        /// <summary>떨어지는 모습이 보이도록, 이 시간이 지나기 전에는 줍지 않는다.</summary>
        public const float PickupDelay = 0.45f;
        const float PopHeight = 1.1f;

        Vector3 _ground;
        float _age;
        PlayerStats _player;

        /// <summary>ground(바닥 위치)에 놓을 빈 물체를 만든다. 맵이 있으면 맵과 함께 치워진다.</summary>
        protected static T Create<T>(string name, Vector3 ground) where T : Drop
        {
            var go = new GameObject(name);
            var loader = Fantasy.World.MapLoader.Instance;
            if (loader != null && loader.Root != null) go.transform.SetParent(loader.Root, false);
            go.transform.position = ground + Vector3.up * Hover;
            var drop = go.AddComponent<T>();
            drop._ground = ground;
            return drop;
        }

        Sprite _sprite;
        Transform _picture;

        /// <summary>한 변이 size(m)인 아이콘 그림을 붙인다. 그림은 늘 화면을 향한다.</summary>
        protected void ShowIcon(Texture2D icon, float size)
        {
            if (icon == null) return;
            var picture = new GameObject("Icon").AddComponent<SpriteRenderer>();
            picture.transform.SetParent(transform, false);
            _sprite = Sprite.Create(icon, new Rect(0, 0, icon.width, icon.height), new Vector2(0.5f, 0.5f), icon.width / size);
            picture.sprite = _sprite;
            _picture = picture.transform;
        }

        // 물체는 돌아도, 납작한 아이콘은 화면을 향하게 한다.
        void LateUpdate()
        {
            var cam = Camera.main;
            if (_picture != null && cam != null) _picture.rotation = cam.transform.rotation;
        }

        void OnDestroy() { if (_sprite != null) Destroy(_sprite); }

        /// <summary>플레이어에게 내용물을 준다.</summary>
        protected abstract void Collect(PlayerStats player);

        /// <summary>지금 주울 수 있는가. 못 주우면 바닥에 남는다.</summary>
        protected virtual bool CanCollect(PlayerStats player) => true;

        /// <summary>주울 때 번쩍이는 색.</summary>
        protected virtual Color PickupColor => new Color(1f, 0.9f, 0.4f);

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

            if (!CanCollect(_player)) return;

            Collect(_player);
            Fx.Burst(transform.position, PickupColor, 0.8f);
            enabled = false;          // 같은 프레임에 두 번 줍지 않게 목록에서도 바로 뺀다
            Destroy(gameObject);
        }
    }
}
