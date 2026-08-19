using UnityEngine;

namespace BrewAndBullets
{
    public sealed class GameFeedback : MonoBehaviour
    {
        private AudioSource source;
        private AudioClip click;
        private AudioClip victory;
        private AudioClip denied;
        private AudioClip raid;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = 0.35f;
            click = MakeTone("UI click", 520f, 0.055f, 0.18f);
            victory = MakeTone("Victory", 690f, 0.24f, 0.28f);
            denied = MakeTone("Denied", 145f, 0.14f, 0.22f);
            raid = MakeTone("Raid", 90f, 0.32f, 0.30f);
        }

        private static AudioClip MakeTone(string name, float frequency, float duration, float volume)
        {
            const int sampleRate = 44100;
            int count = Mathf.CeilToInt(sampleRate * duration);
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float envelope = 1f - i / (float)count;
                samples[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * volume;
            }
            AudioClip clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Play(AudioClip clip) { source.PlayOneShot(clip); }
        public void PlayClick() => Play(click);
        public void PlayVictory() => Play(victory);
        public void PlayDenied() => Play(denied);
        public void PlayRaid() => Play(raid);
        public void Vibrate() { if (Application.isMobilePlatform) Handheld.Vibrate(); }
    }
}
