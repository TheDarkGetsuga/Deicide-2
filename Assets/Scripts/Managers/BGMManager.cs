using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class BGMManager : MonoBehaviour
{
    [Header("Audio Settings")]
    public List<AudioClip> songs = new List<AudioClip>();  // Assign tracks in Inspector
    public float crossfadeDuration = 1.5f;                // How long to fade between songs
    public float maxVolume = 1f;                          // Maximum volume for playback

    private AudioSource audioSourceA;
    private AudioSource audioSourceB;
    private AudioSource activeSource;
    private AudioSource inactiveSource;

    private Coroutine crossfadeCoroutine;

    public static BGMManager Instance { get; private set; }

    private void Awake()
    {
        // Singleton setup
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Add two audio sources for crossfading
        audioSourceA = gameObject.AddComponent<AudioSource>();
        audioSourceB = gameObject.AddComponent<AudioSource>();

        audioSourceA.loop = true;
        audioSourceB.loop = true;

        activeSource = audioSourceA;
        inactiveSource = audioSourceB;

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Update()
    {
        // Sync pitch with timescale
        if (activeSource != null) activeSource.pitch = Time.timeScale;
        if (inactiveSource != null) inactiveSource.pitch = Time.timeScale;
    }

    /// <summary>
    /// Play a song by its index in the list
    /// </summary>
    public void PlaySong(int songId)
    {
        if (songId < 0 || songId >= songs.Count)
        {
            Debug.LogWarning("BGMManager: Invalid songId");
            return;
        }

        if (crossfadeCoroutine != null)
            StopCoroutine(crossfadeCoroutine);

        crossfadeCoroutine = StartCoroutine(CrossfadeToSong(songs[songId]));
    }

    private IEnumerator CrossfadeToSong(AudioClip newClip)
    {
        // Set the inactive source to the new song
        inactiveSource.clip = newClip;
        inactiveSource.volume = 0f;
        inactiveSource.Play();

        float t = 0f;

        while (t < crossfadeDuration)
        {
            t += Time.unscaledDeltaTime; // use unscaled time for smooth transition even during timeslow
            float alpha = t / crossfadeDuration;

            activeSource.volume = Mathf.Lerp(maxVolume, 0f, alpha);
            inactiveSource.volume = Mathf.Lerp(0f, maxVolume, alpha);

            yield return null;
        }

        activeSource.Stop();

        // Swap references
        AudioSource temp = activeSource;
        activeSource = inactiveSource;
        inactiveSource = temp;

        activeSource.volume = maxVolume;
        crossfadeCoroutine = null;
    }

    /// <summary>
    /// Play song on scene load based on scene name
    /// </summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Example: you can customize which song plays for each scene
        switch (scene.name)
        {
            case "MainMenu":
                PlaySong(0);
                break;
            case "Level1":
                PlaySong(1);
                break;
        }
    }

    /// <summary>
    /// Stop the currently playing song smoothly
    /// </summary>
    public void StopCurrentSong(float fadeOutDuration = 1.5f)
    {
        if (crossfadeCoroutine != null)
            StopCoroutine(crossfadeCoroutine);

        crossfadeCoroutine = StartCoroutine(FadeOutActive(fadeOutDuration));
    }

    private IEnumerator FadeOutActive(float duration)
    {
        float startVolume = activeSource.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            activeSource.volume = Mathf.Lerp(startVolume, 0f, t / duration);
            yield return null;
        }
        activeSource.Stop();
        activeSource.volume = maxVolume;
    }
}
