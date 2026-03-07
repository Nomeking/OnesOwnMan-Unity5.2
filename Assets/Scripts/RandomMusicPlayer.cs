using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RandomMusicPlayer : MonoBehaviour
{
    [SerializeField] private AudioClip[] musicTracks;
    [SerializeField] private bool playOnStart = true;

    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();

        float savedVolume = PlayerPrefs.GetFloat("MusicVolume", 0.7f);
        audioSource.volume = savedVolume;

        if (playOnStart) PlayRandomTrack();
    }

    void Update()
    {
        if (!audioSource.isPlaying) PlayRandomTrack();
    }

    public void PlayRandomTrack()
    {
        if (musicTracks.Length > 0)
        {
            int randomIndex = Random.Range(0, musicTracks.Length);
            audioSource.clip = musicTracks[randomIndex];
            audioSource.Play();
        }
    }

    public void SetVolume(float volume)
    {
        if (audioSource != null)
        {
            audioSource.volume = volume;
        }
    }
}