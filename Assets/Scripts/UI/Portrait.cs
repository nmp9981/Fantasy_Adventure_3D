using UnityEngine;

namespace Fantasy.UI
{
    /// <summary>상점과 대화창의 초상화. 맵에서 멀리 떨어진 곳에 세운 인물을 따로 찍는다.</summary>
    public static class Portrait
    {
        /// <summary>studio 아래에 카메라를 만들어 who 를 찍는 그림을 돌려준다. 그림은 Release 로 버린다.</summary>
        public static RenderTexture Shoot(Transform studio, Transform who, int width = 160, int height = 180)
        {
            // 햇빛을 받는 쪽(게임 카메라가 보는 -Z)을 보게 세운다.
            who.rotation = Quaternion.Euler(0f, 180f, 0f);
            var texture = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32);
            var go = new GameObject("PortraitCamera");
            go.transform.SetParent(studio, false);
            var forward = Quaternion.Euler(0f, 18f, 0f) * who.forward;
            go.transform.position = who.position + forward * 4f;
            go.transform.rotation = Quaternion.LookRotation(-forward);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 1.16f;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 10f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.targetTexture = texture;

            // 작은 초상화에서는 모자 그림자가 얼굴을 가리므로 끈다.
            foreach (var r in who.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            return texture;
        }
    }
}
