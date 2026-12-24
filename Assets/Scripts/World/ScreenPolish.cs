using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Fantasy.World
{
    /// <summary>화면 후처리(빛 번짐, 색감, 가장자리 어둡게, 계단 현상 줄이기). 값은 Resources/Game/graphics.json 에서 읽는다.</summary>
    public static class ScreenPolish
    {
        [Serializable]
        public class Settings
        {
            public float bloomIntensity, bloomThreshold = 1f, bloomScatter = 0.6f;
            public float saturation, contrast, vignette;
            public bool smaa;
        }

        const string VolumeName = "ScreenPolish";

        /// <summary>파일 내용을 읽는다. 없으면 효과가 없는 기본값.</summary>
        public static Settings Load()
        {
            var asset = Resources.Load<TextAsset>("Game/graphics");
            return asset != null ? JsonUtility.FromJson<Settings>(asset.text) : new Settings();
        }

        /// <summary>카메라에 후처리를 켜고, host 아래에 전역 볼륨을 한 번만 만든다.</summary>
        public static void Apply(Camera cam, Transform host)
        {
            var s = Load();
            if (cam != null)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                if (s.smaa) data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            }
            if (host.Find(VolumeName) != null) return;

            var go = new GameObject(VolumeName);
            go.transform.SetParent(host, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;

            var bloom = profile.Add<Bloom>();
            bloom.intensity.Override(s.bloomIntensity);
            bloom.threshold.Override(s.bloomThreshold);
            bloom.scatter.Override(s.bloomScatter);
            var color = profile.Add<ColorAdjustments>();
            color.saturation.Override(s.saturation);
            color.contrast.Override(s.contrast);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(s.vignette);
            // 톤 매핑은 카툰의 밝은 색을 죽이므로 끈다.
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.None);
        }
    }
}
