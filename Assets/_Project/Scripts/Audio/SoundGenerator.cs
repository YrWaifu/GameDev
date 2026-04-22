using UnityEngine;

namespace StealthGame
{
    public static class SoundGenerator
    {
        private const int SampleRate = 44100;

        public static AudioClip GenerateTone(string name, float frequency, float duration, float volume = 0.5f, bool fadeOut = true, float harmonic = 0f)
        {
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / SampleRate;
                float s = Mathf.Sin(2f * Mathf.PI * frequency * t);
                if (harmonic > 0f)
                {
                    s += 0.3f * Mathf.Sin(2f * Mathf.PI * frequency * harmonic * t);
                    s *= 0.77f;
                }
                float env = 1f;
                if (fadeOut)
                {
                    float norm = (float)i / samples;
                    env = Mathf.SmoothStep(0f, 1f, Mathf.Min(norm * 6f, 1f));
                    env *= Mathf.SmoothStep(0f, 1f, Mathf.Min((1f - norm) * 4f, 1f));
                }
                data[i] = s * env * volume;
            }
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip GenerateNoise(string name, float duration, float volume = 0.4f, float lowpass = 0f)
        {
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float n = Random.Range(-1f, 1f);
                if (lowpass > 0f)
                {
                    n = Mathf.Lerp(prev, n, lowpass);
                    prev = n;
                }
                float norm = (float)i / samples;
                float env = Mathf.SmoothStep(0f, 1f, Mathf.Min(norm * 6f, 1f));
                env *= Mathf.SmoothStep(0f, 1f, Mathf.Min((1f - norm) * 4f, 1f));
                data[i] = n * env * volume;
            }
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip GenerateSweep(string name, float freqStart, float freqEnd, float duration, float volume = 0.5f)
        {
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float f = Mathf.Lerp(freqStart, freqEnd, t);
                phase += 2f * Mathf.PI * f / SampleRate;
                float env = Mathf.SmoothStep(0f, 1f, Mathf.Min(t * 6f, 1f));
                env *= Mathf.SmoothStep(0f, 1f, Mathf.Min((1f - t) * 4f, 1f));
                data[i] = Mathf.Sin(phase) * env * volume;
            }
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip GenerateFootstep(string name, float thumpFreq, float duration, float volume, float impactMix)
        {
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;
            float prevNoise = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;

                float f = Mathf.Lerp(thumpFreq * 1.6f, thumpFreq * 0.45f, t);
                phase += 2f * Mathf.PI * f / SampleRate;
                float thump = Mathf.Sin(phase);

                float n = Random.Range(-1f, 1f);
                n = Mathf.Lerp(prevNoise, n, 0.35f);
                prevNoise = n;

                float impactEnv = Mathf.Exp(-t * 45f);
                float thumpEnv = Mathf.Exp(-t * 12f);

                float body = thump * thumpEnv * (1f - impactMix);
                float impact = n * impactEnv * impactMix;
                float sample = body + impact;

                float attack = Mathf.SmoothStep(0f, 1f, Mathf.Min(t * 40f, 1f));

                data[i] = Mathf.Clamp(sample * attack * volume, -1f, 1f);
            }
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip GenerateImpact(string name, float duration = 0.35f, float volume = 0.8f)
        {
            int samples = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[samples];
            float phase = 0f;
            float prevNoise = 0f;
            int bounceOffset = Mathf.CeilToInt(SampleRate * 0.09f);
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;

                float f = Mathf.Lerp(180f, 55f, Mathf.Pow(t, 0.6f));
                phase += 2f * Mathf.PI * f / SampleRate;
                float body = Mathf.Sin(phase);

                float n = Random.Range(-1f, 1f);
                n = Mathf.Lerp(prevNoise, n, 0.3f);
                prevNoise = n;

                float impactEnv = Mathf.Exp(-t * 35f);
                float bodyEnv = Mathf.Exp(-t * 6f);

                float bounce = 0f;
                if (i >= bounceOffset)
                {
                    float bt = (float)(i - bounceOffset) / samples;
                    bounce = Mathf.Sin(phase * 1.2f) * Mathf.Exp(-bt * 22f) * 0.35f;
                }

                float sample = body * bodyEnv * 0.8f + n * impactEnv * 0.45f + bounce;

                float attack = Mathf.SmoothStep(0f, 1f, Mathf.Min(t * 60f, 1f));
                data[i] = Mathf.Clamp(sample * attack * volume, -1f, 1f);
            }
            var clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static AudioClip GenerateJingle(string name)
        {
            float[] freqs = { 523.25f, 659.25f, 783.99f, 1046.5f };
            float noteDur = 0.18f;
            int totalSamples = Mathf.CeilToInt(SampleRate * noteDur * freqs.Length);
            float[] data = new float[totalSamples];
            int idx = 0;
            for (int n = 0; n < freqs.Length; n++)
            {
                int nSamples = Mathf.CeilToInt(SampleRate * noteDur);
                for (int i = 0; i < nSamples && idx < totalSamples; i++, idx++)
                {
                    float t = (float)i / SampleRate;
                    float s = Mathf.Sin(2f * Mathf.PI * freqs[n] * t);
                    float norm = (float)i / nSamples;
                    float env = Mathf.SmoothStep(0f, 1f, Mathf.Min(norm * 12f, 1f));
                    env *= Mathf.SmoothStep(0f, 1f, Mathf.Min((1f - norm) * 3f, 1f));
                    data[idx] = s * env * 0.45f;
                }
            }
            var clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }

    public class GameSounds : MonoBehaviour
    {
        public static GameSounds Instance { get; private set; }

        public AudioClip[] footstepWalkClips;
        public AudioClip[] footstepRunClips;
        public AudioClip alertRisingClip;
        public AudioClip powerNodeHumClip;
        public AudioClip missionCompleteClip;
        public AudioClip gameOverClip;
        public AudioClip doorClip;
        public AudioClip terminalClip;
        public AudioClip throwImpactClip;

        private AudioSource oneShotSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            footstepWalkClips = new[]
            {
                SoundGenerator.GenerateFootstep("footstepWalk0", 130f, 0.14f, 0.55f, 0.3f),
                SoundGenerator.GenerateFootstep("footstepWalk1", 130f, 0.14f, 0.55f, 0.3f),
                SoundGenerator.GenerateFootstep("footstepWalk2", 130f, 0.14f, 0.55f, 0.3f),
            };
            footstepRunClips = new[]
            {
                SoundGenerator.GenerateFootstep("footstepRun0", 130f, 0.17f, 0.85f, 0.5f),
                SoundGenerator.GenerateFootstep("footstepRun1", 130f, 0.17f, 0.85f, 0.5f),
                SoundGenerator.GenerateFootstep("footstepRun2", 130f, 0.17f, 0.85f, 0.5f),
            };
            alertRisingClip = SoundGenerator.GenerateSweep("alertRising", 400f, 900f, 0.5f, 0.35f);
            powerNodeHumClip = SoundGenerator.GenerateTone("powerHum", 220f, 2.0f, 0.3f, true, 1.5f);
            missionCompleteClip = SoundGenerator.GenerateJingle("missionComplete");
            gameOverClip = SoundGenerator.GenerateSweep("gameOver", 500f, 80f, 1.2f, 0.5f);
            doorClip = SoundGenerator.GenerateTone("door", 180f, 0.15f, 0.35f);
            terminalClip = SoundGenerator.GenerateTone("terminal", 880f, 0.08f, 0.3f);
            throwImpactClip = SoundGenerator.GenerateImpact("throwImpact", 0.38f, 0.85f);

            oneShotSource = gameObject.AddComponent<AudioSource>();
            oneShotSource.spatialBlend = 0f;
            oneShotSource.playOnAwake = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play2D(AudioClip clip, float volume = 1f)
        {
            if (clip == null || oneShotSource == null) return;
            oneShotSource.PlayOneShot(clip, volume);
        }

        public static void PlayAt(AudioClip clip, Vector3 position, float volume = 1f)
        {
            if (clip == null) return;
            AudioSource.PlayClipAtPoint(clip, position, volume);
        }
    }
}
