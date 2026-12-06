using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    /// <summary>
    /// Plays sound effects and the music. Sounds in the world get quieter the further they are
    /// from where the camera is looking, and sounds hidden in the fog of war are not played.
    /// Press M to turn the music on or off.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [Range(0, 1)] public float sfxVolume = 0.7f;
        [Range(0, 1)] public float musicVolume = 0.3f;
        public bool musicOn = true;

        const int Voices = 24;
        AudioSource[] voices;
        int nextVoice;
        AudioSource musicSource;
        readonly Dictionary<SoundId, float> lastPlayed = new Dictionary<SoundId, float>();

        /// <summary>Creates the sound manager the first time anything needs it. It survives restarts.</summary>
        public static SoundManager Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Sound Manager");
            DontDestroyOnLoad(go);
            return go.AddComponent<SoundManager>();
        }

        void Awake()
        {
            Instance = this;
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0f;
            }
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.clip = SoundBank.Music;
            musicSource.volume = musicVolume;
            if (musicOn) musicSource.Play();

            // Make sure something can hear us.
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
        }

        void Update()
        {
            if (GameInput.Pressed(GKey.M)) SetMusic(!musicOn);
            musicSource.volume = musicVolume;
        }

        public void SetMusic(bool on)
        {
            musicOn = on;
            if (on && !musicSource.isPlaying) musicSource.Play();
            if (!on) musicSource.Stop();
        }

        /// <summary>Play an interface sound (not placed in the world).</summary>
        public static void PlayUI(SoundId id, float volume = 1f, float minInterval = 0.05f) =>
            Ensure().PlayInternal(id, volume, minInterval, 1f);

        /// <summary>Play a sound that happens at a place on the map.</summary>
        public static void PlayAt(SoundId id, Vector3 position, float volume = 1f, float minInterval = 0.05f)
        {
            if (Instance == null) return;
            if (FogOfWar.Instance != null && !FogOfWar.Instance.IsVisible(position)) return;
            var cam = Camera.main;
            if (cam != null)
            {
                // Where the camera is looking on the ground
                Vector3 f = cam.transform.forward;
                Vector3 focus = f.y < -0.01f ? cam.transform.position + f * (cam.transform.position.y / -f.y) : cam.transform.position;
                float d = Entity.FlatDistance(position, focus);
                volume *= Mathf.Clamp01(1.25f - d / 40f);
            }
            if (volume < 0.03f) return;
            Instance.PlayInternal(id, volume, minInterval, Random.Range(0.9f, 1.1f));
        }

        void PlayInternal(SoundId id, float volume, float minInterval, float pitch)
        {
            // Don't stack the same sound dozens of times in one instant (big battles).
            if (lastPlayed.TryGetValue(id, out float last) && Time.unscaledTime - last < minInterval) return;
            lastPlayed[id] = Time.unscaledTime;

            var src = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            src.clip = SoundBank.Get(id);
            src.volume = volume * sfxVolume;
            src.pitch = pitch;
            src.Play();
        }

        public void StopMusic() => musicSource.Stop();
        public void ResumeMusic() { if (musicOn && !musicSource.isPlaying) musicSource.Play(); }
    }
}
