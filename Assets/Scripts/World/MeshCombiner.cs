using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fantasy.World
{
    /// <summary>움직이지 않는 도형 여러 개를 재질별 메시 하나로 합쳐 그리기 명령 수를 줄인다.</summary>
    public static class MeshCombiner
    {
        /// <summary>
        /// sources 를 재질·그림자 설정·구역(chunk m 단위, 0 이면 나누지 않음)별로 합쳐 parent 아래에 만든다.
        /// 원본 오브젝트는 남기고(이름·충돌체 유지) 그리는 부품만 없앤다.
        /// </summary>
        /// <param name="owned">새로 만든 메시를 담는다. 호출한 쪽이 지울 때 쓴다.</param>
        /// <param name="cache">같은 모양을 여러 번 만들 때 메시를 다시 쓴다(cacheKey 와 함께).</param>
        public static List<GameObject> Combine(Transform parent, IEnumerable<MeshRenderer> sources, float chunk,
                                               List<Mesh> owned = null, Dictionary<string, Mesh> cache = null, string cacheKey = null)
        {
            var order = new List<(Material mat, ShadowCastingMode cast, bool receive, int cell)>();
            var groups = new Dictionary<(Material, ShadowCastingMode, bool, int), List<MeshRenderer>>();
            foreach (var r in sources)
            {
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || r.sharedMaterial == null) continue;
                int cell = chunk > 0f ? Mathf.FloorToInt(parent.InverseTransformPoint(r.transform.position).x / chunk) : 0;
                var key = (r.sharedMaterial, r.shadowCastingMode, r.receiveShadows, cell);
                if (!groups.TryGetValue(key, out var list)) { groups[key] = list = new List<MeshRenderer>(); order.Add(key); }
                list.Add(r);
            }

            var made = new List<GameObject>();
            foreach (var key in order)
            {
                var list = groups[key];
                string id = cache != null ? cacheKey + "|" + made.Count : null;
                if (id == null || !cache.TryGetValue(id, out var mesh) || mesh == null)
                {
                    var parts = new CombineInstance[list.Count];
                    for (int i = 0; i < list.Count; i++)
                    {
                        parts[i].mesh = list[i].GetComponent<MeshFilter>().sharedMesh;
                        parts[i].transform = parent.worldToLocalMatrix * list[i].transform.localToWorldMatrix;
                    }
                    mesh = new Mesh { name = "Combined", indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(parts, true, true);
                    if (id != null) cache[id] = mesh;
                    owned?.Add(mesh);
                }
                var go = new GameObject("Combined");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = key.mat;
                renderer.shadowCastingMode = key.cast;
                renderer.receiveShadows = key.receive;
                made.Add(go);

                foreach (var r in list)
                {
                    var filter = r.GetComponent<MeshFilter>();
                    Object.DestroyImmediate(r);
                    Object.DestroyImmediate(filter);
                }
            }
            return made;
        }
    }
}
