using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public struct SoundEffect
{
    [Header("Sound Identification")]
    public string groupID;

    [Header("Audio Clips")]
    public AudioClip[] clips;

    [Header("Playback Settings")]
    [Tooltip("Volume multiplier for this sound group (0-1)")]
    [Range(0f, 2f)]
    public float volumeMultiplier;

    [Tooltip("Pitch variation range (0 = no variation)")]
    [Range(0f, 1f)]
    public float pitchVariation;

    [Tooltip("Cooldown between playing sounds from this group (prevents spam)")]
    public float cooldownTime;

    [Header("3D Audio Settings")]
    [Tooltip("How 3D this sound should be (0 = 2D, 1 = full 3D)")]
    [Range(0f, 1f)]
    public float spatialBlend;

    [Tooltip("Maximum distance for 3D audio")]
    public float maxDistance;
}

public class SoundLibrary : MonoBehaviour
{
    [Header("Sound Effects Library")]
    [Tooltip("All sound effect groups available in the game")]
    public SoundEffect[] soundEffects;

    [Header("Default Settings")]
    [Tooltip("Default volume multiplier for sounds without specific settings")]
    public float defaultVolumeMultiplier = 1f;

    [Tooltip("Default pitch variation for sounds without specific settings")]
    public float defaultPitchVariation = 0.1f;

    [Tooltip("Default spatial blend for 3D audio")]
    public float defaultSpatialBlend = 0.7f;

    [Tooltip("Default max distance for 3D audio")]
    public float defaultMaxDistance = 20f;

    [Header("Debug")]
    [Tooltip("Show debug information when sounds are played")]
    public bool debugMode = false;

    private Dictionary<string, float> lastPlayedTime = new Dictionary<string, float>();

    #region Unity Lifecycle

    private void Awake()
    {
        InitializeSoundEffects();
    }

    private void Start()
    {
        ValidateSoundLibrary();
    }

    #endregion

    #region Initialization

    private void InitializeSoundEffects()
    {
        lastPlayedTime.Clear();

        for (int i = 0; i < soundEffects.Length; i++)
        {
            if (soundEffects[i].volumeMultiplier <= 0)
                soundEffects[i].volumeMultiplier = defaultVolumeMultiplier;

            if (soundEffects[i].spatialBlend <= 0)
                soundEffects[i].spatialBlend = defaultSpatialBlend;

            if (soundEffects[i].maxDistance <= 0)
                soundEffects[i].maxDistance = defaultMaxDistance;
        }

        if (debugMode)
            Debug.Log($"[SoundLibrary] Initialized with {soundEffects.Length} sound groups");
    }

    private void ValidateSoundLibrary()
    {
        for (int i = 0; i < soundEffects.Length; i++)
        {
            var soundEffect = soundEffects[i];

            if (string.IsNullOrEmpty(soundEffect.groupID))
            {
                Debug.LogWarning($"[SoundLibrary] Sound effect at index {i} has no groupID!");
                continue;
            }

            if (soundEffect.clips == null || soundEffect.clips.Length == 0)
            {
                Debug.LogWarning($"[SoundLibrary] Sound group '{soundEffect.groupID}' has no audio clips!");
                continue;
            }

            int nullClips = 0;
            for (int j = 0; j < soundEffect.clips.Length; j++)
            {
                if (soundEffect.clips[j] == null)
                    nullClips++;
            }

            if (nullClips > 0)
            {
                Debug.LogWarning($"[SoundLibrary] Sound group '{soundEffect.groupID}' has {nullClips} null clips!");
            }
        }

        if (debugMode)
            Debug.Log("[SoundLibrary] Sound library validation completed");
    }

    #endregion

    #region Public Methods

    public AudioClip GetClipFromName(string groupID)
    {
        var soundEffect = GetSoundEffect(groupID);

        if (soundEffect.clips != null && soundEffect.clips.Length > 0)
        {
            var validClips = new List<AudioClip>();
            foreach (var clip in soundEffect.clips)
            {
                if (clip != null)
                    validClips.Add(clip);
            }

            if (validClips.Count > 0)
            {
                int randomIndex = Random.Range(0, validClips.Count);
                return validClips[randomIndex];
            }
        }

        if (debugMode)
            Debug.LogWarning($"[SoundLibrary] No valid clips found for sound group: '{groupID}'");

        return null;
    }

    public SoundEffect GetSoundEffect(string groupID)
    {
        foreach (var soundEffect in soundEffects)
        {
            if (soundEffect.groupID == groupID)
            {
                return soundEffect;
            }
        }

        if (debugMode)
            Debug.LogWarning($"[SoundLibrary] Sound group not found: '{groupID}'");

        return new SoundEffect
        {
            groupID = groupID,
            clips = new AudioClip[0],
            volumeMultiplier = defaultVolumeMultiplier,
            pitchVariation = defaultPitchVariation,
            cooldownTime = 0f,
            spatialBlend = defaultSpatialBlend,
            maxDistance = defaultMaxDistance
        };
    }

    public bool CanPlaySound(string groupID)
    {
        var soundEffect = GetSoundEffect(groupID);

        if (soundEffect.cooldownTime <= 0)
            return true;

        if (!lastPlayedTime.ContainsKey(groupID))
            return true;

        return Time.time >= lastPlayedTime[groupID] + soundEffect.cooldownTime;
    }

    public void MarkSoundAsPlayed(string groupID)
    {
        lastPlayedTime[groupID] = Time.time;
    }

    public float GetVolumeMultiplier(string groupID)
    {
        var soundEffect = GetSoundEffect(groupID);
        return soundEffect.volumeMultiplier;
    }

    public float GetPitchVariation(string groupID)
    {
        var soundEffect = GetSoundEffect(groupID);
        return soundEffect.pitchVariation;
    }

    public float GetRandomPitch(string groupID)
    {
        float variation = GetPitchVariation(groupID);
        return 1f + Random.Range(-variation, variation);
    }

    #endregion

    #region Utility Methods

    public string[] GetAllSoundGroupIDs()
    {
        string[] groupIDs = new string[soundEffects.Length];
        for (int i = 0; i < soundEffects.Length; i++)
        {
            groupIDs[i] = soundEffects[i].groupID;
        }
        return groupIDs;
    }

    public bool HasSoundGroup(string groupID)
    {
        foreach (var soundEffect in soundEffects)
        {
            if (soundEffect.groupID == groupID)
                return true;
        }
        return false;
    }

    #endregion

    #region Debug Methods

    [ContextMenu("List All Sound Groups")]
    public void ListAllSoundGroups()
    {
        Debug.Log("=== SOUND LIBRARY CONTENTS ===");
        foreach (var soundEffect in soundEffects)
        {
            int validClips = 0;
            if (soundEffect.clips != null)
            {
                foreach (var clip in soundEffect.clips)
                {
                    if (clip != null) validClips++;
                }
            }

            Debug.Log($"Group: '{soundEffect.groupID}' | Clips: {validClips} | Volume: {soundEffect.volumeMultiplier:F2} | Pitch Variation: {soundEffect.pitchVariation:F2}");
        }
        Debug.Log("=== END SOUND LIBRARY ===");
    }

    [ContextMenu("Test Play Sound")]
    public void TestPlaySound()
    {
        if (soundEffects.Length > 0)
        {
            string testGroup = soundEffects[0].groupID;
            Debug.Log($"[SoundLibrary] Testing sound group: '{testGroup}'");

            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.PlaySound2D(testGroup);
            }
            else
            {
                Debug.LogWarning("[SoundLibrary] SoundManager not found for testing!");
            }
        }
    }

    #endregion
}