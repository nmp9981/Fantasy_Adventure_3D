using UnityEngine;
using UnityEngine.SceneManagement;
using Fantasy.Data;
using Fantasy.Player;

namespace Fantasy.World
{
    /// <summary>장면을 넘어갈 때 플레이어 데이터를 메모리로 넘겨 주는 정거장.</summary>
    public static class MapTransition
    {
        /// <summary>다음 장면이 시작할 때 적용할 플레이어 데이터. 없으면 null.</summary>
        public static PlayerSave Pending;

        /// <summary>저장 데이터를 들고 장면을 불러온다. 장면이 없으면 false.</summary>
        public static bool Go(PlayerSave data, string scene)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning($"'{scene}' 장면이 Build Settings 에 없습니다.");
                return false;
            }
            Pending = data;
            ScreenFader.FadeOutThen(() => SceneManager.LoadScene(scene));   // 화면이 검어진 뒤 장면 전환
            return true;
        }

        /// <summary>대기 중인 데이터를 꺼내고 비운다.</summary>
        public static bool TryConsume(out PlayerSave data)
        {
            data = Pending; Pending = null;
            return data != null;
        }
    }

    /// <summary>
    /// 다른 맵으로 가는 문. 플레이어가 영역 안에 들어서면 자동으로 이동한다.
    /// 이동할 때 직업·레벨·경험치·HP/MP 를 그대로 가져가고 arrival 위치에서 시작한다.
    /// </summary>
    public class Portal : MonoBehaviour
    {
        public string targetScene;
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

        void Update()
        {
            Animate();
            if (_used || Time.time < _enabledAt) return;
            if (_player == null) _player = FindFirstObjectByType<PlayerStats>();
            if (_player == null || !_player.Ready || _player.Dead) return;
            if (!Contains(_player.transform.position)) return;

            _used = true;
            var data = _player.ToSave();
            data.mapId = targetScene;
            data.posX = arrival.x; data.posY = arrival.y; data.posZ = arrival.z;
            if (!MapTransition.Go(data, targetScene)) _used = false;
        }

        void OnGUI()
        {
            if (_player == null || !_player.Ready) return;
            if (Mathf.Abs(_player.transform.position.x - transform.position.x) > 8f) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            var r = new Rect(Screen.width / 2f - 300, 60, 600, 40);
            style.normal.textColor = Color.black; GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), "→ " + label, style);
            style.normal.textColor = new Color(0.7f, 1f, 1f); GUI.Label(r, "→ " + label, style);
        }
    }
}
