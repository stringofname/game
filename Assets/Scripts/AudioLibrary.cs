using System;
using UnityEngine;

namespace PersonalStardust
{
    public sealed class AudioLibrary : MonoBehaviour
    {
        private const int SampleRate = 44100;

        private bool muted;
        private AudioSource source;
        private AudioClip collectClip;
        private AudioClip hitClip;
        private AudioClip shieldClip;
        private AudioClip powerUpClip;
        private AudioClip startClip;
        private AudioClip gameOverClip;
        private AudioClip clickClip;

        public void Initialize()
        {
            muted = false;
            source = gameObject.GetComponent<AudioSource>();
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
            }

            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.ignoreListenerPause = true;
            source.volume = 0.58f;

            collectClip = CreateClip("Procedural Collect", 0.13f, CollectSample);
            hitClip = CreateClip("Procedural Hit", 0.22f, HitSample);
            shieldClip = CreateClip("Procedural Shield", 0.24f, ShieldSample);
            powerUpClip = CreateClip("Procedural PowerUp", 0.34f, PowerUpSample);
            startClip = CreateClip("Procedural Start", 0.42f, StartSample);
            gameOverClip = CreateClip("Procedural GameOver", 0.56f, GameOverSample);
            clickClip = CreateClip("Procedural Click", 0.05f, ClickSample);
        }

        public void SetMuted(bool muted)
        {
            this.muted = muted;
            if (source != null)
            {
                source.mute = muted;
            }
        }

        public void PlayCollect(int combo)
        {
            float pitch = Mathf.Lerp(0.92f, 1.55f, Mathf.Clamp01(combo / 8f));
            PlayFeedback(collectClip, 0.42f, pitch);
        }

        public void PlayHit()
        {
            PlayFeedback(hitClip, 0.7f, 0.82f);
        }

        public void PlayShield()
        {
            PlayFeedback(shieldClip, 0.52f, 1f);
        }

        public void PlayPowerUp()
        {
            PlayFeedback(powerUpClip, 0.62f, 1f);
        }

        public void PlayStart()
        {
            PlayFeedback(startClip, 0.55f, 1f);
        }

        public void PlayGameOver()
        {
            PlayFeedback(gameOverClip, 0.65f, 1f);
        }

        public void PlayClick()
        {
            PlayFeedback(clickClip, 0.35f, 1f);
        }

        private void PlayFeedback(AudioClip clip, float volume, float pitch)
        {
            if (muted || source == null || clip == null)
            {
                return;
            }

            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }

        private static AudioClip CreateClip(string name, float seconds, Func<float, float> sampleAtTime)
        {
            int sampleCount = Mathf.CeilToInt(seconds * SampleRate);
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = i / (float)SampleRate;
                samples[i] = Mathf.Clamp(sampleAtTime(t), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float CollectSample(float t)
        {
            float duration = 0.13f;
            float p = Mathf.Clamp01(t / duration);
            float frequency = Mathf.Lerp(780f, 1320f, p);
            float tone = Sine(frequency, t) + Sine(frequency * 1.5f, t) * 0.35f;
            return tone * Envelope(p, 0.02f, 2.4f) * 0.55f;
        }

        private static float HitSample(float t)
        {
            float duration = 0.22f;
            float p = Mathf.Clamp01(t / duration);
            float thump = Sine(Mathf.Lerp(120f, 62f, p), t) * 0.72f;
            float crackle = Noise(t * 9500f) * 0.28f;
            return (thump + crackle) * Envelope(p, 0.01f, 1.8f);
        }

        private static float ShieldSample(float t)
        {
            float duration = 0.24f;
            float p = Mathf.Clamp01(t / duration);
            float sweep = Sine(Mathf.Lerp(360f, 880f, p), t);
            float shimmer = Sine(1320f, t) * 0.24f + Noise(t * 12000f) * 0.08f;
            return (sweep + shimmer) * Envelope(p, 0.04f, 2.1f) * 0.48f;
        }

        private static float PowerUpSample(float t)
        {
            float duration = 0.34f;
            float p = Mathf.Clamp01(t / duration);
            float note = p < 0.33f ? 523.25f : p < 0.66f ? 659.25f : 987.77f;
            float tone = Sine(note, t) + Sine(note * 2f, t) * 0.18f;
            return tone * Envelope(p, 0.03f, 1.4f) * 0.5f;
        }

        private static float StartSample(float t)
        {
            float duration = 0.42f;
            float p = Mathf.Clamp01(t / duration);
            float sweep = Sine(Mathf.Lerp(220f, 660f, p), t);
            float upper = Sine(Mathf.Lerp(440f, 990f, p), t) * 0.28f;
            return (sweep + upper) * Envelope(p, 0.08f, 1.2f) * 0.45f;
        }

        private static float GameOverSample(float t)
        {
            float duration = 0.56f;
            float p = Mathf.Clamp01(t / duration);
            float frequency = Mathf.Lerp(360f, 92f, p);
            float tone = Sine(frequency, t) + Sine(frequency * 0.5f, t) * 0.42f;
            return tone * Envelope(p, 0.04f, 0.9f) * 0.5f;
        }

        private static float ClickSample(float t)
        {
            float duration = 0.05f;
            float p = Mathf.Clamp01(t / duration);
            return (Sine(980f, t) * 0.75f + Noise(t * 18000f) * 0.2f) * Envelope(p, 0.005f, 3.2f) * 0.45f;
        }

        private static float Sine(float frequency, float t)
        {
            return Mathf.Sin(2f * Mathf.PI * frequency * t);
        }

        private static float Envelope(float progress, float attack, float decayPower)
        {
            float attack01 = attack <= 0f ? 1f : Mathf.Clamp01(progress / attack);
            float decay = Mathf.Pow(1f - progress, decayPower);
            return Mathf.SmoothStep(0f, 1f, attack01) * decay;
        }

        private static float Noise(float seed)
        {
            float value = Mathf.Sin(seed * 12.9898f + 78.233f) * 43758.5453f;
            return (value - Mathf.Floor(value)) * 2f - 1f;
        }
    }
}
