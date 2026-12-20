using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fantasy
{
    /// <summary>
    /// 어느 장면에서 시작하든 게임 장면(TestPlateau)으로 넘어가게 한다.
    /// 시작한 장면에 플레이어(PlayerStats)가 없으면 게임 장면을 불러온다.
    /// </summary>
    public static class GameBootstrap
    {
        public const string GameScene = "Field";   // 모든 맵을 보여 주는 필드 장면(첫 맵은 MapLoader.startMap = forest)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureGameScene()
        {
            var active = SceneManager.GetActiveScene().name;
            if (active == GameScene || active == "TestPlateau") return;   // 게임 장면·시험 장면은 그대로 둔다
            if (active.StartsWith("InitTestScene")) return;   // 테스트 실행용 임시 장면은 건드리지 않는다
            if (Object.FindFirstObjectByType<Fantasy.Player.PlayerStats>() != null) return;
            if (Application.CanStreamedLevelBeLoaded(GameScene)) SceneManager.LoadScene(GameScene);
            else Debug.LogWarning($"'{GameScene}' 장면이 Build Settings 에 없습니다. Fantasy/Set Build Scenes 를 실행하세요.");
        }
    }
}
