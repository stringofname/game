using UnityEngine;

namespace PersonalStardust
{
    public sealed class AudioLibrary : MonoBehaviour
    {
        private AudioSource source;
        private AudioClip collectClip;
        private AudioClip hitClip;
        private AudioClip shieldClip;
        private AudioClip powerClip;
        private AudioClip startClip;
        private AudioClip gameOverClip;
        private AudioClip clickClip;

        public void Initialize()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0.42f;

            collectClip = CreateTone("Collect", 880f, 0.08f, 0.18f, 1.8f);
            hitClip = CreateTone("Hit", 110f, 0.16f, 0.28f, 0.65f);
            shieldClip = CreateTone("Shield", 520f, 0.13f, 0.2f, 1.1f);
            powerClip = CreateTone("Power", 660f, 0.18f, 0.24f, 1.45f);
            startClip = CreateTone("Start", 440f, 0.22f, 0.2f, 1.35f);
            gameOverClip = CreateTone("GameOver", 180f, 0.42f, 0.2f, 0.72f);
            clickClip = CreateTone("Click", 360f, 0.05f, 0.1f, 1f);
        }

        public void SetMuted(bool muted)
        {
            if (source != null)
            {
                source.mute = muted;
            }
        }

        public void PlayCollect(int combo)
        {
            Play(collectClip, 0.85f + combo * 0.035f);
        }

        public void PlayHit()
        {
            Play(hitClip, 1f);
        }

        public void PlayShield()
        {
            Play(shieldClip, 1f);
        }

        public void PlayPowerUp()
        {
            Play(powerClip, 1f);
        }

        public void PlayStart()
        {
            Play(startClip, 1f);
        }

        public void PlayGameOver()
        {
            Play(gameOverClip, 1f);
        }

        public void PlayClick()
        {
            Play(clickClip, 1f);
        }

        private void Play(AudioClip clip, float pitch)
        {
            if (source == null || clip == null)
            {
                return;
            }

            source.pitch = pitch;
            source.PlayOneShot(clip);
        }

        private static AudioClip CreateTone(string name, float frequency, float duration, float volume, float pitchEnd)
        {
            const int sampleRate = 44100;
            int sampleCount = Mathf.CeilToInt(sampleRate * duration);
            float[] data = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)sampleRate;
                float life = i / (float)sampleCount;
                float envelope = Mathf.Sin(life * Mathf.PI);
                float pitch = Mathf.Lerp(1f, pitchEnd, life);
                float wave = Mathf.Sin(t * frequency * pitch * Mathf.PI * 2f);
                data[i] = wave * envelope * volume;
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
