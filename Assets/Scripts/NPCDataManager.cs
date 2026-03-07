using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NPCDataManager : MonoBehaviour
{
    public static NPCDataManager Instance;

    [Header("Debug")]
    public bool debugMode = false;

    private Dictionary<string, NPCData> npcDataDictionary = new Dictionary<string, NPCData>();

    private NPCData defaultNPCData = new NPCData
    {
        npcId = "default",
        npcName = "Friendly NPC",
        characterDescription = "A helpful character",
        personality = "Friendly and helpful",
        backgroundStory = "Just a regular NPC with no specific background",
        questFlags = new List<string>(),
        specialBehaviors = new List<string>()
    };

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadAllNPCData();
        }
    }

    private void LoadAllNPCData()
    {
        if (debugMode) Debug.Log("=== Loading All NPC Data ===");

        TextAsset[] npcFiles = Resources.LoadAll<TextAsset>("NPCData");

        if (debugMode) Debug.Log($"Found {npcFiles.Length} NPC data files");

        foreach (TextAsset npcFile in npcFiles)
        {
            try
            {
                NPCData npcData = JsonUtility.FromJson<NPCData>(npcFile.text);

                if (!npcDataDictionary.ContainsKey(npcData.npcId))
                {
                    npcDataDictionary[npcData.npcId] = npcData;
                    if (debugMode) Debug.Log($"✓ Loaded NPC: {npcData.npcName} (ID: {npcData.npcId})");
                }
                else
                {
                    Debug.LogWarning($"Duplicate NPC ID found: {npcData.npcId}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to parse NPC data from {npcFile.name}: {e.Message}");
            }
        }

        if (debugMode) Debug.Log($"=== NPC Data Loading Complete: {npcDataDictionary.Count} NPCs loaded ===");
    }

    public NPCData GetNPCData(string npcId)
    {
        if (string.IsNullOrEmpty(npcId))
        {
            Debug.LogWarning("NPCDataManager: Empty or null NPC ID requested");
            return defaultNPCData;
        }

        if (npcDataDictionary.ContainsKey(npcId))
        {
            return npcDataDictionary[npcId];
        }
        else
        {
            Debug.LogWarning($"NPCDataManager: No data found for NPC ID '{npcId}', using default");
            return defaultNPCData;
        }
    }

    public void ListAllNPCs()
    {
        Debug.Log("=== All Loaded NPCs ===");
        foreach (var kvp in npcDataDictionary)
        {
            Debug.Log($"ID: {kvp.Key} | Name: {kvp.Value.npcName}");
        }
    }
}