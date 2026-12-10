
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource ambientSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Music")]
    [SerializeField] private AudioClip menuMusic;
    [SerializeField] private AudioClip explorationMusic;

    [Header("Ambient")]
    [SerializeField] private AudioClip forestAmbience;

    [Header("Game Over")]
    [SerializeField] private AudioSource gameOverSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        UpdateAudioForScene(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateAudioForScene(scene.name);
    }

    private void UpdateAudioForScene(string sceneName)
    {
        switch (sceneName)
        {
            case "MainMenu":
            case "Map":
                PlayMenuAudio();
                break;

            case "JardimSelvagem":
                PlayGameplayAudio();
                break;
        }
    }

    public void PlayMenuAudio()
    {
        StopAmbient();
        PlayMusic(menuMusic);
    }

    public void PlayGameplayAudio()
    {
        PlayMusic(explorationMusic);
        PlayAmbient(forestAmbience);
    }

    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null)
            return;

        if (musicSource.clip == clip && musicSource.isPlaying)
            return;

        musicSource.Stop();
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
    }

    public void PlayAmbient(AudioClip clip)
    {
        if (clip == null || ambientSource == null)
            return;

        if (ambientSource.clip == clip && ambientSource.isPlaying)
            return;

        ambientSource.Stop();
        ambientSource.clip = clip;
        ambientSource.loop = true;
        ambientSource.Play();
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null || sfxSource == null)
            return;

        sfxSource.PlayOneShot(clip);
    }

    public void StopMusic()
    {
        if (musicSource != null)
            musicSource.Stop();
    }

    public void StopAmbient()
    {
        if (ambientSource != null)
            ambientSource.Stop();
    }

    public void SetMasterVolume(float volume)
    {
        SetVolume("MasterVolume", volume);
    }

    public void SetMusicVolume(float volume)
    {
        SetVolume("MusicVolume", volume);
    }

    public void SetAmbientVolume(float volume)
    {
        SetVolume("AmbientVolume", volume);
    }

    public void SetSFXVolume(float volume)
    {
        SetVolume("SFXVolume", volume);
    }

    private void SetVolume(string parameter, float volume)
    {
        if (audioMixer == null)
            return;

        volume = Mathf.Clamp01(volume);

        float decibels = volume > 0f
            ? Mathf.Log10(volume) * 20f
            : -80f;

        audioMixer.SetFloat(parameter, decibels);
    }

    public void PlayGameOver(AudioClip clip)
    {
        if (clip == null || gameOverSource == null)
            return;

        gameOverSource.Stop();
        gameOverSource.clip = clip;
        gameOverSource.loop = false;
        gameOverSource.Play();
    }

    public void StopGameOver()
    {
        if (gameOverSource != null)
            gameOverSource.Stop();
    }
}