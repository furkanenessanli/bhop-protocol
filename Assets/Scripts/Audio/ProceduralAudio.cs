using System;
using System.Collections.Generic;
using UnityEngine;

namespace BhopGame.Audio
{
    /// <summary>
    /// Lightweight runtime sound engine. Clips are synthesized once, cached, and
    /// played through a small source pool so rapid footsteps never cut attacks off.
    /// </summary>
    public class ProceduralAudio : MonoBehaviour
    {
        public static ProceduralAudio Instance { get; private set; }

        [Range(0f, 1f)] public float masterVolume = 0.9f;
        [Range(0f, 1f)] public float ambienceVolume = 0.22f;

        private const int SampleRate = 44100;
        private const int SourcePoolSize = 8;
        private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
        private readonly AudioSource[] sourcePool = new AudioSource[SourcePoolSize];
        private AudioSource ambienceSource;
        private int nextSource;
        private string currentAmbience;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            for (int i = 0; i < sourcePool.Length; i++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.dopplerLevel = 0f;
                sourcePool[i] = source;
            }

            ambienceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource.playOnAwake = false;
            ambienceSource.loop = true;
            ambienceSource.spatialBlend = 0f;
            ambienceSource.dopplerLevel = 0f;
        }

        public void PlaySound(string soundType, float volume = 1f)
        {
            if (string.IsNullOrEmpty(soundType)) return;

            AudioClip clip = GenerateClip(soundType);
            if (clip == null) return;

            AudioSource source = sourcePool[nextSource++ % sourcePool.Length];
            source.pitch = GetPitchVariation(soundType);
            source.volume = masterVolume;
            source.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        public void SetMapAmbience(string mapId)
        {
            string ambienceType = GetAmbienceType(mapId);
            if (currentAmbience == ambienceType && ambienceSource.isPlaying) return;

            currentAmbience = ambienceType;
            ambienceSource.Stop();
            ambienceSource.clip = GenerateClip(ambienceType);
            ambienceSource.volume = ambienceVolume * masterVolume;
            ambienceSource.pitch = 1f;
            if (ambienceSource.clip != null) ambienceSource.Play();
        }

        private static string GetAmbienceType(string mapId)
        {
            if (mapId.Contains("cyber") || mapId.Contains("neon")) return "ambient_cyber";
            if (mapId.Contains("ice")) return "ambient_ice";
            if (mapId.Contains("lava") || mapId.Contains("core")) return "ambient_lava";
            if (mapId.Contains("void") || mapId.Contains("final")) return "ambient_void";
            if (mapId.Contains("industrial")) return "ambient_industrial";
            if (mapId.Contains("sakura")) return "ambient_wind";
            return "ambient_desert";
        }

        private static float GetPitchVariation(string soundType)
        {
            switch (soundType)
            {
                case "footstep": return UnityEngine.Random.Range(0.93f, 1.07f);
                case "land":
                case "land_hard": return UnityEngine.Random.Range(0.94f, 1.03f);
                case "swing": return UnityEngine.Random.Range(0.96f, 1.05f);
                case "tick": return UnityEngine.Random.Range(0.98f, 1.04f);
                default: return 1f;
            }
        }

        public AudioClip GenerateClip(string soundType)
        {
            string key = soundType.ToLowerInvariant();
            if (clipCache.TryGetValue(key, out AudioClip cached)) return cached;

            AudioClip clip;
            switch (key)
            {
                case "jump":
                    clip = CreateClip("Jump", 0.14f, t =>
                    {
                        float p = t / 0.14f;
                        float body = Sine(t, Mathf.Lerp(135f, 245f, p)) * ExpDecay(p, 5f);
                        float air = Noise(t, 41f) * Mathf.Sin(p * Mathf.PI) * 0.22f;
                        return body * 0.42f + air;
                    });
                    break;
                case "footstep":
                    clip = CreateClip("Footstep", 0.09f, t =>
                    {
                        float p = t / 0.09f;
                        return (Noise(t, 73f) * 0.32f + Sine(t, 92f) * 0.22f) * ExpDecay(p, 10f);
                    });
                    break;
                case "land":
                    clip = CreateClip("Land", 0.15f, t =>
                    {
                        float p = t / 0.15f;
                        return (Noise(t, 19f) * 0.42f + Sine(t, Mathf.Lerp(105f, 58f, p)) * 0.5f) * ExpDecay(p, 7f);
                    });
                    break;
                case "land_hard":
                    clip = CreateClip("LandHard", 0.28f, t =>
                    {
                        float p = t / 0.28f;
                        float thump = Sine(t, Mathf.Lerp(82f, 42f, p)) * ExpDecay(p, 6f);
                        return thump * 0.72f + Noise(t, 13f) * ExpDecay(p, 9f) * 0.36f;
                    });
                    break;
                case "respawn":
                    clip = CreateClip("Respawn", 0.42f, t =>
                    {
                        float p = t / 0.42f;
                        float sweep = Sine(t, Mathf.Lerp(720f, 170f, p));
                        return sweep * Mathf.Sin(p * Mathf.PI) * 0.42f + Noise(t, 97f) * ExpDecay(p, 5f) * 0.08f;
                    });
                    break;
                case "swing":
                    clip = CreateClip("KnifeSwing", 0.22f, t =>
                    {
                        float p = t / 0.22f;
                        float whoosh = Noise(t, 127f) * Mathf.Pow(Mathf.Sin(p * Mathf.PI), 1.6f);
                        return whoosh * 0.55f + Sine(t, Mathf.Lerp(950f, 280f, p)) * Mathf.Sin(p * Mathf.PI) * 0.12f;
                    });
                    break;
                case "stab":
                    clip = CreateClip("KnifeStab", 0.24f, t =>
                    {
                        float p = t / 0.24f;
                        return (Sine(t, Mathf.Lerp(860f, 190f, p)) * 0.34f + Noise(t, 211f) * 0.3f) * ExpDecay(p, 5f);
                    });
                    break;
                case "inspect":
                    clip = CreateClip("KnifeInspect", 0.18f, t =>
                    {
                        float p = t / 0.18f;
                        return (Sine(t, Mathf.Lerp(420f, 820f, p)) * 0.28f + Sine(t, 1260f) * 0.08f) * ExpDecay(p, 5f);
                    });
                    break;
                case "click":
                    clip = CreateClip("Click", 0.055f, t => Sine(t, 1250f) * ExpDecay(t / 0.055f, 12f) * 0.42f);
                    break;
                case "tick":
                    clip = CreateClip("Tick", 0.035f, t => Sine(t, 1850f) * ExpDecay(t / 0.035f, 14f) * 0.5f);
                    break;
                case "checkpoint":
                    clip = CreateChord("Checkpoint", 0.55f, new[] { 523.25f, 659.25f, 783.99f }, 0.48f);
                    break;
                case "boost":
                    clip = CreateClip("Boost", 0.42f, t =>
                    {
                        float p = t / 0.42f;
                        return (Noise(t, 61f) * 0.18f + Sine(t, Mathf.Lerp(180f, 1050f, p)) * 0.36f) * Mathf.Sin(p * Mathf.PI);
                    });
                    break;
                case "bounce":
                    clip = CreateClip("Bounce", 0.32f, t =>
                    {
                        float p = t / 0.32f;
                        return Sine(t, Mathf.Lerp(160f, 640f, p)) * ExpDecay(p, 3f) * 0.55f;
                    });
                    break;
                case "hazard":
                    clip = CreateClip("Hazard", 0.36f, t =>
                    {
                        float p = t / 0.36f;
                        return (Sine(t, 78f) + Sine(t, 83f)) * 0.25f * Mathf.Sin(p * Mathf.PI);
                    });
                    break;
                case "unbox_win":
                    clip = CreateChord("UnboxWin", 0.75f, new[] { 523.25f, 659.25f, 783.99f }, 0.62f);
                    break;
                case "map_finish":
                    clip = CreateClip("MapFinish", 1.1f, t =>
                    {
                        float p = t / 1.1f;
                        float note = p < 0.33f ? 523.25f : p < 0.66f ? 659.25f : 1046.5f;
                        return Sine(t, note) * Mathf.Lerp(0.62f, 0.18f, p);
                    });
                    break;
                case "ambient_cyber":
                    clip = CreateAmbience("CyberAmbience", 6f, 58f, 116f, 0.08f);
                    break;
                case "ambient_ice":
                    clip = CreateAmbience("IceAmbience", 6f, 210f, 420f, 0.045f);
                    break;
                case "ambient_lava":
                    clip = CreateAmbience("LavaAmbience", 6f, 42f, 67f, 0.10f);
                    break;
                case "ambient_void":
                    clip = CreateAmbience("VoidAmbience", 6f, 31f, 47f, 0.075f);
                    break;
                case "ambient_industrial":
                    clip = CreateAmbience("IndustrialAmbience", 6f, 50f, 100f, 0.075f);
                    break;
                case "ambient_wind":
                    clip = CreateAmbience("WindAmbience", 6f, 145f, 289f, 0.04f);
                    break;
                case "ambient_desert":
                    clip = CreateAmbience("DesertAmbience", 6f, 92f, 184f, 0.035f);
                    break;
                default:
                    return null;
            }

            clipCache[key] = clip;
            return clip;
        }

        private static AudioClip CreateChord(string name, float duration, float[] frequencies, float gain)
        {
            return CreateClip(name, duration, t =>
            {
                float p = t / duration;
                float sum = 0f;
                foreach (float frequency in frequencies) sum += Sine(t, frequency);
                return sum / frequencies.Length * ExpDecay(p, 2.2f) * gain;
            });
        }

        private static AudioClip CreateAmbience(string name, float duration, float low, float high, float gain)
        {
            return CreateClip(name, duration, t =>
            {
                float slowPulse = 0.55f + Mathf.Sin(t * Mathf.PI * 2f / duration) * 0.15f;
                float drone = Sine(t, low) * 0.55f + Sine(t, high) * 0.2f;
                float air = Noise(t, low * 0.37f) * 0.18f;
                return (drone + air) * slowPulse * gain;
            });
        }

        private static AudioClip CreateClip(string name, float duration, Func<float, float> synth)
        {
            int sampleCount = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / SampleRate;
                samples[i] = Mathf.Clamp(synth(t), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Sine(float t, float frequency)
        {
            return Mathf.Sin(2f * Mathf.PI * frequency * t);
        }

        private static float Noise(float t, float seed)
        {
            float a = Mathf.Sin((t * 12347.13f + seed) * 91.73f);
            float b = Mathf.Sin((t * 7319.71f + seed * 2.17f) * 53.11f);
            return (a + b) * 0.5f;
        }

        private static float ExpDecay(float normalizedTime, float sharpness)
        {
            return Mathf.Exp(-Mathf.Clamp01(normalizedTime) * sharpness);
        }
    }
}
