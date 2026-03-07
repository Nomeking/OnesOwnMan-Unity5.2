# One's Own Man

A 2D side-scrolling platformer built in Unity as a thesis project. The main focus is on NPC dialogue driven by a language model, players can talk to NPCs using voice or text input and get dynamic responses.

---

## Description

- 2D platformer with combat, 3 enemy types, and 4 levels (No spoilers)
- NPCs use api key to generate dialogue responses at runtime (I used Gemini/ You can also do it localy!)
- Voice input is handled through Whisper (speech recognition)
- NPC responses are spoken back using Piper (text-to-speech/ Adjusting the voice profile sets the NPC's gender, while experimenting with the tone allows for diverse personality traits)
- Dialogue can also be triggered through typed text input on a basic ui window with some extras (see Gifs)
- Internet connection and microphone access are required for the dialogue system to work

---

## Preview

<p><strong>Combat</strong><br>
<img src="https://github.com/user-attachments/assets/dfe19f6e-8eea-4d57-9bb5-b188b035bc79" alt="Combat"/></p>

<p><strong>Death</strong><br>
<img src="https://github.com/user-attachments/assets/7712c72f-05be-49d8-a090-fd9e57776cbd" alt="Death"/></p>

<p><strong>Healing</strong><br>
<img src="https://github.com/user-attachments/assets/5f0db060-bcd0-4031-a2ad-8098438c1db3" alt="Healing"/></p>

<p><strong>Main Menu</strong><br>
<img src="https://github.com/user-attachments/assets/a7aad5a8-6408-4b6f-b5ed-9a62b0194c27" alt="Main Menu"/></p>

<p><strong>NPC</strong><br>
<img src="https://github.com/user-attachments/assets/e5a45d4c-d3c2-4692-b04b-84564ef82905" alt="NPC"/></p>

<p><strong>Enemy</strong><br>
<img src="https://github.com/user-attachments/assets/c0fcba42-9b8f-4886-8a0d-c4ef30cc4ae5" alt="Enemy"/></p>

---

## Requirements

- Unity 2022.3 LTS or newer (Recommended version the bigger the jump between Unity versions, the higher the risk)
- A valid LLM API key
- Microphone (for voice input)
- Active internet connection (for dialogue, unless you do it localy)

---

## Setup

1. Clone or download the repository
2. Open the project in Unity 2022.3 or newer
3. Add your API key where prompted in the dialogue configuration (Assets/Scripts/DialogueManager.cs)
4. Open the main scene and press Play (Assets/Scripts/MainMenu.cs)

---

## Project Cheatsheet

**Scripts** — `Assets/Scripts/`
- `PlayerController.cs` — movement, combat, and abilities
- `PlayerStateList.cs` — player state management
- `LifeSystem.cs` — health and lives tracking
- `SceneTransition.cs` — handles level transitions
- `CameraFollow.cs` — camera following player
- `Enemy.cs` — base class for all enemies
- `Skeleton.cs`, `Mushroom.cs`, `FlyingEye.cs`, `Zombie.cs` — individual enemy types
- `DialogueManager.cs` — controls dialogue flow and API calls/ main dialogue NPC configuration
- `AIDialogueNPC.cs` — NPC dialogue behavior
- `NPCVoiceInput.cs` — processes voice input via Whisper
- `NPCTextToSpeech.cs` — handles Piper TTS output
- `NPCDataManager.cs` — loads NPC personalities and traits
- `SoundManager.cs`, `SoundLibrary.cs` — audio playback and organization
- `MainMenu.cs`, `PauseMenu.cs`, `OptionsMenu.cs`, `GameOverUI.cs` — UI screens

**Piper (TTS)** — `Assets/Piper/Scripts/`
- `PiperManager.cs` — manages text-to-speech processing via Unity Sentis

---

## Built With

- Unity 2022.3 
- C#
- [Whisper](https://github.com/openai/whisper) — speech recognition
- [Google Gemini API](https://ai.google.dev/) — dialogue generation
- [Piper](https://github.com/rhasspy/piper) — text-to-speech
