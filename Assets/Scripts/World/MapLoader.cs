using UnityEngine;
using Fantasy.Player;

namespace Fantasy.World
{
    /// <summary>
    /// 필드 장면 하나로 모든 맵을 보여 준다. Resources/Maps/{id}.json 을 읽어 지형을 새로 짓고,
    /// 플레이어·카메라·HUD 는 그대로 둔다(그래서 맵을 옮겨도 직업·레벨·HP 가 그대로 유지된다).
    /// </summary>
    public class MapLoader : MonoBehaviour
    {
        public static MapLoader Instance { get; private set; }

        /// <summary>처음에 불러올 맵.</summary>
        public string startMap = "forest";
        public Light sun;

        public string CurrentId { get; private set; }
        public MapData Current { get; private set; }
        public Transform Root { get; private set; }
        bool _switching;

        public static bool Exists(string id) => !string.IsNullOrEmpty(id) && Resources.Load<TextAsset>("Maps/" + id) != null;

        void Awake() { Instance = this; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start() { if (CurrentId == null) Load(startMap); }

        /// <summary>맵을 바로 불러온다. arrival 이 없으면 맵의 시작 위치에 플레이어를 둔다. 맵이 없으면 false.</summary>
        public bool Load(string id, Vector3? arrival = null)
        {
            var asset = Resources.Load<TextAsset>("Maps/" + id);
            if (asset == null) { Debug.LogWarning($"맵 '{id}' 을(를) 찾을 수 없습니다(Resources/Maps/{id}.json)."); return false; }
            MapData data;
            try { data = JsonUtility.FromJson<MapData>(asset.text); }
            catch (System.Exception e) { Debug.LogWarning($"맵 '{id}' 을(를) 읽지 못했습니다: {e.Message}"); return false; }
            if (data == null) return false;
            data.id = id;

            // 이전 맵을 치운다. 비활성화로 충돌체·몬스터를 즉시 없애고 실제 삭제는 프레임 끝에 한다.
            if (Root != null) { Root.gameObject.SetActive(false); Destroy(Root.gameObject); }
            Root = new GameObject("Map_" + id).transform;
            MapBuilder.Build(data, Root, Resources.Load<Material>("Maps/ToonBase"), Resources.Load<Material>("Maps/FxBase"));
            ApplyAtmosphere(data.theme);
            Current = data; CurrentId = id;
            Bgm.PlayFor(id);

            var player = FindFirstObjectByType<PlayerStats>();
            if (player != null)
            {
                var pos = arrival ?? new Vector3(data.spawnX, 1.1f, data.spawnZ);
                var cc = player.GetComponent<CharacterController>();
                cc.enabled = false; player.transform.position = pos; cc.enabled = true;
            }
            return true;
        }

        /// <summary>포탈로 이동: 화면이 검어진 뒤 맵을 바꾸고 다시 밝아진다.</summary>
        public void Go(string id, Vector3? arrival = null)
        {
            if (_switching || !Exists(id)) return;
            _switching = true;
            ScreenFader.FadeOutThen(() => { if (this == null) return; Load(id, arrival); _switching = false; });   // 그 사이 장면을 다시 열었으면 버린다
        }

        void ApplyAtmosphere(ThemeData t)
        {
            RenderSettings.fog = t.fog;
            if (t.fog)
            {
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = MapBuilder.Hex(t.fogColor, Color.gray);
                RenderSettings.fogStartDistance = t.fogStart; RenderSettings.fogEndDistance = t.fogEnd;
            }
            var cam = Camera.main;
            if (cam != null)
            {
                if (!string.IsNullOrEmpty(t.sky)) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = MapBuilder.Hex(t.sky, Color.cyan); }
                else cam.clearFlags = CameraClearFlags.Skybox;
            }
            ScreenPolish.Apply(cam, transform);
            var l = sun;
            if (l == null)
                foreach (var cand in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (cand.type == LightType.Directional) { l = cand; break; }
            if (l != null)
            {
                l.color = MapBuilder.Hex(t.sunColor, Color.white); l.intensity = t.sunIntensity;
                l.transform.rotation = Quaternion.Euler(t.sunPitch, t.sunYaw, 0);
            }
        }
    }
}
