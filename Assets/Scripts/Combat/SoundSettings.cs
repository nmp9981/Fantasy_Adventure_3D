using UnityEngine;

namespace Fantasy.Combat
{
    /// <summary>
    /// 소리 설정. 캐릭터 저장과 따로, 이 컴퓨터에 남는다(PlayerPrefs).
    /// 음량은 0~1 이고, 배경 음악은 음량을 둔 채로 끄고 켤 수 있다.
    /// </summary>
    public static class SoundSettings
    {
        public const string BgmKey = "sound.bgm", SfxKey = "sound.sfx", BgmOnKey = "sound.bgmOn";
        public const float DefaultBgm = 0.5f, DefaultSfx = 0.6f;

        public static float BgmVolume
        {
            get => PlayerPrefs.GetFloat(BgmKey, DefaultBgm);
            set => PlayerPrefs.SetFloat(BgmKey, Mathf.Clamp01(value));
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxKey, DefaultSfx);
            set => PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value));
        }

        /// <summary>배경 음악이 켜져 있는가.</summary>
        public static bool BgmOn
        {
            get => PlayerPrefs.GetInt(BgmOnKey, 1) != 0;
            set => PlayerPrefs.SetInt(BgmOnKey, value ? 1 : 0);
        }

        /// <summary>지금 배경 음악에 곱할 값. 꺼져 있으면 0.</summary>
        public static float BgmLevel => BgmOn ? BgmVolume : 0f;
    }
}
