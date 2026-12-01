using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Музика")]
    [SerializeField] private AudioSource musicSource;

    [Header("SFX")]
    [SerializeField] private AudioMixerGroup sfxMixerGroup;
    [SerializeField] private int initialSfxPoolSize = 20;

    private struct ActiveAudioEntry
    {
        public AudioSource Source;
        public float MinCheckTime;
        public float MaxEndTime;
    }

    private AudioClip _previousMusic;
    private readonly Queue<AudioSource> _availableSfxSources = new Queue<AudioSource>();
    private readonly List<ActiveAudioEntry> _playingSfxSources = new List<ActiveAudioEntry>(24);

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            InitializeSfxPool();
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void InitializeSfxPool()
    {
        for (int i = 0; i < initialSfxPoolSize; i++)
        {
            _availableSfxSources.Enqueue(CreatePooledSource());
        }
    }

    private AudioSource CreatePooledSource()
    {
        GameObject audioObj = new GameObject("PooledSFX");
        audioObj.transform.SetParent(transform);

        AudioSource source = audioObj.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        audioObj.SetActive(false);

        return source;
    }

    private void Update()
    {
        if (_playingSfxSources.Count == 0) return;

        float now = Time.unscaledTime;

        for (int i = _playingSfxSources.Count - 1; i >= 0; i--)
        {
            ActiveAudioEntry entry = _playingSfxSources[i];
            AudioSource source = entry.Source;

            if (source == null)
            {
                _playingSfxSources.RemoveAt(i);
                continue;
            }

            if ((now >= entry.MinCheckTime && !source.isPlaying) || now >= entry.MaxEndTime)
            {
                source.Stop();
                source.clip = null;
                source.gameObject.SetActive(false);

                _playingSfxSources.RemoveAt(i);
                _availableSfxSources.Enqueue(source);
            }
        }
    }

    // 1. Метод для музики
    public void PlayMusic(AudioClip musicClip, bool saveCurrentAsPrevious = false)
    {
        if (musicClip == null || musicSource == null) return;
        if (musicSource.clip == musicClip) return;

        if (saveCurrentAsPrevious)
        {
            _previousMusic = musicSource.clip;
        }

        musicSource.clip = musicClip;
        musicSource.loop = true;
        musicSource.Play();
    }

    // 2. Метод для звуків без зміни пітчу
    public void PlaySFX(AudioClip sfxClip, float volume = 1f)
    {
        if (sfxClip == null) return;
        SpawnAudioObject(sfxClip, volume, 1f);
    }

    // 3. Метод для звуків з випадковим пітчем
    public void PlaySFXRandomPitch(AudioClip sfxClip, float volume = 1f, float minPitch = 0.85f, float maxPitch = 1.15f)
    {
        if (sfxClip == null) return;
        float randomPitch = Random.Range(minPitch, maxPitch);
        SpawnAudioObject(sfxClip, volume, randomPitch);
    }

    // Повертає попередню музику
    public void PlayPreviousMusic()
    {
        if (_previousMusic != null)
        {
            PlayMusic(_previousMusic, false);
        }
    }

    // Отримує джерело звуку з пулу та повертає його після завершення програвання (0 B GC Alloc)
    private void SpawnAudioObject(AudioClip clip, float volume, float pitch)
    {
        AudioSource source = _availableSfxSources.Count > 0
            ? _availableSfxSources.Dequeue()
            : CreatePooledSource();

        pitch = Mathf.Clamp(pitch, 0.1f, 3f);

        source.gameObject.SetActive(true);
        source.clip = clip;
        source.volume = volume;
        source.pitch = pitch;
        source.outputAudioMixerGroup = sfxMixerGroup;
        source.Play();

        float duration = clip.length / pitch;
        float now = Time.unscaledTime;

        _playingSfxSources.Add(new ActiveAudioEntry
        {
            Source = source,
            MinCheckTime = now + Mathf.Min(0.05f, duration),
            MaxEndTime = now + duration + 0.25f
        });
    }
}
