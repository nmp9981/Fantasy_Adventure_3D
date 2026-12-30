using UnityEngine;
using Fantasy.Combat;
using Fantasy.Data;

namespace Fantasy.World
{
    /// <summary>
    /// 배경 음악. 마을은 마을마다, 그 밖의 맵은 월드맵의 지역마다 한 곡이다(Resources/Bgm/{이름}.wav).
    /// 곡이 바뀌면 서서히 넘어가고, 같은 곡을 쓰는 맵으로 옮기면 끊기지 않는다.
    /// </summary>
    public class Bgm : MonoBehaviour
    {
        /// <summary>설정 음량이 100% 일 때의 크기. 효과음이 묻히지 않게 1 보다 작게 둔다.</summary>
        public const float Volume = 0.7f;
        const float FadeSeconds = 1.5f;

        static Bgm _instance;
        AudioSource _now, _before;
        float _nowFade, _beforeFade;      // 곡이 넘어가는 정도(0~1). 설정 음량은 여기에 곱한다.

        /// <summary>지금 틀고 있는 곡 이름. 없으면 null.</summary>
        public static string Current { get; private set; }

        /// <summary>맵에 쓰는 곡 이름. 월드맵에 없는 맵이면 null.</summary>
        public static string TrackFor(string mapId)
        {
            var node = WorldMapData.Load()?.Find(mapId);
            if (node == null) return null;
            return node.town ? node.id : "field_" + node.region;
        }

        /// <summary>맵의 곡을 튼다. 곡이 없는 맵이면 지금 곡을 그대로 둔다.</summary>
        public static void PlayFor(string mapId)
        {
            var track = TrackFor(mapId);
            if (track == null || (track == Current && _instance != null)) return;
            var clip = Resources.Load<AudioClip>("Bgm/" + track);
            if (clip == null) return;
            if (_instance == null)
            {
                var go = new GameObject("Bgm");
                DontDestroyOnLoad(go);
                _instance = go.AddComponent<Bgm>();
                _instance._now = _instance.Source();
                _instance._before = _instance.Source();
            }
            _instance.Switch(clip);
            Current = track;
        }

        AudioSource Source()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = true; s.spatialBlend = 0f; s.volume = 0f;
            return s;
        }

        void Switch(AudioClip clip)
        {
            (_now, _before) = (_before, _now);
            _beforeFade = _nowFade; _nowFade = 0f;
            _now.clip = clip; _now.volume = 0f; _now.Play();
        }

        void Update()
        {
            float step = Time.unscaledDeltaTime / FadeSeconds;
            _nowFade = Mathf.MoveTowards(_nowFade, 1f, step);
            _beforeFade = Mathf.MoveTowards(_beforeFade, 0f, step);
            float level = Volume * SoundSettings.BgmLevel;      // 설정을 바꾸면 바로 반영된다
            _now.volume = _nowFade * level;
            _before.volume = _beforeFade * level;
            if (_beforeFade <= 0f && _before.isPlaying) _before.Stop();
        }

        void OnDestroy() { if (_instance == this) { _instance = null; Current = null; } }
    }
}
