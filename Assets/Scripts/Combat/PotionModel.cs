using UnityEngine;
using Fantasy.Data;

namespace Fantasy.Combat
{
    /// <summary>
    /// 물약의 3D 모양: 코르크 마개를 왼쪽 위로 기울인 둥근 유리병과 그 안의 액체.
    /// items.json 의 color 가 액체 색이고, ribbon 이 있으면 병목에 끈과 고리를 두른다.
    /// </summary>
    public static class PotionModel
    {
        const string Glass = "#dfeef2", Cork = "#a8894a", Shine = "#ffffff";

        public static Transform Build(PotionData data, Transform parent)
        {
            var root = new GameObject("PotionModel_" + data.id).transform;
            root.SetParent(parent, false);
            var t = new GameObject("Tilt").transform;
            t.SetParent(root, false);
            t.localRotation = Quaternion.Euler(0f, 0f, 35f);

            // 아래는 액체가 찬 몸통, 위는 빈 유리, 그 위에 병목과 마개
            MesoModel.Part(t, PrimitiveType.Sphere, "Liquid", new Vector3(0f, -0.08f, 0f), new Vector3(0.46f, 0.42f, 0.46f), data.color);
            MesoModel.Part(t, PrimitiveType.Sphere, "Shoulder", new Vector3(0f, 0.08f, 0f), new Vector3(0.37f, 0.27f, 0.37f), Glass);
            MesoModel.Part(t, PrimitiveType.Cylinder, "Neck", new Vector3(0f, 0.24f, 0f), new Vector3(0.17f, 0.07f, 0.17f), Glass);
            MesoModel.Part(t, PrimitiveType.Cylinder, "Lip", new Vector3(0f, 0.31f, 0f), new Vector3(0.22f, 0.02f, 0.22f), Glass);
            MesoModel.Part(t, PrimitiveType.Cylinder, "Cork", new Vector3(0f, 0.38f, 0f), new Vector3(0.18f, 0.055f, 0.18f), Cork);
            MesoModel.Part(t, PrimitiveType.Sphere, "Shine", new Vector3(0.11f, -0.02f, -0.19f), new Vector3(0.07f, 0.12f, 0.07f), Shine);

            if (string.IsNullOrEmpty(data.ribbon)) return root;
            MesoModel.Part(t, PrimitiveType.Cylinder, "Ribbon", new Vector3(0f, 0.19f, 0f), new Vector3(0.24f, 0.03f, 0.24f), data.ribbon);
            for (int i = 0; i < 8; i++)          // 병목 옆의 고리
            {
                float a = i * Mathf.PI / 4f;
                MesoModel.Part(t, PrimitiveType.Sphere, "Loop", new Vector3(0.21f + Mathf.Cos(a) * 0.09f, 0.22f + Mathf.Sin(a) * 0.09f, 0f), Vector3.one * 0.065f, data.ribbon);
            }
            MesoModel.Part(t, PrimitiveType.Cube, "Tail", new Vector3(-0.2f, 0.07f, 0f), new Vector3(0.06f, 0.24f, 0.06f), data.ribbon);
            return root;
        }
    }
}
