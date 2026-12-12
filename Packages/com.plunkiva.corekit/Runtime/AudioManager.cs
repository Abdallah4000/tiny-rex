using UnityEngine;

namespace Plunkiva.Core
{
    /// <summary>
    /// Plays sound effects and music from anywhere, remembers the player's Sound/Music on/off choice.
    ///
    /// SETUP: none. It creates itself on first use with the default values below.
    /// OPTIONAL: add this component to your first scene to change voices, volumes, start music or save keys.
    ///
    ///   AudioManager.PlaySound(clip);        AudioManager.PlayMusic(clip);
    ///   AudioManager.SoundOn = false;        AudioManager.MusicOn = !AudioManager.MusicOn;
    /// </summary>
    public class AudioManager : Singleton<AudioManager>
    {
        [Header("Voices")]
        [Tooltip("How many sound effects can play at the same time.")]
        [Min(1)] [SerializeField] private int sfxVoices = 8;

        [Header("Default volumes")]
        [Tooltip("Volume used by PlaySound(clip) when no volume is given.")]
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 1f;
        [Tooltip("Volume used by PlayMusic(clip) when no volume is given.")]
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.5f;
        [Tooltip("Random pitch +/- applied to each sound so repeats don't sound robotic. 0 = off.")]
        [Range(0f, 0.5f)] [SerializeField] private float pitchVariation = 0.05f;

        [Header("Music")]
        [Tooltip("Optional. Starts looping as soon as the AudioManager is created.")]
        [SerializeField] private AudioClip startMusic;

        [Header("Save keys (PlayerPrefs)")]
        [SerializeField] private string soundSaveKey = "plk_sound";
        [SerializeField] private string musicSaveKey = "plk_music";

        private AudioSource musicSource;
        private AudioSource[] voices;
        private int nextVoice;

        // =========================== Settings ===========================

        /// <summary>Sound effects on/off. Saved.</summary>
        public static bool SoundOn
        {
            get
            {
                AudioManager a = Instance;
                return a == null || PlayerPrefs.GetInt(a.soundSaveKey, 1) == 1;
            }
            set
            {
                AudioManager a = Instance;
                if (a == null) return;
                PlayerPrefs.SetInt(a.soundSaveKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Music on/off. Saved. Mutes/unmutes immediately.</summary>
        public static bool MusicOn
        {
            get
            {
                AudioManager a = Instance;
                return a == null || PlayerPrefs.GetInt(a.musicSaveKey, 1) == 1;
            }
            set
            {
                AudioManager a = Instance;
                if (a == null) return;
                PlayerPrefs.SetInt(a.musicSaveKey, value ? 1 : 0);
                PlayerPrefs.Save();
                a.musicSource.mute = !value;
            }
        }

        // =========================== Sound effects ===========================

        /// <summary>Plays a sound at the default volume. Null clip = does nothing.</summary>
        public static void PlaySound(AudioClip clip)
        {
            if (clip == null) return;
            AudioManager a = Instance;
            if (a != null) a.PlayInternal(clip, a.sfxVolume);
        }

        /// <summary>Plays a sound at a specific volume (0..1). Null clip = does nothing.</summary>
        public static void PlaySound(AudioClip clip, float volume)
        {
            if (clip == null) return;
            AudioManager a = Instance;
            if (a != null) a.PlayInternal(clip, volume);
        }

        /// <summary>
        /// Plays a sound at an exact pitch (1 = normal, 2 = one octave up), without the random pitch variation.
        /// Use it for rising "combo ladders": <c>AudioManager.PlaySound(clip, 1f, AudioManager.Semitones(4));</c>
        /// </summary>
        public static void PlaySound(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            AudioManager a = Instance;
            if (a != null) a.PlayInternal(clip, volume, Mathf.Clamp(pitch, 0.1f, 3f));
        }

        /// <summary>Pitch multiplier for a number of musical semitones (12 = one octave up, negative = down).</summary>
        public static float Semitones(float semitones) => Mathf.Pow(2f, semitones / 12f);

        /// <summary>Plays one random clip from the array. Empty/null array = does nothing.</summary>
        public static void PlayRandomSound(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return;
            PlaySound(clips[Random.Range(0, clips.Length)]);
        }

        public static void PlayRandomSound(AudioClip[] clips, float volume)
        {
            if (clips == null || clips.Length == 0) return;
            PlaySound(clips[Random.Range(0, clips.Length)], volume);
        }

        // =========================== Music ===========================

        /// <summary>Loops a music clip at the default music volume. Same clip already playing = no restart.</summary>
        public static void PlayMusic(AudioClip clip)
        {
            if (clip == null) return;
            AudioManager a = Instance;
            if (a != null) a.PlayMusicInternal(clip, a.musicVolume);
        }

        public static void PlayMusic(AudioClip clip, float volume)
        {
            if (clip == null) return;
            AudioManager a = Instance;
            if (a != null) a.PlayMusicInternal(clip, volume);
        }

        public static void StopMusic()
        {
            if (Exists) Instance.musicSource.Stop();
        }

        // =========================== Internals ===========================

        protected override void OnInitialize()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.mute = PlayerPrefs.GetInt(musicSaveKey, 1) != 1;

            voices = new AudioSource[Mathf.Max(1, sfxVoices)];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }

            if (startMusic != null) PlayMusicInternal(startMusic, musicVolume);
        }

        private void PlayInternal(AudioClip clip, float volume, float pitch = -1f)
        {
            if (PlayerPrefs.GetInt(soundSaveKey, 1) != 1) return;

            AudioSource src = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            src.pitch = pitch > 0f ? pitch : 1f + Random.Range(-pitchVariation, pitchVariation);
            src.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private void PlayMusicInternal(AudioClip clip, float volume)
        {
            musicSource.volume = Mathf.Clamp01(volume);
            musicSource.mute = PlayerPrefs.GetInt(musicSaveKey, 1) != 1;
            if (musicSource.clip == clip && musicSource.isPlaying) return;
            musicSource.clip = clip;
            musicSource.Play();
        }
    }
}
