using UnityEngine;

namespace PersonalStardust
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateGame()
        {
            if (UnityEngine.Object.FindObjectOfType<GameController>() != null)
            {
                return;
            }

            GameObject game = new GameObject("My Stardust Rush");
            game.AddComponent<GameController>();
        }
    }
}
