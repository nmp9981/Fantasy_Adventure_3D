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
        public const string GameScene = "TestPlateau";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureGameScene()
        {
            if (Object.FindFirstObjectByType<Fantasy.Player.PlayerStats>() != null) return;
            if (SceneManager.GetActiveScene().name == GameScene) return;
            if (Application.CanStreamedLevelBeLoaded(GameScene)) SceneManager.LoadScene(GameScene);
            else Debug.LogWarning($"'{GameScene}' 장면이 Build Settings 에 없습니다. Fantasy/Set Build Scenes 를 실행하세요.");
        }
    }
}
