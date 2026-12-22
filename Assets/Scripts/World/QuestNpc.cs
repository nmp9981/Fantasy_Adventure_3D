using System.Collections.Generic;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.World
{
    /// <summary>퀘스트를 맡기는 교관. 더블클릭하면 대화창이 열린다(창은 HUD 가 띄운다).</summary>
    public class QuestNpc : MonoBehaviour
    {
        /// <summary>지금 맵에 있는 교관들.</summary>
        public static readonly List<QuestNpc> All = new List<QuestNpc>();
        /// <summary>머리 위에 보이는 이름.</summary>
        public string displayName = "교관";
        /// <summary>전직을 맡는 NPC 인가.</summary>
        public bool jobMaster;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        /// <summary>root 아래 바닥의 (x, z)에 앞(-Z, 카메라 쪽)을 보고 선 교관을 만든다.</summary>
        public static QuestNpc Create(Transform root, string displayName, float x, float z, bool jobMaster = false)
        {
            var go = new GameObject("QuestNpc");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(x, 1f, z);
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            Dress(go, jobMaster);
            var npc = go.AddComponent<QuestNpc>();
            npc.displayName = displayName;
            npc.jobMaster = jobMaster;
            return npc;
        }

        /// <summary>교관의 모습(주황 도복, 남색 머리띠와 허리띠, 흰 수염). 대화창의 초상화도 이것을 쓴다.</summary>
        public static void Dress(GameObject go, bool jobMaster = false)
        {
            var model = go.AddComponent<HumanoidModel>();
            model.Apply(jobMaster ? new Color(0.42f, 0.28f, 0.7f) : new Color(0.93f, 0.5f, 0.16f));
            var material = model.GetComponentInChildren<Renderer>().sharedMaterial;
            var body = go.transform.Find("Model");
            var navy = jobMaster ? new Color(0.95f, 0.76f, 0.24f) : new Color(0.16f, 0.2f, 0.42f);   // 띠 색(전직관은 금색)
            var white = new Color(0.96f, 0.95f, 0.9f);

            void Add(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color color)
            {
                var part = GameObject.CreatePrimitive(type);
                part.name = "NpcDress";
                DestroyImmediate(part.GetComponent<Collider>());
                part.transform.SetParent(parent, false);
                part.transform.localPosition = pos; part.transform.localScale = scale;
                var r = part.GetComponent<MeshRenderer>();
                r.sharedMaterial = material;
                var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", color); r.SetPropertyBlock(block);
            }

            Add(body, PrimitiveType.Cube, new Vector3(0f, -0.43f, 0f), new Vector3(0.46f, 0.09f, 0.44f), navy);
            Add(model.Head, PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(1.05f, 0.06f, 1.05f), navy);
            Add(model.Head, PrimitiveType.Sphere, new Vector3(0f, 0.42f, -0.12f), new Vector3(0.36f, 0.36f, 0.36f), white);
            Add(model.Head, PrimitiveType.Sphere, new Vector3(-0.13f, -0.24f, 0.45f), new Vector3(0.28f, 0.11f, 0.1f), white);
            Add(model.Head, PrimitiveType.Sphere, new Vector3(0.13f, -0.24f, 0.45f), new Vector3(0.28f, 0.11f, 0.1f), white);
        }

        /// <summary>마우스 광선이 교관에게 닿는가.</summary>
        public bool Hit(Ray ray) =>
            new Bounds(transform.position + Vector3.up * 0.05f, new Vector3(1.2f, 2.3f, 1f)).IntersectRay(ray);
    }
}
