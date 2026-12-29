using System.Collections.Generic;
using UnityEngine;

namespace Fantasy.Combat
{
    /// <summary>효과음 재생. 파일은 Resources/Sfx/{이름}.wav 이고, 스킬 효과음의 이름은 스킬 id 와 같다.</summary>
    public static class Sfx
    {
        /// <summary>효과음 크기(0~1).</summary>
        public const float Volume = 0.6f;

        static readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        static AudioSource _source;

        /// <summary>마지막으로 재생한 효과음 이름.</summary>
        public static string Last { get; private set; }

        /// <summary>이름의 효과음. 없으면 null.</summary>
        public static AudioClip Clip(string name)
        {
            if (!_clips.TryGetValue(name, out var clip) || clip == null)
                _clips[name] = clip = Resources.Load<AudioClip>("Sfx/" + name);
            return clip;
        }

        /// <summary>효과음을 한 번 재생한다. 앞의 소리를 끊지 않고 겹친다.</summary>
        public static void Play(string name)
        {
            var clip = Clip(name);
            if (clip == null) return;
            if (_source == null)
            {
                var go = new GameObject("Sfx");
                Object.DontDestroyOnLoad(go);
                _source = go.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;        // 위치와 상관없이 같은 크기로 들린다
            }
            Last = name;
            _source.PlayOneShot(clip, Volume);
        }
    }
}
