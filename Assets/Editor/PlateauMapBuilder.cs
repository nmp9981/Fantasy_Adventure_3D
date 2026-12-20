using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.EditorTools
{
    /// <summary>
    /// 첫 맵 '바람 고원'을 만든다. 메뉴: Fantasy/Build Plateau Map
    ///
    /// 레이아웃(가로 X: -46..46, 깊이 Z: -10..10, 시작은 왼쪽 끝):
    ///   시작 표지판 → 낮은 디딤돌 → 왼쪽 바위 단상 → 가운데 돌무더기 → 오른쪽 2단 고지 → 오른쪽 끝 절벽
    ///   뒤쪽(+Z)은 층층 절벽 벽, 앞쪽(-Z)은 보이지 않는 벽과 덤불. 길(흙길)이 가운데 레인을 따라 이어진다.
    /// 슬라임은 세 무리(왼쪽·가운데·오른쪽)로 배치한다.
    /// </summary>
    public static class PlateauMapBuilder
    {
        public const string ScenePath = "Assets/Scenes/Plateau.unity";
        static Shader _toon;
        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        static Transform _env;

        [MenuItem("Fantasy/Build Plateau Map")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _toon = Shader.Find("Fantasy/ToonLit");
            _mats.Clear();
            System.IO.Directory.CreateDirectory("Assets/Materials");
            _env = new GameObject("Environment").transform;

            Lighting();
            Ground();
            CliffWalls();
            Platforms();
            Landmarks();
            Decorations();
            Boundaries();
            var player = Player();
            Camera(player);
            Slimes();
            // 왼쪽 끝 포탈 → 숲 오른쪽 끝(숲 포탈에서 떨어진 위치)에 도착
            PortalBuilder.Create(_env, "Portal_ToForest", new Vector3(-44f, 0f, 0f), "Forest", "숲으로", new Vector3(40f, 1.1f, 0f), new Color(0.6f, 1f, 0.6f));

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            SceneBuilder.SetBuildScenes();
        }

        // ── 재질 ──
        static Material Mat(string name, Color c)
        {
            if (_mats.TryGetValue(name, out var m)) return m;
            string path = $"Assets/Materials/Plateau_{name}.mat";
            m = new Material(_toon) { color = c };
            m.SetColor("_BaseColor", c);
            // 어두운 면은 색상을 살짝 푸른 보라로 — 손그림 느낌의 채도 높은 그림자
            m.SetColor("_ShadeColor", Color.Lerp(c, new Color(0.35f, 0.3f, 0.6f), 0.45f));
            AssetDatabase.CreateAsset(m, path);
            _mats[name] = m;
            return m;
        }

        static readonly Color Grass = new Color(0.45f, 0.82f, 0.32f);
        static readonly Color GrassLight = new Color(0.62f, 0.9f, 0.4f);
        static readonly Color Dirt = new Color(0.86f, 0.7f, 0.45f);
        static readonly Color Cliff = new Color(0.72f, 0.58f, 0.45f);
        static readonly Color CliffDark = new Color(0.58f, 0.45f, 0.38f);
        static readonly Color Rock = new Color(0.68f, 0.7f, 0.75f);
        static readonly Color Wood = new Color(0.62f, 0.4f, 0.22f);
        static readonly Color Leaf = new Color(0.2f, 0.65f, 0.3f);
        static readonly Color LeafLight = new Color(0.35f, 0.78f, 0.35f);

        // ── 도우미 ──
        static GameObject Prim(PrimitiveType t, string name, Vector3 pos, Vector3 scale, Material m, bool collider, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : _env, false);
            go.transform.position = pos; go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>윗면이 y=top, 바닥이 y=bottom 인 상자.</summary>
        static GameObject Box(string name, float cx, float cz, float sx, float sz, float bottom, float top, Material m, bool collider = true)
            => Prim(PrimitiveType.Cube, name, new Vector3(cx, (top + bottom) / 2f, cz), new Vector3(sx, top - bottom, sz), m, collider);

        static void Lighting()
        {
            var sun = new GameObject("Sun");
            var l = sun.AddComponent<Light>();
            l.type = LightType.Directional; l.shadows = LightShadows.Soft; l.color = new Color(1f, 0.96f, 0.86f);
            sun.transform.rotation = Quaternion.Euler(48, -35, 0);
        }

        // ── 지형 ──
        static void Ground()
        {
            // 넓은 풀밭(y=0 이 윗면). 보이는 범위 밖까지 이어 카메라가 끝을 보지 않게 한다.
            Box("Ground", 0, 0, 220, 70, -3f, 0f, Mat("Grass", Grass));
            // 풀 무늬(조금 밝은 둥근 얼룩)
            var rng = new System.Random(11);
            for (int i = 0; i < 26; i++)
            {
                float x = Mathf.Lerp(-44, 44, (float)rng.NextDouble()), z = Mathf.Lerp(-9, 9, (float)rng.NextDouble());
                float r = Mathf.Lerp(2f, 5f, (float)rng.NextDouble());
                Prim(PrimitiveType.Cylinder, "GrassPatch", new Vector3(x, 0.01f, z), new Vector3(r, 0.005f, r * 0.7f), Mat("GrassLight", GrassLight), false);
            }
            // 흙길: 가운데 레인을 따라 이어지고 중간에 휘어진다
            for (int i = 0; i < 24; i++)
            {
                float x = -44 + i * 3.8f;
                float z = Mathf.Sin(i * 0.5f) * 1.6f;
                Prim(PrimitiveType.Cylinder, "Path", new Vector3(x, 0.02f, z), new Vector3(4.4f, 0.005f, 3.2f), Mat("Dirt", Dirt), false);
            }
        }

        static void CliffWalls()
        {
            var a = Mat("Cliff", Cliff); var b = Mat("CliffDark", CliffDark);
            // 뒤쪽 층층 절벽 (z = 10 부터 안쪽으로 올라간다)
            for (int i = 0; i < 12; i++)
            {
                float x = -46 + i * 8.4f;
                float h1 = 4f + (i % 3) * 1.2f;
                Box("CliffBack_A" + i, x, 12.5f, 9.2f, 5f, 0f, h1, (i % 2 == 0) ? a : b);
                float topB = h1 + 3.5f;
                Box("CliffBack_B" + i, x + 2f, 16f, 9.2f, 5f, 0f, topB, (i % 2 == 0) ? b : a);   // 이웃과 겹치게 해 틈이 없게 한다
                // 각 절벽 블록 윗면에 얇은 풀 덮개
                Box("CliffBackCap_A" + i, x, 12.5f, 9.2f, 5f, h1, h1 + 0.2f, Mat("Grass", Grass), false);
                Box("CliffBackCap_B" + i, x + 2f, 16f, 9.2f, 5f, topB, topB + 0.2f, Mat("Grass", Grass), false);
            }
            // 좌우 끝 절벽
            for (int s = -1; s <= 1; s += 2)
            {
                Box("CliffEnd" + s, s * 49f, 0, 6f, 30f, 0f, 9f, a);
                Box("CliffEndTop" + s, s * 48f, 0, 4f, 30f, 9f, 9.5f, Mat("Grass", Grass), false);
            }
        }

        static void Platforms()
        {
            var rock = Mat("Rock", Rock); var grass = Mat("Grass", Grass); var cliff = Mat("Cliff", Cliff);
            // 한 칸 높이 디딤돌(윗면 0.6 → 점프 없이 못 올라가도 쉽게 올라감)
            // 카메라(앞쪽 -Z)와 플레이어 사이를 가리지 않도록 레인 뒤쪽(+Z)에 둔다
            Box("Step1", -30, 2.0f, 3.2f, 3.2f, 0f, 0.6f, rock);
            Box("Step2", -26, 3.5f, 3f, 3f, 0f, 1.0f, rock);
            // 왼쪽 바위 단상(윗면 1.0), 위에 풀
            Box("PlatformL", -14, 5f, 8f, 5.5f, 0f, 1.0f, cliff);
            Box("PlatformLTop", -14, 5f, 8.2f, 5.7f, 1.0f, 1.12f, grass, false);
            // 오른쪽 2단 고지(1.0 → 2.0)
            Box("PlatformR1", 12, 5.5f, 10f, 5f, 0f, 1.0f, cliff);
            Box("PlatformR1Top", 12, 5.5f, 10.2f, 5.2f, 1.0f, 1.12f, grass, false);
            Box("PlatformR2", 15, 6.5f, 5f, 3f, 1.0f, 2.0f, cliff);
            Box("PlatformR2Top", 15, 6.5f, 5.2f, 3.2f, 2.0f, 2.12f, grass, false);
            // 앞쪽 낮은 바위 턱
            // 앞쪽이 아니라 뒤쪽에 둔다(카메라가 플레이어를 가리지 않게)
            Box("LedgeFront", 28, 5f, 6f, 4f, 0f, 1.0f, rock);
            Box("LedgeFrontTop", 28, 5f, 6.2f, 4.2f, 1.0f, 1.1f, grass, false);
        }

        static void Landmarks()
        {
            var rock = Mat("Rock", Rock); var wood = Mat("Wood", Wood);
            // 가운데 돌무더기(쌓은 돌탑)
            Box("Cairn1", 0, 7f, 3.2f, 3.2f, 0f, 1.2f, rock);
            Box("Cairn2", 0.2f, 7f, 2.3f, 2.3f, 1.2f, 2.2f, rock);
            Box("Cairn3", -0.1f, 7f, 1.5f, 1.5f, 2.2f, 3.0f, rock);
            Prim(PrimitiveType.Sphere, "CairnTop", new Vector3(0, 3.3f, 7f), Vector3.one * 0.9f, rock, false);

            // 시작 표지판
            // 길 뒤쪽에 세워 카메라 앞을 가리지 않게 한다
            Prim(PrimitiveType.Cylinder, "SignPost", new Vector3(-36, 1.0f, 4.5f), new Vector3(0.18f, 1.0f, 0.18f), wood, false);
            Prim(PrimitiveType.Cube, "SignBoard", new Vector3(-36, 1.9f, 4.5f), new Vector3(1.8f, 0.9f, 0.12f), wood, false);

            // 나무 울타리(길 옆)
            for (int i = 0; i < 12; i++)
            {
                float x = -8 + i * 1.6f;
                Prim(PrimitiveType.Cylinder, "FencePost", new Vector3(x, 0.45f, -7f), new Vector3(0.2f, 0.45f, 0.2f), wood, false);
            }
            Prim(PrimitiveType.Cube, "FenceRail", new Vector3(0.8f, 0.7f, -7f), new Vector3(18.5f, 0.12f, 0.12f), wood, false);
            Prim(PrimitiveType.Cube, "FenceRail2", new Vector3(0.8f, 0.35f, -7f), new Vector3(18.5f, 0.12f, 0.12f), wood, false);
        }

        static void Decorations()
        {
            var rng = new System.Random(7);
            var trunk = Mat("Wood", Wood); var leaf = Mat("Leaf", Leaf); var leaf2 = Mat("LeafLight", LeafLight);
            var rock = Mat("Rock", Rock);
            float R() => (float)rng.NextDouble();

            // 나무: 뒤쪽 줄(절벽 앞)과 앞쪽 줄. 충돌 없음 → 길을 막지 않는다.
            for (int i = 0; i < 22; i++)
            {
                bool back = i % 3 != 0;
                float x = Mathf.Lerp(-44, 44, R());
                float z = back ? Mathf.Lerp(8.2f, 9.6f, R()) : Mathf.Lerp(-9.5f, -8f, R());
                float s = Mathf.Lerp(0.85f, 1.35f, R());
                if (Mathf.Abs(x) < 3f && back) continue;           // 돌무더기 앞은 비움
                Prim(PrimitiveType.Cylinder, "TreeTrunk", new Vector3(x, 1.1f * s, z), new Vector3(0.5f * s, 1.1f * s, 0.5f * s), trunk, false);
                Prim(PrimitiveType.Sphere, "TreeCrown", new Vector3(x, 3.0f * s, z), Vector3.one * 2.8f * s, (i % 2 == 0) ? leaf : leaf2, false);
                Prim(PrimitiveType.Sphere, "TreeCrown2", new Vector3(x + 0.7f * s, 3.8f * s, z), Vector3.one * 1.8f * s, leaf2, false);
            }
            // 바위
            for (int i = 0; i < 18; i++)
            {
                float x = Mathf.Lerp(-44, 44, R()), z = Mathf.Lerp(-9, 9, R());
                if (Mathf.Abs(z) < 2.2f) z += Mathf.Sign(z == 0 ? 1 : z) * 3f;   // 길 가운데는 비움
                float s = Mathf.Lerp(0.5f, 1.3f, R());
                var g = Prim(PrimitiveType.Sphere, "Boulder", new Vector3(x, 0.25f * s, z), new Vector3(1.4f * s, 0.9f * s, 1.1f * s), rock, false);
                g.transform.rotation = Quaternion.Euler(0, R() * 360f, 0);
            }
            // 꽃
            Color[] cols = { new Color(1f, 0.45f, 0.6f), new Color(1f, 0.9f, 0.3f), new Color(0.75f, 0.55f, 1f), Color.white };
            for (int i = 0; i < 60; i++)
            {
                float x = Mathf.Lerp(-44, 44, R()), z = Mathf.Lerp(-9, 9.5f, R());
                var c = cols[i % cols.Length];
                Prim(PrimitiveType.Sphere, "Flower", new Vector3(x, 0.16f, z), Vector3.one * 0.3f, Mat("Flower" + (i % cols.Length), c), false);
            }
            // 덤프: 앞쪽 가장자리 덤불
            for (int i = 0; i < 16; i++)
            {
                float x = -44 + i * 5.8f + R() * 2f;
                Prim(PrimitiveType.Sphere, "Bush", new Vector3(x, 0.45f, -10.2f), new Vector3(2.4f, 1.3f, 1.6f), (i % 2 == 0) ? leaf : leaf2, false);
            }
        }

        static void Boundaries()
        {
            // 앞쪽 보이지 않는 벽(플레이어가 맵 밖으로 나가지 않게)
            var wall = new GameObject("InvisibleWall_Front");
            wall.transform.SetParent(_env, false);
            var bc = wall.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 5, -11f); bc.size = new Vector3(100, 10, 1);
        }

        // ── 플레이어·카메라·몬스터 ──
        static GameObject Player()
        {
            var hero = Mat("Hero", new Color(0.95f, 0.45f, 0.25f));
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player"; player.transform.position = new Vector3(-38f, 1.1f, 0f);
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            var cc = player.AddComponent<CharacterController>();
            cc.height = 2f; cc.radius = 0.5f;
            player.AddComponent<PlayerController>();
            var stats = player.AddComponent<PlayerStats>();
            player.AddComponent<PlayerCombat>();
            player.GetComponent<MeshRenderer>().sharedMaterial = hero;

            var hud = new GameObject("HUD").AddComponent<Fantasy.UI.GameHUD>();
            hud.player = stats;
            return player;
        }

        static void Camera(GameObject player)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.AddComponent<UnityEngine.Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<FollowCamera>().target = player.transform;
        }

        static void Slimes()
        {
            var mat = Mat("Slime", new Color(0.9f, 0.35f, 0.6f));
            // (x, z) 목록: 세 무리
            float[,] spots = {
                { -22, 1.5f }, { -19, -2f }, { -16, 3f },        // 왼쪽 무리
                {   2, -3f }, {   5, 1f }, {   8, -2f }, { 10, 3f },  // 가운데 무리
                {  26, 0f }, {  29, -3f }, {  32, 2f }, { 35, -1f },  // 오른쪽 무리
            };
            var parent = new GameObject("Monsters").transform;
            for (int i = 0; i < spots.GetLength(0); i++)
            {
                var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                e.name = "Slime" + i;
                e.transform.SetParent(parent, false);
                e.transform.position = new Vector3(spots[i, 0], 0.5f, spots[i, 1]);
                Object.DestroyImmediate(e.GetComponent<SphereCollider>());
                e.AddComponent<Fantasy.Combat.Enemy>();
                e.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
        }
    }
}
