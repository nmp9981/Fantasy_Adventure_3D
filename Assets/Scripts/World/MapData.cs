using System;

namespace Fantasy.World
{
    /// <summary>
    /// 맵 한 개를 설명하는 데이터. Resources/Maps/{id}.json 에서 읽는다.
    /// 색은 "#RRGGBB" 문자열. 길이·위치 단위는 미터. 가로 X, 높이 Y, 깊이 Z.
    /// </summary>
    [Serializable]
    public class MapData
    {
        public string id = "";
        public string name = "";
        /// <summary>플레이어가 움직일 수 있는 가로·깊이의 절반 크기(앞쪽 보이지 않는 벽 위치에 쓴다).</summary>
        public float halfWidth = 46f, halfDepth = 10f;
        /// <summary>처음 시작하는 위치.</summary>
        public float spawnX = -38f, spawnZ = 0f;
        /// <summary>뒤쪽이 트인 맵(바다 등)에 보이지 않는 벽을 세운다.</summary>
        public bool backWall;
        public ThemeData theme = new ThemeData();
        /// <summary>상자·구·원기둥으로 만든 지형과 구조물(충돌 여부 지정).</summary>
        public PieceData[] pieces = new PieceData[0];
        /// <summary>무작위로 흩뿌리는 장식(나무, 바위, 꽃, 버섯 …).</summary>
        public PropRule[] props = new PropRule[0];
        public string monsterColor = "#E65999";
        /// <summary>몬스터 모습: sprout(새싹), horn(뿔), cap(버섯 모자).</summary>
        public string monsterKind = "sprout";
        /// <summary>이 맵의 몬스터가 떨어뜨리는 메소의 범위.</summary>
        public int mesoMin = 10, mesoMax = 60;
        /// <summary>몬스터가 물약을 떨어뜨릴 확률과 그 종류.</summary>
        public float potionChance = 0.2f;
        public string[] potions = new string[0];
        /// <summary>몬스터가 전리품을 떨어뜨릴 확률과 그 id(비우면 없음).</summary>
        public float etcChance = 0.4f;
        public string etc = "";
        public SpawnData[] monsters = new SpawnData[0];
        public PortalData[] portals = new PortalData[0];
        /// <summary>상점 주인들.</summary>
        public NpcData[] npcs = new NpcData[0];
    }

    /// <summary>하늘·안개·햇빛·바닥 색 같은 맵 분위기.</summary>
    [Serializable]
    public class ThemeData
    {
        public string ground = "#73D152", patch = "#9EE666", path = "#DBB373";
        public int patchCount = 26, patchSeed = 11;
        /// <summary>흙길: 가운데 레인을 따라 휘어지는 정도와 크기.</summary>
        public float pathAmp = 1.6f, pathFreq = 0.5f, pathPhase = 0f, pathW = 4.4f, pathD = 3.2f;
        /// <summary>하늘 색. 비워 두면 기본 하늘(Skybox).</summary>
        public string sky = "";
        public bool fog;
        public string fogColor = "#8CBF99";
        public float fogStart = 22f, fogEnd = 70f;
        public string sunColor = "#FFF5DB";
        public float sunIntensity = 1f, sunPitch = 48f, sunYaw = -35f;
        /// <summary>그림자 색: 기본 색을 이 색 쪽으로 shadeMix 만큼 섞는다.</summary>
        public string shadeTint = "#594D99";
        public float shadeMix = 0.45f;
    }

    /// <summary>모양 하나(또는 repeat 로 반복한 줄). kind: box, sphere, cylinder.</summary>
    [Serializable]
    public class PieceData
    {
        public string kind = "box";
        public string name = "Piece";
        public string color = "#FFFFFF";
        /// <summary>반복할 때 홀수 번째에 쓸 색(비우면 color).</summary>
        public string colorAlt = "";
        public bool collider;
        // box: x,z 가운데와 sx,sz 가로·깊이, bottom~top 높이. sphere/cylinder: x,y,z 위치와 sx,sy,sz 크기(Unity 기본 도형 배율).
        public float x, y, z;
        public float sx = 1f, sy = 1f, sz = 1f;
        public float bottom, top;
        public float rotY;
        /// <summary>box 윗면에 얹는 얇은 덮개 색(풀·이끼). 비우면 없음. 충돌 없음.</summary>
        public string cap = "";
        public float capHeight = 0.12f;
        // 반복
        public int repeat = 1;
        public float stepX, stepZ;
        /// <summary>홀수 번째에 더할 z, 3칸마다 순환하는 가로 크기·높이 증가분, 무작위 높이 증가분.</summary>
        public float zAlt, sxCycle, topCycle, topJitter;
        public int seed;
        /// <summary>"bark" 이면 앞면에 껍질 결·뿌리·이끼를 붙인다(나무 기둥 벽용).</summary>
        public string decor = "";
    }

    /// <summary>무작위 장식 규칙. kind: tree, boulder, flower, mushroom, fern, bush, leaf, grass, firefly, lightshaft, canopy, vine.</summary>
    [Serializable]
    public class PropRule
    {
        public string kind = "";
        public int count = 10;
        public int seed = 1;
        public float xMin = -44f, xMax = 44f, zMin = -9f, zMax = 9f;
        /// <summary>|x| 가 이 값보다 작으면 건너뛴다(랜드마크 앞을 비울 때).</summary>
        public float skipX;
        /// <summary>|z| 가 이 값보다 작으면 건너뛴다(길 가운데를 비울 때).</summary>
        public float avoidZ;
        public float minScale = 0.8f, maxScale = 1.2f;
        /// <summary>firefly·canopy·lightshaft 의 높이 범위/기준.</summary>
        public float y, y2;
        public string[] colors = new string[0];
        // tree 모양
        public float trunkW = 0.5f, trunkH = 1.1f, crownY = 3f, crownW = 2.8f, crownH = 2.8f;
        public bool crown2 = true;
    }

    [Serializable]
    public class SpawnData { public float x, z; }

    /// <summary>상점 주인 한 명의 이름과 자리.</summary>
    [Serializable]
    public class NpcData
    {
        public string name = "상인";
        public float x, z;
        /// <summary>"quest" 면 퀘스트 교관, 비어 있으면 상점 주인.</summary>
        public string kind = "";
    }

    /// <summary>다른 맵으로 가는 문.</summary>
    [Serializable]
    public class PortalData
    {
        public string name = "Portal";
        public float x, z;
        public string target = "";
        public string label = "";
        /// <summary>도착 맵에서의 시작 위치.</summary>
        public float arrivalX, arrivalY = 1.1f, arrivalZ;
        public string color = "#80E6FF";
        /// <summary>기둥 없이 바닥에 놓는 낮은 문.</summary>
        public bool flat;
    }
}
