using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class DialogueInteraction
{
    public string playerMessage;
    public string npcResponse;
    public float timestamp;

    public DialogueInteraction(string player, string npc)
    {
        playerMessage = player;
        npcResponse = npc;
        timestamp = Time.time;
    }
}

public class AIDialogueNPC : MonoBehaviour
{
    [Header("NPC Identification")]
    public string npcId = "mysterious_stranger";

    [Header("Visual Settings")]
    public Sprite characterIcon;

    [Header("Interaction")]
    public KeyCode interactionKey = KeyCode.E;
    public float interactionRange = 2f;
    public GameObject interactionPrompt;

    [Header("Narrative Impact")]
    public List<string> narrativeFlags = new List<string>();

    [Header("Debug")]
    public bool showDebugInfo = true;

    [Header("Text-to-Speech")]
    [Tooltip("Enable voice synthesis for this NPC")]
    public bool enableVoice = true;

    [Tooltip("Override global voice language (e.g., 'en-us', 'ru-ru'). Leave empty for default.")]
    public string voiceLanguage = "";

    [Tooltip("Speech speed multiplier for this NPC (0.5-2.0)")]
    [Range(0.5f, 2f)]
    public float speechSpeed = 1f;

    [Tooltip("Voice volume for this NPC (0-1)")]
    [Range(0f, 1f)]
    public float voiceVolume = 0.8f;

    private NPCData npcData;
    private List<DialogueInteraction> conversationHistory = new List<DialogueInteraction>();
    private bool playerInRange = false;
    private Transform player;
    private NPCTextToSpeech textToSpeech;

    private void Start()
    {
        LoadNPCData();

        player = PlayerController.Instance.transform;
        if (interactionPrompt != null)
            interactionPrompt.SetActive(false);

        InitializeTextToSpeech();
    }

    private void InitializeTextToSpeech()
    {
        if (!enableVoice)
        {
            if (showDebugInfo)
                Debug.Log($"[AIDialogueNPC] TTS disabled for {npcName}");
            return;
        }

        textToSpeech = GetComponent<NPCTextToSpeech>();
        if (textToSpeech == null)
        {
            textToSpeech = gameObject.AddComponent<NPCTextToSpeech>();
            if (showDebugInfo)
                Debug.Log($"[AIDialogueNPC] Added TTS component to {npcName}");
        }

        ConfigureTTSSettings();
    }

    private void ConfigureTTSSettings()
    {
        if (textToSpeech == null) return;

        float finalSpeed = speechSpeed;
        float finalVolume = voiceVolume;

        if (npcData != null && !string.IsNullOrEmpty(npcData.personality))
        {
            string personality = npcData.personality.ToLower();

            if (personality.Contains("nervous") || personality.Contains("anxious") || personality.Contains("excited"))
            {
                finalSpeed = Mathf.Min(finalSpeed * 1.3f, 2f);
            }
            else if (personality.Contains("calm") || personality.Contains("wise") || personality.Contains("elderly"))
            {
                finalSpeed = Mathf.Max(finalSpeed * 0.8f, 0.5f);
            }
            else if (personality.Contains("energetic") || personality.Contains("young"))
            {
                finalSpeed = Mathf.Min(finalSpeed * 1.1f, 2f);
            }

            if (personality.Contains("quiet") || personality.Contains("shy") || personality.Contains("whisper"))
            {
                finalVolume = Mathf.Max(finalVolume * 0.7f, 0.1f);
            }
            else if (personality.Contains("loud") || personality.Contains("boisterous") || personality.Contains("commanding"))
            {
                finalVolume = Mathf.Min(finalVolume * 1.2f, 1f);
            }
        }

        textToSpeech.UpdateSettings(finalVolume, finalSpeed);

        if (!string.IsNullOrEmpty(voiceLanguage))
        {
            textToSpeech.voiceOverride = voiceLanguage;
        }

        if (showDebugInfo)
            Debug.Log($"[AIDialogueNPC] Configured TTS for {npcName}: Speed={finalSpeed:F2}, Volume={finalVolume:F2}, Language={voiceLanguage}");
    }

    private void LoadNPCData()
    {
        if (NPCDataManager.Instance != null)
        {
            npcData = NPCDataManager.Instance.GetNPCData(npcId);

            if (showDebugInfo)
            {
                Debug.Log($"AIDialogueNPC: Loaded data for '{npcData.npcName}' (ID: {npcId})");
                Debug.Log($"Personality: {npcData.personality}");
            }
        }
        else
        {
            Debug.LogError("AIDialogueNPC: NPCDataManager not found! Make sure it exists in the scene.");
        }
    }

    private void Update()
    {
        if (player == null) return;

        float distance = Vector2.Distance(transform.position, player.position);
        playerInRange = distance <= interactionRange;

        if (interactionPrompt != null)
            interactionPrompt.SetActive(playerInRange);

        if (playerInRange && Input.GetKeyDown(interactionKey))
        {
            if (IsPlayerTypingInInputField())
            {
                return;
            }

            StartDialogue();
        }
    }

    private bool IsPlayerTypingInInputField()
    {
        if (DialogueManager.Instance == null || !DialogueManager.Instance.isDialogueActive)
            return false;

        if (DialogueManager.Instance.playerInputField != null)
        {
            return DialogueManager.Instance.playerInputField.isFocused;
        }

        return false;
    }

    public void StartDialogue()
    {
        if (DialogueManager.Instance != null)
        {
            if (HasTextToSpeech())
            {
                DialogueManager.Instance.npcTextToSpeech = textToSpeech;
                if (showDebugInfo)
                    Debug.Log($"[AIDialogueNPC] Assigned TTS component to DialogueManager for {npcName}");
            }
            else
            {
                DialogueManager.Instance.npcTextToSpeech = null;
                if (showDebugInfo)
                    Debug.Log($"[AIDialogueNPC] No TTS available for {npcName}");
            }

            DialogueManager.Instance.StartDialogue(this);
        }
    }

    public string GetGreeting()
    {
        if (npcData == null)
        {
            return "Hello there, traveler. What brings you to speak with me?";
        }

        if (conversationHistory.Count == 0)
        {
            return npcData.npcGreeting;
        }
        else
        {
            return npcData.npcMeetsAgain;
        }
    }

    public string GetSystemPrompt()
    {
        if (npcData == null)
        {
            return "You are a helpful NPC in a 2D platformer game. Respond helpfully and keep responses concise (1-3 sentences).";
        }

        string conversationContext = "";
        if (conversationHistory.Count > 0)
        {
            conversationContext = "\n\nPrevious conversation summary:";
            foreach (var interaction in conversationHistory)
            {
                conversationContext += $"\nPlayer said: {interaction.playerMessage}";
                conversationContext += $"\nYou responded: {interaction.npcResponse}";
            }
        }

        string specialBehaviorText = "";
        if (npcData.specialBehaviors != null && npcData.specialBehaviors.Count > 0)
        {
            specialBehaviorText = $" Special behaviors: {string.Join(", ", npcData.specialBehaviors)}.";
        }

        string questFlagText = "";
        if (npcData.questFlags != null && npcData.questFlags.Count > 0)
        {
            questFlagText = $" Quest knowledge: {string.Join(", ", npcData.questFlags)}.";
        }

        return $"You are {npcData.npcName}, {npcData.characterDescription}. Your personality is: {npcData.personality}. " +
               $"Your background: {npcData.backgroundStory}.{specialBehaviorText}{questFlagText} " +
               $"You are in a 2D platformer game world. Respond in character, keeping responses concise (1-3 sentences). " +
               $"Be helpful but mysterious. You can give hints about the game world, quests, or lore.{conversationContext}";
    }

    public void AddInteraction(string playerMessage, string npcResponse)
    {
        conversationHistory.Add(new DialogueInteraction(playerMessage, npcResponse));

        if (playerMessage.ToLower().Contains("quest") && !narrativeFlags.Contains("quest_interested"))
        {
            narrativeFlags.Add("quest_interested");
        }
    }

    public bool HasTextToSpeech()
    {
        return enableVoice && textToSpeech != null;
    }

    public string GetVoiceLanguage()
    {
        if (!string.IsNullOrEmpty(voiceLanguage))
            return voiceLanguage;

        return "en-us";
    }

    public NPCTextToSpeech GetTextToSpeechComponent()
    {
        return textToSpeech;
    }

    public void SpeakText(string text, System.Action onComplete = null)
    {
        if (HasTextToSpeech())
        {
            textToSpeech.SpeakText(text, onComplete);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    public string npcName
    {
        get { return npcData != null ? npcData.npcName : "Unknown NPC"; }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRange);

        if (enableVoice && textToSpeech != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, textToSpeech.maxHearingDistance);
        }
    }
}