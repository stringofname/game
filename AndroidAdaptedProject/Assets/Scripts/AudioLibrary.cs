using UnityEngine;

namespace PersonalStardust
{
    public sealed class AudioLibrary : MonoBehaviour
    {
        private bool muted;

        public void Initialize()
        {
            muted = false;
        }

        public void SetMuted(bool muted)
        {
            this.muted = muted;
        }

        public void PlayCollect(int combo)
        {
            PlayFeedback();
        }

        public void PlayHit()
        {
            PlayFeedback();
        }

        public void PlayShield()
        {
            PlayFeedback();
        }

        public void PlayPowerUp()
        {
            PlayFeedback();
        }

        public void PlayStart()
        {
            PlayFeedback();
        }

        public void PlayGameOver()
        {
            PlayFeedback();
        }

        public void PlayClick()
        {
            PlayFeedback();
        }

        private void PlayFeedback()
        {
            if (muted)
            {
                return;
            }
        }
    }
}
