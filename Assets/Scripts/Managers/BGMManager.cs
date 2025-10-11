using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using System.Collections.Generic;

public class BGMManager : MonoBehaviour
{
    [Header("Audio Settings")]
    public List<AudioClip> songs = new List<AudioClip>();
    public float crossfadeDuration = 1.5f;
    public float maxVolume = 1f;

    private AudioSource audioSourceA;
    private AudioSource audioSourceB;
    private AudioSource activeSource;
    private AudioSource inactiveSource;

    private Coroutine crossfadeCoroutine;

    public static BGMManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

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
        if (activeSource != null) activeSource.pitch = Time.timeScale;
        if (inactiveSource != null) inactiveSource.pitch = Time.timeScale;
    }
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
        inactiveSource.clip = newClip;
        inactiveSource.volume = 0f;
        inactiveSource.Play();

        float t = 0f;

        while (t < crossfadeDuration)
        {
            t += Time.unscaledDeltaTime;
            float alpha = t / crossfadeDuration;

            activeSource.volume = Mathf.Lerp(maxVolume, 0f, alpha);
            inactiveSource.volume = Mathf.Lerp(0f, maxVolume, alpha);

            yield return null;
        }

        activeSource.Stop();

        AudioSource temp = activeSource;
        activeSource = inactiveSource;
        inactiveSource = temp;

        activeSource.volume = maxVolume;
        crossfadeCoroutine = null;
    }
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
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
