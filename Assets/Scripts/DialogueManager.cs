using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;

public class DialogueManager : MonoBehaviour
{
    [Header("Visual System UI References")]
    public Image characterIcon;
    public TextMeshProUGUI characterName;
    public TextMeshProUGUI dialogueArea;
    public Animator animator;

    [Header("AI System UI References")]
    public TMP_InputField playerInputField;
    public Button sendButton;
    public Button closeButton;

    [Header("Visual Settings")]
    public float typingSpeed = 0.05f;
    public bool isDialogueActive = false;

    [Header("API Settings")]
    public string apiKey = "INSERT_YOUR_KEY_HERE";
    public string apiUrl = "https://generativelanguage.googleapis.com/v1/models/gemini-1.5-flash:generateContent";

    [Header("Debug")]
    public bool testApiConnection = false;

    [Header("Text-to-Speech Integration")]
    [Tooltip("Enable TTS for all NPC dialogue")]
    public bool enableNPCVoice = true;

    [Tooltip("Current NPC's TTS component (auto-assigned during dialogue)")]
    public NPCTextToSpeech npcTextToSpeech;

    [Tooltip("Show detailed TTS debug information")]
    public bool debugTTS = false;

    [Tooltip("Delay before starting TTS (allows text animation to begin first)")]
    [Range(0f, 2f)]
    public float ttsDelay = 0.2f;

    public bool IsNPCTyping => npcIsTyping;

    [Header("Current Conversation")]
    public AIDialogueNPC currentNPC;

    [Header("Voice Integration")]
    public NPCVoiceInput voiceInput;
    public Button voiceButton;

    public static DialogueManager Instance;

    private bool npcIsTyping = false;
    private Coroutine currentTypingCoroutine;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (sendButton != null) sendButton.onClick.AddListener(SendPlayerMessage);
        if (closeButton != null) closeButton.onClick.AddListener(EndDialogue);
        if (playerInputField != null) playerInputField.onEndEdit.AddListener(OnInputFieldEndEdit);

        if (dialogueArea != null && dialogueArea.transform.parent != null)
            dialogueArea.transform.parent.gameObject.SetActive(false);

        isDialogueActive = false;

        if (testApiConnection)
        {
            StartCoroutine(TestApiConnection());
        }
    }

    private IEnumerator TestApiConnection()
    {
        Debug.Log("Testing API connection...");

        string testJson = @"{
            ""contents"": [
                {
                    ""parts"": [
                        {
                            ""text"": ""Hello, please respond with just 'API test successful'""
                        }
                    ]
                }
            ],
            ""generationConfig"": {
                ""temperature"": 0.1,
                ""maxOutputTokens"": 10
            }
        }";

        string fullUrl = apiUrl + "?key=" + apiKey;

        using (UnityWebRequest request = new UnityWebRequest(fullUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(testJson);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("✓ API Connection Successful!");
            }
            else
            {
                Debug.LogError("✗ API Connection Failed!");
                Debug.LogError("Error: " + request.error);
            }
        }
    }

    private void OnInputFieldEndEdit(string input)
    {
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            SendPlayerMessage();
        }
    }

    public void StartDialogue(AIDialogueNPC npc)
    {
        StopTyping();

        currentNPC = npc;
        isDialogueActive = true;

        SetupTTSForNPC(npc);

        if (dialogueArea != null && dialogueArea.transform.parent != null)
            dialogueArea.transform.parent.gameObject.SetActive(true);

        if (animator != null)
            animator.Play("show");

        if (characterName != null)
            characterName.text = npc.npcName;
        if (characterIcon != null && npc.characterIcon != null)
            characterIcon.sprite = npc.characterIcon;

        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.pState.cutscene = true;

            var rb = PlayerController.Instance.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.velocity = Vector2.zero;
            }
        }

        DisableInput();

        string greeting = npc.GetGreeting();
        StartTyping(greeting, () => {
            EnableInput();
        });
    }

    private void SetupTTSForNPC(AIDialogueNPC npc)
    {
        if (npc != null && npc.HasTextToSpeech())
        {
            npcTextToSpeech = npc.GetTextToSpeechComponent();

            if (debugTTS)
                Debug.Log($"[DialogueManager] TTS enabled for {npc.npcName}");
        }
        else
        {
            npcTextToSpeech = null;

            if (debugTTS)
                Debug.Log($"[DialogueManager] No TTS available for {npc?.npcName}");
        }
    }

    public void SendPlayerMessage()
    {
        if (currentNPC == null)
        {
            Debug.LogWarning("Cannot send message - no active NPC conversation");
            return;
        }

        if (npcIsTyping) return;

        string playerMessage = playerInputField.text.Trim();
        if (string.IsNullOrEmpty(playerMessage)) return;

        DisableInput();
        playerInputField.text = "";

        string thinkingMessage = currentNPC.npcName + " is thinking...";
        StartTyping(thinkingMessage, () => {
            StartCoroutine(GetGeminiResponse(playerMessage));
        }, false);
    }

    private void StartTyping(string message, System.Action onComplete = null, bool useTTS = true)
    {
        StopTyping();

        if (ShouldUseTTS(message, useTTS))
        {
            StartCoroutine(HandleTTSWithDelay(message));
        }

        currentTypingCoroutine = StartCoroutine(TypeMessageCoroutine(message, onComplete));
    }

    private bool ShouldUseTTS(string message, bool useTTS)
    {
        return enableNPCVoice && useTTS && npcTextToSpeech != null && !string.IsNullOrEmpty(message);
    }

    private IEnumerator HandleTTSWithDelay(string message)
    {
        if (ttsDelay > 0)
        {
            yield return new WaitForSeconds(ttsDelay);
        }

        string cleanMessage = CleanMessageForTTS(message);

        if (!string.IsNullOrEmpty(cleanMessage))
        {
            if (debugTTS)
                Debug.Log($"[DialogueManager] Starting TTS: \"{cleanMessage}\"");

            npcTextToSpeech.SpeakText(cleanMessage);
        }
    }

    private string CleanMessageForTTS(string message)
    {
        if (string.IsNullOrEmpty(message)) return "";

        string lowerMessage = message.ToLower();

        string[] systemPhrases =
        {
            "thinking", "processing", "connection issues", "please wait",
            "one moment", "loading", "is thinking", "*connection issues*",
            "processing speech", "generating response"
        };

        foreach (string phrase in systemPhrases)
        {
            if (lowerMessage.Contains(phrase))
            {
                if (debugTTS)
                    Debug.Log($"[DialogueManager] Skipping TTS for system message: \"{message}\"");
                return "";
            }
        }

        string cleanMessage = message.Replace("*", "")
                                    .Replace("_", "")
                                    .Replace("...", ".")
                                    .Replace("  ", " ")
                                    .Trim();

        return cleanMessage;
    }

    private void StopTyping()
    {
        if (currentTypingCoroutine != null)
        {
            StopCoroutine(currentTypingCoroutine);
            currentTypingCoroutine = null;
        }

        npcIsTyping = false;

        if (npcTextToSpeech != null && npcTextToSpeech.IsSpeaking)
        {
            npcTextToSpeech.StopSpeaking(true);

            if (debugTTS)
                Debug.Log("[DialogueManager] Stopped TTS due to typing interruption");
        }
    }

    private IEnumerator TypeMessageCoroutine(string message, System.Action onComplete = null)
    {
        npcIsTyping = true;

        if (dialogueArea != null)
        {
            dialogueArea.text = "";
        }
        else
        {
            Debug.LogError("DialogueArea is NULL!");
            yield break;
        }

        foreach (char letter in message.ToCharArray())
        {
            if (!isDialogueActive || dialogueArea == null) break;

            dialogueArea.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }

        npcIsTyping = false;
        currentTypingCoroutine = null;

        onComplete?.Invoke();
    }

    private void EnableInput()
    {
        if (playerInputField != null && !npcIsTyping && isDialogueActive)
        {
            playerInputField.interactable = true;
            playerInputField.Select();
            playerInputField.ActivateInputField();

            if (voiceInput != null)
            {
                voiceInput.WaitForPlayerVoiceInput();
            }
        }
    }

    private void DisableInput()
    {
        if (playerInputField != null)
        {
            playerInputField.interactable = false;
            playerInputField.DeactivateInputField();
        }

        if (voiceInput != null)
        {
            voiceInput.DisableVoiceInput();
        }
    }

    private IEnumerator GetGeminiResponse(string playerMessage)
    {
        string fullPrompt = currentNPC.GetSystemPrompt() + "\n\nPlayer: " + playerMessage + "\n\nNPC Response:";
        string jsonData = CreateGeminiRequestJson(fullPrompt);
        string fullUrl = apiUrl + "?key=" + apiKey;

        using (UnityWebRequest request = new UnityWebRequest(fullUrl, "POST"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonData);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            string messageToShow = "";

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string responseText = request.downloadHandler.text;
                    string aiResponse = ExtractGeminiResponse(responseText);
                    messageToShow = aiResponse;

                    currentNPC.AddInteraction(playerMessage, aiResponse);
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"JSON parsing error: {e.Message}");
                    messageToShow = "Sorry, I'm having trouble understanding right now.";
                }
            }
            else
            {
                Debug.LogError($"API ERROR - Result: {request.result}");
                Debug.LogError($"Error: {request.error}");
                messageToShow = "*connection issues*";
            }

            StartTyping(messageToShow, () => {
                EnableInput();
            }, true);
        }
    }

    public void EndDialogue()
    {
        StopTyping();

        if (npcTextToSpeech != null)
        {
            npcTextToSpeech.StopSpeaking(true);

            if (debugTTS)
                Debug.Log("[DialogueManager] Stopped TTS - dialogue ended");
        }

        isDialogueActive = false;
        npcTextToSpeech = null;

        DisableInput();

        if (animator != null)
            animator.Play("hide");

        StartCoroutine(HidePanelAfterDelay());

        currentNPC = null;

        if (PlayerController.Instance != null)
        {
            PlayerController.Instance.pState.cutscene = false;

            var rb = PlayerController.Instance.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.velocity = Vector2.zero;
            }
        }
    }

    private IEnumerator HidePanelAfterDelay()
    {
        yield return new WaitForSeconds(0.5f);

        if (dialogueArea != null && dialogueArea.transform.parent != null)
            dialogueArea.transform.parent.gameObject.SetActive(false);
    }

    private string CreateGeminiRequestJson(string prompt)
    {
        string escapedPrompt = prompt.Replace("\"", "\\\"").Replace("\n", "\\n");

        string json = @"{
            ""contents"": [
                {
                    ""parts"": [
                        {
                            ""text"": """ + escapedPrompt + @"""
                        }
                    ]
                }
            ],
            ""generationConfig"": {
                ""temperature"": 0.7,
                ""topK"": 40,
                ""topP"": 0.95,
                ""maxOutputTokens"": 150,
                ""stopSequences"": []
            }
        }";

        return json;
    }

    private string ExtractGeminiResponse(string jsonResponse)
    {
        try
        {
            int textStart = jsonResponse.IndexOf("\"text\"");
            if (textStart == -1) return "I'm having trouble responding right now.";

            textStart = jsonResponse.IndexOf("\"", textStart + 6);
            if (textStart == -1) return "I'm having trouble responding right now.";

            textStart++;

            int textEnd = textStart;
            while (textEnd < jsonResponse.Length)
            {
                if (jsonResponse[textEnd] == '\\')
                {
                    textEnd += 2;
                    continue;
                }
                if (jsonResponse[textEnd] == '"')
                {
                    break;
                }
                textEnd++;
            }

            if (textEnd > textStart && textEnd < jsonResponse.Length)
            {
                string response = jsonResponse.Substring(textStart, textEnd - textStart);
                response = response.Replace("\\n", "\n")
                                 .Replace("\\\"", "\"")
                                 .Replace("\\\\", "\\")
                                 .Replace("\\t", "\t");
                return response.Trim();
            }

            return "I'm having trouble responding right now.";
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error extracting Gemini response: " + e.Message);
            return "I'm having trouble responding right now.";
        }
    }

    #region TTS Control Methods

    public void StopCurrentSpeech()
    {
        if (npcTextToSpeech != null)
        {
            npcTextToSpeech.StopSpeaking(true);
        }
    }

    public bool IsNPCSpeaking()
    {
        return npcTextToSpeech != null && npcTextToSpeech.IsSpeaking;
    }

    public void ToggleTTS()
    {
        enableNPCVoice = !enableNPCVoice;

        if (!enableNPCVoice && npcTextToSpeech != null)
        {
            npcTextToSpeech.StopSpeaking(true);
        }

        if (debugTTS)
            Debug.Log($"[DialogueManager] TTS toggled: {enableNPCVoice}");
    }

    #endregion
}