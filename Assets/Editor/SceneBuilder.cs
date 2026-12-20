using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Fantasy.Player;

namespace Fantasy.EditorTools
{
    /// <summary>이동·카메라·툰 셰이더를 확인하는 시험 장면을 만든다. 메뉴: Fantasy/Build Test Scene</summary>
    public static class SceneBuilder
    {
        /// <summary>Build Settings 의 첫 장면을 게임 장면으로 맞춘다.</summary>
        [MenuItem("Fantasy/Set Build Scenes")]
        public static void SetBuildScenes()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Forest.unity", true),       // 첫 맵: 숲(게임 시작 장면)
                new EditorBuildSettingsScene("Assets/Scenes/Plateau.unity", true),      // 두 번째 맵: 고원
                new EditorBuildSettingsScene("Assets/Scenes/TestPlateau.unity", true),  // 시험 장면(테스트용)
            };
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Fantasy/Build Test Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var shader = Shader.Find("Fantasy/ToonLit");

            Material Mat(string path, Color c)
            {
                var m = new Material(shader) { color = c };
                m.SetColor("_BaseColor", c);
                AssetDatabase.CreateAsset(m, path);
                return m;
            }
            System.IO.Directory.CreateDirectory("Assets/Materials");
            var grass = Mat("Assets/Materials/ToonGrass.mat", new Color(0.35f, 0.8f, 0.3f));
            var hero = Mat("Assets/Materials/ToonHero.mat", new Color(0.95f, 0.45f, 0.25f));
            var block = Mat("Assets/Materials/ToonBlock.mat", new Color(0.4f, 0.6f, 0.95f));

            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional; light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground"; ground.transform.localScale = new Vector3(6, 1, 6);
            ground.GetComponent<MeshRenderer>().sharedMaterial = grass;

            for (int i = 0; i < 4; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                b.name = "Block" + i;
                b.transform.position = new Vector3(-6 + i * 4, 0.75f, 8);
                b.transform.localScale = new Vector3(2, 1.5f + i * 0.5f, 2);
                b.GetComponent<MeshRenderer>().sharedMaterial = block;
            }

            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player"; player.transform.position = new Vector3(0, 1.1f, 0);
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            var cc = player.AddComponent<CharacterController>();
            cc.height = 2f; cc.radius = 0.5f;
            player.AddComponent<PlayerController>();
            var stats = player.AddComponent<PlayerStats>();
            player.AddComponent<PlayerCombat>();
            player.GetComponent<MeshRenderer>().sharedMaterial = hero;

            var hud = new GameObject("HUD").AddComponent<Fantasy.UI.GameHUD>();
            hud.player = stats;

            var foe = Mat("Assets/Materials/ToonSlime.mat", new Color(0.9f, 0.35f, 0.6f));
            for (int i = 0; i < 5; i++)
            {
                var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                e.name = "Slime" + i;
                e.transform.position = new Vector3(-10 + i * 5, 0.5f, -12);
                Object.DestroyImmediate(e.GetComponent<SphereCollider>());
                e.AddComponent<Fantasy.Combat.Enemy>();
                e.GetComponent<MeshRenderer>().sharedMaterial = foe;
            }

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<FollowCamera>().target = player.transform;

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/TestPlateau.unity");
            SetBuildScenes();
        }
    }
}
