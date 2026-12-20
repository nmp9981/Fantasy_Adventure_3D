using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.EditorTools
{
    /// <summary>
    /// 두 번째 맵 '속삭이는 숲'을 만든다. 메뉴: Fantasy/Build Forest Map
    ///
    /// 레이아웃(가로 X: -46..46, 깊이 Z: -10..10, 시작은 왼쪽 끝):
    ///   고원보다 어둡고 짙은 초록. 뒤쪽은 굵은 나무 기둥 벽, 길 위에 쓰러진 통나무와 그루터기 발판,
    ///   가운데에 큰 속 빈 고목, 오른쪽에 2단 그루터기 언덕. 버섯과 고사리, 햇살 기둥으로 분위기를 낸다.
    /// </summary>
    public static class ForestMapBuilder
    {
        public const string ScenePath = "Assets/Scenes/Forest.unity";
        static Shader _toon, _fx;
        static readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        static Transform _env;

        [MenuItem("Fantasy/Build Forest Map")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _toon = Shader.Find("Fantasy/ToonLit");
            _fx = Shader.Find("Fantasy/FxUnlit");
            _mats.Clear();
            System.IO.Directory.CreateDirectory("Assets/Materials");
            _env = new GameObject("Environment").transform;

            Atmosphere();
            Ground();
            TreeWalls();
            Platforms();
            Landmarks();
            Decorations();
            Details();
            LightShafts();
            Boundaries();
            var player = Player();
            Camera(player);
            Slimes();
            // 오른쪽 끝 포탈 → 고원 왼쪽 끝(고원의 포탈에서 충분히 떨어진 위치)에 도착
            PortalBuilder.Create(_env, "Portal_ToPlateau", new Vector3(44f, 0f, 0f), "Plateau", "고원으로", new Vector3(-38f, 1.1f, 0f), new Color(0.5f, 0.9f, 1f));

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            SceneBuilder.SetBuildScenes();
        }

        // ── 재질 ──
        static Material Mat(string name, Color c)
        {
            if (_mats.TryGetValue(name, out var m)) return m;
            m = new Material(_toon) { color = c };
            m.SetColor("_BaseColor", c);
            m.SetColor("_ShadeColor", Color.Lerp(c, new Color(0.2f, 0.25f, 0.45f), 0.5f));
            AssetDatabase.CreateAsset(m, $"Assets/Materials/Forest_{name}.mat");
            _mats[name] = m;
            return m;
        }

        static readonly Color Moss = new Color(0.26f, 0.58f, 0.28f);
        static readonly Color MossLight = new Color(0.4f, 0.72f, 0.32f);
        static readonly Color Soil = new Color(0.55f, 0.4f, 0.28f);
        static readonly Color Bark = new Color(0.45f, 0.3f, 0.2f);
        static readonly Color BarkDark = new Color(0.33f, 0.22f, 0.17f);
        static readonly Color Leaf = new Color(0.12f, 0.45f, 0.25f);
        static readonly Color LeafLight = new Color(0.22f, 0.6f, 0.3f);
        static readonly Color Stone = new Color(0.55f, 0.6f, 0.62f);

        static GameObject Prim(PrimitiveType t, string name, Vector3 pos, Vector3 scale, Material m, bool collider)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            go.transform.SetParent(_env, false);
            go.transform.position = pos; go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Box(string name, float cx, float cz, float sx, float sz, float bottom, float top, Material m, bool collider = true)
            => Prim(PrimitiveType.Cube, name, new Vector3(cx, (top + bottom) / 2f, cz), new Vector3(sx, top - bottom, sz), m, collider);

        static void Atmosphere()
        {
            var sun = new GameObject("Sun");
            var l = sun.AddComponent<Light>();
            l.type = LightType.Directional; l.shadows = LightShadows.Soft;
            l.color = new Color(0.9f, 1f, 0.8f); l.intensity = 0.95f;
            sun.transform.rotation = Quaternion.Euler(55, -20, 0);
            // 숲 안개: 멀리 있는 것이 초록빛으로 흐려진다
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.55f, 0.75f, 0.6f);
            RenderSettings.fogStartDistance = 22f;
            RenderSettings.fogEndDistance = 70f;
        }

        static void Ground()
        {
            Box("Ground", 0, 0, 220, 70, -3f, 0f, Mat("Moss", Moss));
            var rng = new System.Random(21);
            for (int i = 0; i < 30; i++)
            {
                float x = Mathf.Lerp(-44, 44, (float)rng.NextDouble()), z = Mathf.Lerp(-9, 9, (float)rng.NextDouble());
                float r = Mathf.Lerp(2f, 5f, (float)rng.NextDouble());
                Prim(PrimitiveType.Cylinder, "MossPatch", new Vector3(x, 0.01f, z), new Vector3(r, 0.005f, r * 0.7f), Mat("MossLight", MossLight), false);
            }
            // 낙엽 깔린 흙길
            for (int i = 0; i < 24; i++)
            {
                float x = -44 + i * 3.8f;
                float z = Mathf.Cos(i * 0.6f) * 1.8f;
                Prim(PrimitiveType.Cylinder, "Path", new Vector3(x, 0.02f, z), new Vector3(4.2f, 0.005f, 3f), Mat("Soil", Soil), false);
            }
        }

        // 뒤쪽 굵은 나무 기둥 벽과 좌우 끝 거목
        static void TreeWalls()
        {
            var bark = Mat("Bark", Bark); var dark = Mat("BarkDark", BarkDark);
            var leaf = Mat("Leaf", Leaf); var leaf2 = Mat("LeafLight", LeafLight);
            for (int i = 0; i < 16; i++)
            {
                float x = -46 + i * 6.2f;
                float w = 4.2f + (i % 3) * 0.8f;
                float z = 12f + (i % 2) * 2f;
                Box("TrunkWall" + i, x, z, w, 4.5f, 0f, 22f, (i % 2 == 0) ? bark : dark);
                // 높은 곳의 잎 덩어리(캐노피)
                Prim(PrimitiveType.Sphere, "Canopy" + i, new Vector3(x, 18f, z - 2f), new Vector3(9f, 6f, 6f), (i % 2 == 0) ? leaf : leaf2, false);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Box("GiantTrunk" + s, s * 49f, 0, 6f, 30f, 0f, 24f, bark);
                Prim(PrimitiveType.Sphere, "GiantCanopy" + s, new Vector3(s * 46f, 20f, 0), new Vector3(9f, 8f, 26f), leaf, false);
            }
        }

        static void Platforms()
        {
            var bark = Mat("Bark", Bark); var dark = Mat("BarkDark", BarkDark);
            var moss = Mat("MossLight", MossLight); var stone = Mat("Stone", Stone);
            // 길 뒤쪽(+Z)에 두어 카메라가 플레이어를 가리지 않게 한다
            Box("Stump1", -30, 3.0f, 3f, 3f, 0f, 0.6f, bark);
            Box("Stump2", -26, 4.2f, 3f, 3f, 0f, 1.0f, bark);
            // 쓰러진 통나무(긴 상자) 위로 건너가는 단상
            Box("LogPlatform", -13, 5.5f, 10f, 2.4f, 0f, 1.0f, dark);
            Box("LogPlatformTop", -13, 5.5f, 10.2f, 2.6f, 1.0f, 1.1f, moss, false);
            // 오른쪽 2단 그루터기 언덕(1.0 → 2.0)
            Box("StumpHill1", 14, 5.5f, 9f, 4.5f, 0f, 1.0f, bark);
            Box("StumpHill1Top", 14, 5.5f, 9.2f, 4.7f, 1.0f, 1.1f, moss, false);
            Box("StumpHill2", 16.5f, 6.5f, 4.5f, 2.8f, 1.0f, 2.0f, dark);
            Box("StumpHill2Top", 16.5f, 6.5f, 4.7f, 3f, 2.0f, 2.1f, moss, false);
            // 이끼 낀 바위 턱
            Box("MossLedge", 30, 5f, 6f, 3.6f, 0f, 1.0f, stone);
            Box("MossLedgeTop", 30, 5f, 6.2f, 3.8f, 1.0f, 1.1f, moss, false);
        }

        static void Landmarks()
        {
            var bark = Mat("Bark", Bark); var dark = Mat("BarkDark", BarkDark);
            // 가운데 큰 속 빈 고목: 굵은 기둥 두 개와 위의 잎
            Box("HollowTrunkL", -1.6f, 7f, 2.2f, 3f, 0f, 7f, bark);
            Box("HollowTrunkR", 1.6f, 7f, 2.2f, 3f, 0f, 7f, bark);
            Box("HollowTrunkBack", 0f, 8.4f, 5.4f, 0.8f, 0f, 7f, dark);
            Box("HollowTrunkTop", 0f, 7f, 5.6f, 3f, 5f, 7f, bark);
            Prim(PrimitiveType.Sphere, "HollowCrown", new Vector3(0, 8.5f, 7f), new Vector3(7f, 3.5f, 5f), Mat("Leaf", Leaf), false);

            // 시작 표지판(길 뒤쪽)
            Prim(PrimitiveType.Cylinder, "SignPost", new Vector3(-36, 1.0f, 4.5f), new Vector3(0.18f, 1.0f, 0.18f), bark, false);
            Prim(PrimitiveType.Cube, "SignBoard", new Vector3(-36, 1.9f, 4.5f), new Vector3(1.8f, 0.9f, 0.12f), bark, false);
        }

        static void Decorations()
        {
            var rng = new System.Random(5);
            float R() => (float)rng.NextDouble();
            var bark = Mat("Bark", Bark); var leaf = Mat("Leaf", Leaf); var leaf2 = Mat("LeafLight", LeafLight);
            var stem = Mat("MushStem", new Color(0.95f, 0.92f, 0.82f));
            Color[] caps = { new Color(0.9f, 0.25f, 0.25f), new Color(0.95f, 0.65f, 0.2f), new Color(0.65f, 0.4f, 0.85f) };

            // 앞쪽 줄 나무(충돌 없음)
            for (int i = 0; i < 18; i++)
            {
                float x = Mathf.Lerp(-44, 44, R()), z = Mathf.Lerp(8.2f, 9.8f, R());
                if (Mathf.Abs(x) < 4f) continue;   // 고목 앞은 비움
                float s = Mathf.Lerp(0.9f, 1.5f, R());
                Prim(PrimitiveType.Cylinder, "TreeTrunk", new Vector3(x, 1.4f * s, z), new Vector3(0.7f * s, 1.4f * s, 0.7f * s), bark, false);
                Prim(PrimitiveType.Sphere, "TreeCrown", new Vector3(x, 3.6f * s, z), new Vector3(3.2f * s, 3.4f * s, 3.2f * s), (i % 2 == 0) ? leaf : leaf2, false);
            }
            // 버섯
            for (int i = 0; i < 28; i++)
            {
                float x = Mathf.Lerp(-44, 44, R()), z = Mathf.Lerp(-9, 9.5f, R());
                if (Mathf.Abs(z) < 1.5f) continue;
                float s = Mathf.Lerp(0.6f, 1.4f, R());
                Prim(PrimitiveType.Cylinder, "MushStem", new Vector3(x, 0.25f * s, z), new Vector3(0.22f * s, 0.25f * s, 0.22f * s), stem, false);
                var cap = Prim(PrimitiveType.Sphere, "MushCap", new Vector3(x, 0.55f * s, z), new Vector3(0.9f * s, 0.5f * s, 0.9f * s), Mat("Cap" + (i % 3), caps[i % 3]), false);
            }
            // 고사리(납작한 잎 덩어리)와 돌
            for (int i = 0; i < 40; i++)
            {
                float x = Mathf.Lerp(-44, 44, R()), z = Mathf.Lerp(-9, 9.5f, R());
                float s = Mathf.Lerp(0.6f, 1.2f, R());
                var g = Prim(PrimitiveType.Sphere, "Fern", new Vector3(x, 0.25f * s, z), new Vector3(1.3f * s, 0.5f * s, 0.9f * s), (i % 2 == 0) ? leaf2 : leaf, false);
                g.transform.rotation = Quaternion.Euler(0, R() * 360f, 0);
            }
            for (int i = 0; i < 12; i++)
            {
                float x = Mathf.Lerp(-44, 44, R()), z = Mathf.Lerp(-9, 9, R());
                if (Mathf.Abs(z) < 2f) z += 3f;
                float s = Mathf.Lerp(0.5f, 1.2f, R());
                Prim(PrimitiveType.Sphere, "Boulder", new Vector3(x, 0.25f * s, z), new Vector3(1.4f * s, 0.9f * s, 1.1f * s), Mat("Stone", Stone), false);
            }
            // 앞쪽 가장자리 덤불
            for (int i = 0; i < 16; i++)
            {
                float x = -44 + i * 5.8f + R() * 2f;
                Prim(PrimitiveType.Sphere, "Bush", new Vector3(x, 0.5f, -10.2f), new Vector3(2.6f, 1.4f, 1.6f), (i % 2 == 0) ? leaf : leaf2, false);
            }
        }

        // 다듬기: 나무 껍질 결, 뿌리, 이끼, 위쪽 캐노피, 낙엽, 반딧불. 모두 충돌 없음.
        static void Details()
        {
            var rng = new System.Random(33);
            float R() => (float)rng.NextDouble();
            var barkDeep = Mat("BarkDeep", new Color(0.26f, 0.17f, 0.13f));
            var barkWarm = Mat("BarkWarm", new Color(0.58f, 0.4f, 0.25f));
            var moss = Mat("Moss", Moss); var mossL = Mat("MossLight", MossLight);
            var leaf = Mat("Leaf", Leaf); var leaf2 = Mat("LeafLight", LeafLight);

            // 뒤쪽 나무 기둥 앞면: 세로 껍질 결(어두운 줄)과 밝은 줄, 밑동 뿌리, 이끼
            for (int i = 0; i < 16; i++)
            {
                float x = -46 + i * 6.2f;
                float w = 4.2f + (i % 3) * 0.8f;
                float z = 12f + (i % 2) * 2f;
                float front = z - 2.25f - 0.05f;
                for (int k = 0; k < 5; k++)
                {
                    float rx = x + (k - 2) * (w / 5f) + (R() - 0.5f) * 0.3f;
                    float h = Mathf.Lerp(9f, 20f, R());
                    Box("BarkRidge", rx, front, 0.28f, 0.12f, 0f, h, (k % 2 == 0) ? barkDeep : barkWarm, false);
                }
                // 밑동 뿌리 두 개(납작한 구)
                for (int s = -1; s <= 1; s += 2)
                    Prim(PrimitiveType.Sphere, "Root", new Vector3(x + s * w * 0.42f, 0.3f, front - 0.4f), new Vector3(1.6f, 1.2f, 1.8f), (i % 2 == 0) ? Mat("Bark", Bark) : Mat("BarkDark", BarkDark), false);
                // 이끼: 밑동 위 윗부분
                Prim(PrimitiveType.Sphere, "TrunkMoss", new Vector3(x + (R() - 0.5f) * w * 0.6f, 1.8f + R() * 1.5f, front - 0.1f), new Vector3(1.8f, 1.0f, 0.5f), moss, false);
            }

            // 위쪽 캐노피 띠: 뒤쪽 위에서 잎이 내려와 갈색 벽이 하늘까지 이어지지 않게 한다
            for (int i = 0; i < 14; i++)
            {
                float x = -46 + i * 7f + (R() - 0.5f) * 2f;
                Prim(PrimitiveType.Sphere, "CanopyBand", new Vector3(x, 11f + R() * 2.5f, 8.6f + R() * 1.2f),
                    new Vector3(8f + R() * 3f, 3.5f + R() * 1.5f, 4.5f), (i % 2 == 0) ? leaf : leaf2, false);
            }

            // 길 위쪽에 드리운 덩굴(가는 원기둥)
            for (int i = 0; i < 12; i++)
            {
                float x = -44 + i * 8f + R() * 3f;
                float h = Mathf.Lerp(2.5f, 5f, R());
                Prim(PrimitiveType.Cylinder, "Vine", new Vector3(x, 12f - h * 0.5f, 9f), new Vector3(0.08f, h * 0.5f, 0.08f), leaf2, false);
            }

            // 낙엽(주황·노랑 납작한 타원)
            Color[] fall = { new Color(0.9f, 0.55f, 0.2f), new Color(0.95f, 0.8f, 0.3f), new Color(0.75f, 0.35f, 0.2f) };
            for (int i = 0; i < 70; i++)
            {
                float x = Mathf.Lerp(-44, 44, R()), z = Mathf.Lerp(-9, 9.5f, R());
                var g = Prim(PrimitiveType.Sphere, "FallenLeaf", new Vector3(x, 0.03f, z), new Vector3(0.45f, 0.03f, 0.28f), Mat("Fall" + (i % 3), fall[i % 3]), false);
                g.transform.rotation = Quaternion.Euler(0, R() * 360f, 0);
            }

            // 풀 다발(뾰족한 원뿔 3개씩)
            for (int i = 0; i < 40; i++)
            {
                float x = Mathf.Lerp(-44, 44, R()), z = Mathf.Lerp(-9, 9.5f, R());
                for (int k = 0; k < 3; k++)
                {
                    var g = Prim(PrimitiveType.Cylinder, "GrassBlade", new Vector3(x + (k - 1) * 0.12f, 0.3f, z), new Vector3(0.07f, 0.3f, 0.07f), (k % 2 == 0) ? mossL : leaf2, false);
                    g.transform.rotation = Quaternion.Euler((k - 1) * 14f, 0, (k - 1) * -10f);
                }
            }

            // 반딧불: 작은 발광 구(가산 합성)
            if (_fx != null)
            {
                var fm = new Material(_fx);
                var c = new Color(1f, 1f, 0.55f, 0.9f);
                if (fm.HasProperty("_Color")) fm.SetColor("_Color", c);
                if (fm.HasProperty("_BaseColor")) fm.SetColor("_BaseColor", c);
                AssetDatabase.CreateAsset(fm, "Assets/Materials/Forest_Firefly.mat");
                for (int i = 0; i < 26; i++)
                    Prim(PrimitiveType.Sphere, "Firefly", new Vector3(Mathf.Lerp(-44, 44, R()), Mathf.Lerp(1f, 4.5f, R()), Mathf.Lerp(-6, 9, R())), Vector3.one * 0.14f, fm, false);
            }
        }

        // 캐노피 사이로 내려오는 햇살 기둥(가산 합성, 충돌 없음)
        static void LightShafts()
        {
            if (_fx == null) return;
            var m = new Material(_fx);
            var c = new Color(1f, 0.95f, 0.6f, 0.11f);   // 더 옅게(바닥과 만나는 자국도 덜 눈에 띄게)
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            AssetDatabase.CreateAsset(m, "Assets/Materials/Forest_LightShaft.mat");
            float[] xs = { -34, -20, -6, 8, 22, 36 };
            for (int i = 0; i < xs.Length; i++)
            {
                var g = Prim(PrimitiveType.Cylinder, "LightShaft", new Vector3(xs[i], 5f, 6f + (i % 2) * 2f), new Vector3(1.6f, 6f, 1.6f), m, false);
                g.transform.rotation = Quaternion.Euler(0, 0, -12f);
            }
        }

        static void Boundaries()
        {
            var wall = new GameObject("InvisibleWall_Front");
            wall.transform.SetParent(_env, false);
            var bc = wall.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 5, -11f); bc.size = new Vector3(100, 10, 1);
        }

        static GameObject Player()
        {
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player"; player.transform.position = new Vector3(-38f, 1.1f, 0f);
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            var cc = player.AddComponent<CharacterController>();
            cc.height = 2f; cc.radius = 0.5f;
            player.AddComponent<PlayerController>();
            var stats = player.AddComponent<PlayerStats>();
            player.AddComponent<PlayerCombat>();
            player.GetComponent<MeshRenderer>().sharedMaterial = Mat("Hero", new Color(0.95f, 0.45f, 0.25f));
            var hud = new GameObject("HUD").AddComponent<Fantasy.UI.GameHUD>();
            hud.player = stats;
            return player;
        }

        static void Camera(GameObject player)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.75f, 0.6f);   // 안개색과 맞춘 배경
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<FollowCamera>().target = player.transform;
        }

        static void Slimes()
        {
            var mat = Mat("Slime", new Color(0.35f, 0.8f, 0.9f));
            float[,] spots = {
                { -22, 1.5f }, { -19, -2f }, { -16, 3f },
                {  -6, -3f }, {  -3, 1f }, {   4, -2f }, { 7, 3f },
                {  24, 0f }, {  27, -3f }, {  31, 2f }, { 35, -1f }, { 32, 2.5f },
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
