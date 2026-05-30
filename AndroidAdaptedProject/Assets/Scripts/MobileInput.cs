using UnityEngine;

namespace PersonalStardust
{
    public static class MobileInput
    {
        private static Vector2 move;
        private static bool dashPressed;
        private static bool pausePressed;

        public static Vector2 Move
        {
            get { return move; }
        }

        public static bool ShouldShowControls
        {
            get
            {
#if UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR
                return true;
#else
                return Application.isMobilePlatform;
#endif
            }
        }

        public static void SetMove(Vector2 value)
        {
            move = Vector2.ClampMagnitude(value, 1f);
        }

        public static void ClearMove()
        {
            move = Vector2.zero;
        }

        public static void PressDash()
        {
            dashPressed = true;
        }

        public static bool ConsumeDashPressed()
        {
            if (!dashPressed)
            {
                return false;
            }

            dashPressed = false;
            return true;
        }

        public static void PressPause()
        {
            pausePressed = true;
        }

        public static bool ConsumePausePressed()
        {
            if (!pausePressed)
            {
                return false;
            }

            pausePressed = false;
            return true;
        }
    }
}
