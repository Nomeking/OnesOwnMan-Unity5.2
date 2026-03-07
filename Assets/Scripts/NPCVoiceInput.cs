using UnityEngine;
using Whisper;
using Whisper.Utils;
using System.Collections;
using TMPro;

public class NPCVoiceInput : MonoBehaviour
{
    [Header("Voice Input Settings")]
    public KeyCode voiceInputKey = KeyCode.V;
    public float recordingTimeoutSeconds = 8f;
    public bool enableDebugLogs = false;

    [Header("UI Components")]
    public UnityEngine.UI.Button voiceButton;
    public UnityEngine.UI.Image recordingIndicator;

    [Header("Components (Auto-assigned)")]
    public WhisperManager whisperManager;
    public MicrophoneRecord microphoneRecord;
    public DialogueManager dialogueManager;

    private bool isListening;
    private bool isProcessing;
    private Coroutine timeoutCoroutine;
    private string originalPlaceholderText = "Type your response...";

    #region Unity Lifecycle

    void Start()
    {
        InitializeComponents();
        InitializeWhisperModel();
    }

    void Update()
    {
        HandleVoiceInput();
        PreventVoiceKeyInInput();
    }

    private void PreventVoiceKeyInInput()
    {
        if (dialogueManager.playerInputField != null &&
            dialogueManager.playerInputField.text.Contains("v") ||
            dialogueManager.playerInputField.text.Contains("V"))
        {
            string cleanText = dialogueManager.playerInputField.text.Replace("v", "").Replace("V", "");
            if (cleanText != dialogueManager.playerInputField.text)
            {
                dialogueManager.playerInputField.text = cleanText;
            }
        }
    }

    void OnDestroy()
    {
        UnsubscribeFromEvents();
    }

    #endregion

    #region Initialization

    private void InitializeComponents()
    {
        if (whisperManager == null) whisperManager = GetComponent<WhisperManager>();
        if (microphoneRecord == null) microphoneRecord = GetComponent<MicrophoneRecord>();
        if (dialogueManager == null) dialogueManager = GetComponent<DialogueManager>();

        if (!ValidateComponents())
        {
            enabled = false;
            return;
        }

        SubscribeToEvents();
        SetupUIElements();
        StorePlaceholderText();

        if (enableDebugLogs)
            Debug.Log("[Voice] Voice integration initialized successfully");
    }

    private void SetupUIElements()
    {
        if (voiceButton != null)
        {
            voiceButton.onClick.AddListener(ToggleVoiceRecording);
            UpdateVoiceButton();
        }

        if (recordingIndicator != null)
        {
            recordingIndicator.color = Color.white;
            recordingIndicator.gameObject.SetActive(false);
        }

        if (dialogueManager.playerInputField != null)
        {
            dialogueManager.playerInputField.onValueChanged.AddListener(OnInputFieldChanged);
        }
    }

    private void OnInputFieldChanged(string newValue)
    {
        if (newValue == "v" || newValue == "V")
        {
            dialogueManager.playerInputField.text = "";
        }
    }

    private void ToggleVoiceRecording()
    {
        if (!CanUseVoiceInput()) return;

        if (isListening)
            StopVoiceRecording();
        else
            StartVoiceRecording();
    }

    private bool ValidateComponents()
    {
        if (whisperManager == null || microphoneRecord == null || dialogueManager == null)
        {
            Debug.LogError("[Voice] Missing required components! Ensure WhisperManager, MicrophoneRecord, and DialogueManager are attached.");
            return false;
        }

        if (dialogueManager.playerInputField == null)
        {
            Debug.LogError("[Voice] DialogueManager.playerInputField is null! Voice input requires a valid input field.");
            return false;
        }

        return true;
    }

    private void SubscribeToEvents()
    {
        whisperManager.OnNewSegment += OnSpeechSegmentReceived;
        microphoneRecord.OnRecordStop += OnRecordingComplete;
    }

    private void UnsubscribeFromEvents()
    {
        if (whisperManager != null)
            whisperManager.OnNewSegment -= OnSpeechSegmentReceived;

        if (microphoneRecord != null)
            microphoneRecord.OnRecordStop -= OnRecordingComplete;
    }

    private void StorePlaceholderText()
    {
        var placeholder = GetInputFieldPlaceholder();
        if (placeholder != null)
        {
            originalPlaceholderText = placeholder.text;
        }
    }

    private async void InitializeWhisperModel()
    {
        await System.Threading.Tasks.Task.Yield();

        if (whisperManager.IsLoaded)
        {
            if (enableDebugLogs)
                Debug.Log("[Voice] Whisper model already loaded");
            return;
        }

        try
        {
            await whisperManager.InitModel();

            if (enableDebugLogs && whisperManager.IsLoaded)
            {
                Debug.Log("[Voice] Whisper model loaded successfully");
            }
        }
        catch (System.Exception e)
        {
            if (enableDebugLogs)
                Debug.LogError($"[Voice] Error initializing Whisper: {e.Message}");
        }
    }

    #endregion

    #region Input Handling

    private void HandleVoiceInput()
    {
        if (!CanUseVoiceInput()) return;

        if (Input.GetKeyDown(voiceInputKey))
        {
            if (dialogueManager.playerInputField.isFocused)
            {
                dialogueManager.playerInputField.DeactivateInputField();
            }

            if (isListening)
                StopVoiceRecording();
            else
                StartVoiceRecording();
        }
    }

    private bool CanUseVoiceInput()
    {
        return dialogueManager.isDialogueActive &&
               !isProcessing &&
               !dialogueManager.IsNPCTyping &&
               dialogueManager.playerInputField.interactable;
    }

    #endregion

    #region Voice Recording

    private void StartVoiceRecording()
    {
        if (isListening || isProcessing) return;

        if (!ValidateRecordingConditions()) return;

        isListening = true;
        microphoneRecord.StartRecord();

        UpdatePlaceholderText("[MIC] Listening... (Press V to stop)");
        UpdateUIElements();
        StartRecordingTimeout();

        if (enableDebugLogs)
            Debug.Log("[Voice] Started voice recording");
    }

    private bool ValidateRecordingConditions()
    {
        if (dialogueManager.IsNPCTyping || !dialogueManager.playerInputField.interactable)
        {
            if (enableDebugLogs)
                Debug.Log("[Voice] Cannot start recording - NPC is talking or input disabled");
            return false;
        }

        return true;
    }

    private void StopVoiceRecording()
    {
        if (!isListening) return;

        isListening = false;
        isProcessing = true;

        microphoneRecord.StopRecord();
        StopRecordingTimeout();

        UpdatePlaceholderText("Processing speech...");
        UpdateUIElements();

        if (enableDebugLogs)
            Debug.Log("[Voice] Stopped voice recording, processing...");
    }

    private void StartRecordingTimeout()
    {
        StopRecordingTimeout();
        timeoutCoroutine = StartCoroutine(RecordingTimeoutCoroutine());
    }

    private void StopRecordingTimeout()
    {
        if (timeoutCoroutine != null)
        {
            StopCoroutine(timeoutCoroutine);
            timeoutCoroutine = null;
        }
    }

    private IEnumerator RecordingTimeoutCoroutine()
    {
        yield return new WaitForSeconds(recordingTimeoutSeconds);

        if (isListening)
        {
            if (enableDebugLogs)
                Debug.Log("[Voice] Recording timeout reached");
            StopVoiceRecording();
        }
    }

    #endregion

    #region Speech Processing

    private void OnSpeechSegmentReceived(WhisperSegment segment)
    {
        if (!isListening) return;

        dialogueManager.playerInputField.text = segment.Text;
        UpdatePlaceholderText("[MIC] Hearing you... (Press V to stop)");
    }

    private async void OnRecordingComplete(AudioChunk recordedAudio)
    {
        try
        {
            if (!whisperManager.IsLoaded)
            {
                HandleVoiceError("Voice system not ready");
                return;
            }

            var result = await whisperManager.GetTextAsync(
                recordedAudio.Data,
                recordedAudio.Frequency,
                recordedAudio.Channels
            );

            ProcessSpeechResult(result);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Voice] Speech processing error: {e.Message}");
            HandleVoiceError("Voice processing failed");
        }
    }

    private void ProcessSpeechResult(WhisperResult result)
    {
        isProcessing = false;

        if (result?.Result != null && !string.IsNullOrWhiteSpace(result.Result))
        {
            HandleSuccessfulRecognition(result.Result.Trim());
        }
        else
        {
            HandleFailedRecognition();
        }
    }

    private void HandleSuccessfulRecognition(string recognizedText)
    {
        if (enableDebugLogs)
            Debug.Log($"[Voice] Recognized: '{recognizedText}'");

        dialogueManager.playerInputField.text = recognizedText;
        UpdatePlaceholderText($"You said: \"{recognizedText}\"");
        UpdateUIElements();

        StartCoroutine(SendMessageAfterDelay());
    }

    private void HandleFailedRecognition()
    {
        if (enableDebugLogs)
            Debug.Log("[Voice] Failed to recognize speech");

        UpdatePlaceholderText("Could not understand. Try again or type.");
        UpdateUIElements();
        StartCoroutine(ResetPlaceholderAfterDelay(3f));
    }

    private void HandleVoiceError(string errorMessage)
    {
        isProcessing = false;
        UpdatePlaceholderText($"{errorMessage}. Please type.");
        UpdateUIElements();
        StartCoroutine(ResetPlaceholderAfterDelay(3f));
    }

    #endregion

    #region Message Sending

    private IEnumerator SendMessageAfterDelay()
    {
        yield return new WaitForSeconds(1f);
        ResetPlaceholder();
        dialogueManager.SendPlayerMessage();
    }

    #endregion

    #region UI Management

    private void UpdatePlaceholderText(string text)
    {
        var placeholder = GetInputFieldPlaceholder();
        if (placeholder != null)
        {
            placeholder.text = text;
        }
    }

    private void ResetPlaceholder()
    {
        UpdatePlaceholderText(originalPlaceholderText);
        UpdateUIElements();
    }

    private IEnumerator ResetPlaceholderAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ResetPlaceholder();
    }

    private TextMeshProUGUI GetInputFieldPlaceholder()
    {
        return dialogueManager.playerInputField?.placeholder as TextMeshProUGUI;
    }

    private void UpdateUIElements()
    {
        UpdateVoiceButton();
        UpdateRecordingIndicator();
    }

    private void UpdateVoiceButton()
    {
        if (voiceButton == null) return;

        bool canUseVoice = CanUseVoiceInput();
        voiceButton.interactable = canUseVoice;

        var buttonText = voiceButton.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (buttonText != null)
        {
            if (isProcessing)
                buttonText.text = "Processing...";
            else if (isListening)
                buttonText.text = "Stop Recording";
            else if (canUseVoice)
                buttonText.text = "[MIC] Speak";
            else
                buttonText.text = "[MIC] Wait...";
        }
    }

    private void UpdateRecordingIndicator()
    {
        if (recordingIndicator == null) return;

        if (isListening)
        {
            recordingIndicator.gameObject.SetActive(true);
            recordingIndicator.color = Color.red;
        }
        else if (isProcessing)
        {
            recordingIndicator.gameObject.SetActive(true);
            recordingIndicator.color = Color.yellow;
        }
        else
        {
            recordingIndicator.gameObject.SetActive(false);
        }
    }

    #endregion

    #region Public API

    public bool IsListening => isListening;

    public bool IsProcessing => isProcessing;

    public bool IsActive => isListening || isProcessing;

    public void StartVoiceInput()
    {
        if (CanUseVoiceInput() && !isListening)
        {
            StartVoiceRecording();
        }
    }

    public void StopVoiceInput()
    {
        if (isListening)
        {
            StopVoiceRecording();
        }
    }

    public void WaitForPlayerVoiceInput() { }
    public void DisableVoiceInput()
    {
        if (isListening) StopVoiceRecording();
    }

    #endregion
}