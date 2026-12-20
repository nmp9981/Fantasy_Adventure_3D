using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fantasy.World
{
    /// <summary>맵을 옮길 때 화면을 검게 덮었다가(0.3초) 새 장면에서 걷어낸다(0.4초). 장면이 바뀌어도 남는다.</summary>
    public class ScreenFader : MonoBehaviour
    {
        static ScreenFader _inst;
        float _a, _target, _speed;
        bool _loading;
        Action _onBlack;

        /// <summary>현재 덮은 정도(0 = 투명, 1 = 완전히 검음).</summary>
        public static float Alpha => _inst != null ? _inst._a : 0f;

        static ScreenFader Get()
        {
            if (_inst == null)
            {
                var g = new GameObject("ScreenFader");
                DontDestroyOnLoad(g);
                _inst = g.AddComponent<ScreenFader>();
            }
            return _inst;
        }

        /// <summary>화면이 완전히 검어지면 action 을 한 번 실행한다. 새 장면이 뜨면 자동으로 걷힌다.</summary>
        public static void FadeOutThen(Action action, float seconds = 0.3f)
        {
            var f = Get();
            f._onBlack = action; f._target = 1; f._speed = 1f / seconds; f._loading = false;
        }

        void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
        void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

        void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (!_loading) return;           // 포탈이 아닌 장면 전환에는 반응하지 않는다
            _loading = false; _a = 1; _target = 0; _speed = 1f / 0.4f;
        }

        void Update()
        {
            _a = Mathf.MoveTowards(_a, _target, _speed * Time.unscaledDeltaTime);
            if (_a >= 1f && _onBlack != null)
            {
                var a = _onBlack; _onBlack = null; _loading = true;
                a();
            }
        }

        void OnGUI()
        {
            if (_a <= 0.001f) return;
            GUI.depth = -1000;
            GUI.color = new Color(0, 0, 0, _a);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        }
    }
}
