using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheRPS.Audio
{
    public class GameAudio : MonoBehaviour
    {
        public const string ResourcePath = "Audio/GameAudio";

        [Header("Clips")]
        [SerializeField] private AudioClip gameOpen;
        [SerializeField] private AudioClip backgroundMusic;
        [SerializeField] private AudioClip click;
        [SerializeField] private AudioClip selectCard;
        [SerializeField] private AudioClip hitEffect;
        [SerializeField] private AudioClip winEffect;
        [SerializeField] private AudioClip defeatEffect;

        [Header("Mix (the player's SETTINGS scale these)")]
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.35f;
        [Range(0f, 1f)] [SerializeField] private float gameOpenVolume = 0.9f;
        [Range(0f, 1f)] [SerializeField] private float clickVolume = 0.6f;
        [Range(0f, 1f)] [SerializeField] private float selectCardVolume = 0.8f;
        [Range(0f, 1f)] [SerializeField] private float hitVolume = 0.9f;
        [Range(0f, 1f)] [SerializeField] private float winVolume = 0.9f;
        [Range(0f, 1f)] [SerializeField] private float defeatVolume = 0.9f;

        [Tooltip("Music level while the win / defeat jingle plays (1 = no change).")]
        [Range(0f, 1f)] [SerializeField] private float musicDuringJingle = 0.25f;

        [Tooltip("A short gap between game_open and the music, in seconds.")]
        [SerializeField] private float musicDelay = 0.1f;

        private static GameAudio instance;

        private static readonly string[] VolumeKeys = { "rps.volume.master", "rps.volume.music", "rps.volume.effects" };
        private static readonly float[] Volumes = { 1f, 1f, 1f };
        private static bool volumesLoaded;

        public static double IntroPosition
        {
            get
            {
                if (instance == null || instance.gameOpen == null || instance.introSource == null) return -1;
                if (instance.introOver) return -1;
                AudioSource source = instance.introSource;

                if (!source.isPlaying || source.clip == null) return 0;
                return (double)source.timeSamples / source.clip.frequency;
            }
        }

        private bool introOver;

        private AudioSource introSource;
        private AudioSource musicSource;
        private AudioLowPassFilter musicFilter;

        private readonly Dictionary<AudioSource, float> sceneSources = new Dictionary<AudioSource, float>();
        private AudioSource effectsSource;
        private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();
        private float musicDuck = 1f;
        private float duckUntil;

        public static void PlaySelectCard() => Play(instance != null ? instance.selectCard : null, instance != null ? instance.selectCardVolume : 0f);

        public static void PlayHit() => Play(instance != null ? instance.hitEffect : null, instance != null ? instance.hitVolume : 0f);

        public static void PlayClick() => Play(instance != null ? instance.click : null, instance != null ? instance.clickVolume : 0f);

        public static void PlayWin()
        {
            if (instance != null) instance.PlayJingle(instance.winEffect, instance.winVolume);
        }

        public static void PlayDefeat()
        {
            if (instance != null) instance.PlayJingle(instance.defeatEffect, instance.defeatVolume);
        }

        public static void SetMusicMood(float pitch, float cutoffHz)
        {
            if (instance == null || instance.musicSource == null) return;

            instance.musicSource.pitch = pitch;
            if (instance.musicFilter == null)
            {
                if (cutoffHz >= 21999f) return;
                instance.musicFilter = instance.musicSource.gameObject.AddComponent<AudioLowPassFilter>();
            }

            instance.musicFilter.cutoffFrequency = cutoffHz;
            instance.musicFilter.enabled = cutoffHz < 21999f;
        }

        public static float EffectsVolume => GetVolume(Channel.Effects);

        private static void Play(AudioClip clip, float volume)
        {
            if (instance == null || clip == null) return;
            instance.effectsSource.PlayOneShot(clip, volume);
        }

        private void PlayJingle(AudioClip clip, float volume)
        {
            if (clip == null) return;
            effectsSource.PlayOneShot(clip, volume);
            duckUntil = Time.unscaledTime + clip.length;
        }

        public enum Channel
        {
            Master,
            Music,
            Effects,
        }

        public static float GetVolume(Channel channel)
        {
            LoadVolumes();
            return Volumes[(int)channel];
        }

        public static void SetVolume(Channel channel, float value)
        {
            LoadVolumes();
            Volumes[(int)channel] = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKeys[(int)channel], Volumes[(int)channel]);
            ApplyVolumes();
        }

        public static void SaveVolumes() => PlayerPrefs.Save();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => volumesLoaded = false;

        private static void LoadVolumes()
        {
            if (volumesLoaded) return;
            volumesLoaded = true;
            for (int i = 0; i < Volumes.Length; i++) Volumes[i] = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKeys[i], 1f));
        }

        private static void ApplyVolumes()
        {
            LoadVolumes();
            AudioListener.volume = Volumes[(int)Channel.Master];
            if (instance != null) instance.ApplySourceVolumes();
        }

        private void ApplySourceVolumes()
        {
            if (musicSource != null) musicSource.volume = musicVolume * Volumes[(int)Channel.Music] * musicDuck;
            if (introSource != null) introSource.volume = gameOpenVolume * Volumes[(int)Channel.Effects];
            if (effectsSource != null) effectsSource.volume = Volumes[(int)Channel.Effects];

            foreach (KeyValuePair<AudioSource, float> scene in sceneSources)
            {
                if (scene.Key != null) scene.Key.volume = scene.Value * Volumes[(int)Channel.Effects];
            }
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            var gone = new List<AudioSource>();
            foreach (AudioSource source in sceneSources.Keys)
            {
                if (source == null) gone.Add(source);
            }

            foreach (AudioSource source in gone) sceneSources.Remove(source);

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (AudioSource source in root.GetComponentsInChildren<AudioSource>(true))
                {
                    if (!sceneSources.ContainsKey(source)) sceneSources.Add(source, source.volume);
                }
            }

            ApplySourceVolumes();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateOnStartup()
        {
            if (instance != null) return;

            var prefab = Resources.Load<GameAudio>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogWarning($"[Audio] Resources/{ResourcePath} not found - the game runs without sound. Run Tools/RPS/Build Game Audio.");
                return;
            }

            Instantiate(prefab).name = "GameAudio";
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            introSource = CreateSource("Intro", loop: false, gameOpenVolume);
            musicSource = CreateSource("Music", loop: true, musicVolume);
            effectsSource = CreateSource("Effects", loop: false, 1f);
            ApplyVolumes();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;

            hitEffect = TrimLeadingSilence(hitEffect);
            selectCard = TrimLeadingSilence(selectCard);
            click = TrimLeadingSilence(click);
        }

        private static AudioClip TrimLeadingSilence(AudioClip clip)
        {
            if (clip == null || clip.loadType != AudioClipLoadType.DecompressOnLoad) return clip;
            if (clip.loadState != AudioDataLoadState.Loaded && !clip.LoadAudioData()) return clip;

            int channels = clip.channels;
            var data = new float[clip.samples * channels];
            if (!clip.GetData(data, 0)) return clip;

            float peak = 0f;
            foreach (float sample in data) peak = Mathf.Max(peak, Mathf.Abs(sample));
            if (peak <= 0f) return clip;

            int first = 0;
            float threshold = peak * 0.03f;
            while (first < data.Length && Mathf.Abs(data[first]) < threshold) first++;

            int startFrame = Mathf.Max(0, first / channels - Mathf.RoundToInt(clip.frequency * 0.004f));
            if (startFrame < clip.frequency * 0.01f) return clip;

            int frames = clip.samples - startFrame;
            var trimmed = new float[frames * channels];
            System.Array.Copy(data, startFrame * channels, trimmed, 0, trimmed.Length);

            AudioClip result = AudioClip.Create(clip.name + " (trimmed)", frames, channels, clip.frequency, false);
            result.SetData(trimmed, 0);
            return result;
        }

        private IEnumerator Start()
        {
            yield return null;
            yield return null;

            double startAt = AudioSettings.dspTime + 0.05;
            if (gameOpen != null)
            {
                introSource.clip = gameOpen;
                introSource.PlayScheduled(startAt);
                startAt += (double)gameOpen.samples / gameOpen.frequency + musicDelay;
            }

            if (backgroundMusic != null)
            {
                musicSource.clip = backgroundMusic;
                musicSource.PlayScheduled(startAt);
            }

            if (gameOpen != null)
            {
                float giveUpAt = Time.realtimeSinceStartup + 5f;
                while (introSource.timeSamples == 0 && Time.realtimeSinceStartup < giveUpAt) yield return null;
                while (introSource.isPlaying) yield return null;
            }

            introOver = true;
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnValidate()
        {
            if (instance == this) ApplySourceVolumes();
        }

        private AudioSource CreateSource(string sourceName, bool loop, float volume)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = volume;
            source.spatialBlend = 0f;
            source.priority = loop ? 0 : 128;
            return source;
        }

        private void Update()
        {
            UpdateMusicDuck();
            if (!PointerPressedThisFrame(out Vector2 position)) return;

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return;

            var pointer = new PointerEventData(eventSystem) { position = position };
            raycastResults.Clear();
            eventSystem.RaycastAll(pointer, raycastResults);
            if (raycastResults.Count == 0) return;

            GameObject hit = raycastResults[0].gameObject;
            GameObject handler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit);
            if (handler == null) handler = ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit);
            if (handler == null) return;

            var selectable = handler.GetComponent<Selectable>();
            if (selectable != null && selectable.isActiveAndEnabled && selectable.IsInteractable())
            {
                PlayClick();
            }
        }

        private void UpdateMusicDuck()
        {
            float target = Time.unscaledTime < duckUntil ? musicDuringJingle : 1f;
            if (Mathf.Approximately(musicDuck, target)) return;

            float speed = target < musicDuck ? 4f : 0.8f;
            musicDuck = Mathf.MoveTowards(musicDuck, target, Time.unscaledDeltaTime * speed);
            ApplySourceVolumes();
        }

        private static bool PointerPressedThisFrame(out Vector2 position)
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                position = mouse.position.ReadValue();
                return true;
            }

            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                position = touch.primaryTouch.position.ReadValue();
                return true;
            }

            position = default;
            return false;
        }
    }
}
