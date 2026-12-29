using UnityEngine;
using Fantasy.Player;

namespace Fantasy.World
{
    /// <summary>
    /// 다른 맵으로 가는 문. 플레이어가 영역 안에 들어서면 자동으로 이동한다.
    /// 같은 장면에서 맵만 바뀌므로 직업·레벨·경험치·HP/MP 가 그대로 유지되고, arrival 위치에서 시작한다.
    /// </summary>
    public class Portal : MonoBehaviour
    {
        public string targetMap;
        public string label;
        /// <summary>도착 맵에서의 시작 위치.</summary>
        public Vector3 arrival;
        /// <summary>문의 반크기(가로 X, 높이 Y, 깊이 Z).</summary>
        public Vector3 halfExtents = new Vector3(1.4f, 2.4f, 3f);
        /// <summary>천천히 돌아가는 빛 소용돌이(선택).</summary>
        public Transform swirl;
        /// <summary>반대로 도는 두 번째 소용돌이(선택).</summary>
        public Transform swirl2;
        /// <summary>위아래로 떠다니는 빛 알갱이(선택).</summary>
        public Transform[] sparks;

        PlayerStats _player;
        Vector3[] _sparkBase, _swirlScale = new Vector3[2];
        float _phase;
        float _enabledAt;
        bool _used;

        /// <summary>플레이어가 이 문 안에 있는가.</summary>
        public bool Contains(Vector3 worldPos)
        {
            var d = worldPos - transform.position;
            return Mathf.Abs(d.x) <= halfExtents.x && Mathf.Abs(d.y) <= halfExtents.y && Mathf.Abs(d.z) <= halfExtents.z;
        }

        void Start()
        {
            _enabledAt = Time.time + 1f;   // 도착 직후 바로 되돌아가지 않게
            if (swirl != null) _swirlScale[0] = swirl.localScale;
            if (swirl2 != null) _swirlScale[1] = swirl2.localScale;
            if (sparks != null)
            {
                _sparkBase = new Vector3[sparks.Length];
                for (int i = 0; i < sparks.Length; i++) _sparkBase[i] = sparks[i] != null ? sparks[i].localPosition : Vector3.zero;
            }
        }

        void Animate()
        {
            _phase += Time.deltaTime;
            float pulse = 1f + Mathf.Sin(_phase * 2.2f) * 0.06f;       // 숨 쉬듯 커졌다 작아진다
            if (swirl != null) { swirl.Rotate(0, 0, 70f * Time.deltaTime); swirl.localScale = _swirlScale[0] * pulse; }
            if (swirl2 != null) { swirl2.Rotate(0, 0, -45f * Time.deltaTime); swirl2.localScale = _swirlScale[1] * (2f - pulse); }
            if (sparks == null || _sparkBase == null) return;
            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparks[i] == null) continue;
                float t = _phase * 0.7f + i * 1.1f;                    // 알갱이마다 다른 박자로 올라갔다 내려온다
                var b = _sparkBase[i];
                sparks[i].localPosition = new Vector3(b.x + Mathf.Sin(t * 1.3f) * 0.25f, b.y + Mathf.Sin(t) * 0.5f, b.z);
            }
        }

        // 1인칭에서는 문틀과 빛이 옆에서 납작하게 보이지 않게, 플레이어가 있는 쪽을 향해 90도씩 돌린다.
        // 이동 판정(Contains)은 월드 좌표라 회전의 영향을 받지 않는다.
        void FacePlayer()
        {
            if (swirl == null) return;
            float yaw = 0f;
            if (FollowCamera.FirstPerson && _player != null)
            {
                var d = _player.transform.position - transform.position;
                if (Mathf.Abs(d.x) > Mathf.Abs(d.z)) yaw = d.x > 0f ? -90f : 90f;
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        void Update()
        {
            Animate();
            FacePlayer();
            if (_used || Time.time < _enabledAt) return;
            if (_player == null) _player = FindFirstObjectByType<PlayerStats>();
            if (_player == null || !_player.Ready || _player.Dead) return;
            if (!Contains(_player.transform.position)) return;

            if (MapLoader.Instance == null) return;
            _used = true;
            MapLoader.Instance.Go(targetMap, arrival);
        }

        void OnGUI()
        {
            if (_player == null || !_player.Ready) return;
            if (Mathf.Abs(_player.transform.position.x - transform.position.x) > 8f) return;
            Fantasy.UI.UiFont.Apply();
            var style = Fantasy.UI.UiFont.AsBold(new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter });
            var r = new Rect(Screen.width / 2f - 300, 60, 600, 40);
            style.normal.textColor = Color.black; GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), "→ " + label, style);
            style.normal.textColor = new Color(0.7f, 1f, 1f); GUI.Label(r, "→ " + label, style);
        }
    }
}
