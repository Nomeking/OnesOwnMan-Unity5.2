using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class NPCData
{
    public string npcId;
    public string npcName;

    public string npcGreeting;
    public string npcMeetsAgain;
    public string characterDescription;
    public string personality;
    public string backgroundStory;
    public List<string> questFlags = new List<string>();
    public List<string> specialBehaviors = new List<string>();
}

[System.Serializable]
public class NPCDataCollection
{
    public List<NPCData> npcs = new List<NPCData>();
}
