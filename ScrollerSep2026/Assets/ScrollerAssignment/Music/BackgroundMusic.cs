using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// One looping music track for the whole game. It starts by itself in whatever scene the game opens in and is kept
    /// alive across scene loads, so the song carries on from level to level without restarting. It follows the
    /// Master Volume setting (AudioListener.volume) like every other sound.
    /// Track: Assets/Resources/Music/EtchingPlainsNight
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BackgroundMusic : MonoBehaviour
    {
        const string ClipPath = "Music/EtchingPlainsNight";
        const string VolumeKey = "GS_MasterVolume";   // same key the Settings menu saves
        public static BackgroundMusic Instance { get; private set; }

        [Range(0f, 1f)] public float musicVolume = .5f;
        [Min(0f)] public float fadeInSeconds = 2.5f;
        AudioSource source;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance) return;
            var clip = Resources.Load<AudioClip>(ClipPath);
            if (!clip) { Debug.LogWarning("Background music not found at Resources/" + ClipPath); return; }
            var go = new GameObject("Background Music");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<BackgroundMusic>();
            Instance.Play(clip);
        }

        void Play(AudioClip clip)
        {
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
            source = gameObject.AddComponent<AudioSource>();
            source.clip = clip; source.loop = true; source.playOnAwake = false;
            source.spatialBlend = 0f; source.priority = 0; source.ignoreListenerPause = true;
            source.volume = fadeInSeconds > 0f ? 0f : musicVolume;
            source.Play();
        }

        void Update()
        {
            if (source && source.volume < musicVolume) source.volume = Mathf.MoveTowards(source.volume, musicVolume, Time.unscaledDeltaTime * musicVolume / Mathf.Max(.01f, fadeInSeconds));
            else if (source && source.volume > musicVolume) source.volume = musicVolume;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}
