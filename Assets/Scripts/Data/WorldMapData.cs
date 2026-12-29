using System;
using UnityEngine;

namespace Fantasy.Data
{
    /// <summary>월드맵의 맵 한 곳. x, y 는 배치 좌표(왼쪽 위가 0,0)이다.</summary>
    [Serializable]
    public class WorldMapNode
    {
        public string id, name, level, monsters;
        public float x, y;
        public int region;
        public bool town;
        /// <summary>월드맵에 점을 그리지 않는다. 맵과 포탈은 그대로이고, 그곳에 있을 때만 현재 위치로 보인다.</summary>
        public bool hidden;
    }

    /// <summary>포탈로 이어진 두 맵.</summary>
    [Serializable]
    public class WorldMapLink { public string a, b; public bool hidden; }

    /// <summary>Resources/Game/world_map.json (Design/gen_worldmap.py 가 만든다).</summary>
    [Serializable]
    public class WorldMapData
    {
        public float width, height;
        public string[] regions;
        public WorldMapNode[] maps;
        public WorldMapLink[] links;

        static WorldMapData _instance;

        /// <summary>한 번만 읽어 둔다. 파일이 없으면 null.</summary>
        public static WorldMapData Load()
        {
            if (_instance != null) return _instance;
            var asset = Resources.Load<TextAsset>("Game/world_map");
            return _instance = asset != null ? JsonUtility.FromJson<WorldMapData>(asset.text) : null;
        }

        /// <summary>id 의 맵. 없으면 null.</summary>
        /// <summary>id 맵에서 포탈을 가장 적게 지나는 마을의 id. id 가 마을이면 자기 자신, 모르면 null.</summary>
        public string NearestTown(string id)
        {
            var queue = new System.Collections.Generic.Queue<string>();
            var seen = new System.Collections.Generic.HashSet<string> { id };
            queue.Enqueue(id);
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                var node = Find(at);
                if (node == null) continue;
                if (node.town) return at;
                foreach (var l in links)
                {
                    var next = l.a == at ? l.b : l.b == at ? l.a : null;
                    if (next != null && seen.Add(next)) queue.Enqueue(next);
                }
            }
            return null;
        }

        public WorldMapNode Find(string id)
        {
            foreach (var n in maps) if (n.id == id) return n;
            return null;
        }
    }
}
