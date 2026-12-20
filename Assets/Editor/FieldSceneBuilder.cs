using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Fantasy.Player;
using Fantasy.World;

namespace Fantasy.EditorTools
{
    /// <summary>
    /// 모든 맵을 보여 주는 필드 장면(Field.unity)을 만든다. 메뉴: Fantasy/Build Field Scene
    /// 장면에는 햇빛·플레이어·카메라·HUD·MapLoader 만 있고, 지형은 Resources/Maps/*.json 으로 실행 때 짓는다.
    /// </summary>
    public static class FieldSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Field.unity";

        [MenuItem("Fantasy/Build Field Scene")]
        public static void Build()
        {
            var toon = EnsureMaterial("Assets/Resources/Maps/ToonBase.mat", "Fantasy/ToonLit");
            EnsureMaterial("Assets/Resources/Maps/FxBase.mat", "Fantasy/FxUnlit");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48, -35, 0);

            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player"; player.transform.position = new Vector3(-38f, 1.1f, 0f);
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            var cc = player.AddComponent<CharacterController>();
            cc.height = 2f; cc.radius = 0.5f;
            player.AddComponent<PlayerController>();
            var stats = player.AddComponent<PlayerStats>();
            player.AddComponent<PlayerCombat>();
            player.GetComponent<MeshRenderer>().sharedMaterial = toon;

            var hud = new GameObject("HUD").AddComponent<Fantasy.UI.GameHUD>();
            hud.player = stats;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<FollowCamera>().target = player.transform;

            var loader = new GameObject("MapLoader").AddComponent<MapLoader>();
            loader.startMap = "forest"; loader.sun = sun;

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            SceneBuilder.SetBuildScenes();
        }

        static Material EnsureMaterial(string path, string shaderName)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            m = new Material(Shader.Find(shaderName));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
