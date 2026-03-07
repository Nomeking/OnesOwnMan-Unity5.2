
## Key Scripts

### Player Systems
- `PlayerController.cs` - Movement, combat, abilities
- `PlayerStateList.cs` - State management
- `PlayerAudioController.cs` - Audio feedback
- `PlayerSpawner.cs` - Spawn handling

### Dialogue
- `DialogueManager.cs` - Dialogue flow and API integration
- `AIDialogueNPC.cs` - NPC behavior
- `NPCVoiceInput.cs` - Voice input processing
- `NPCTextToSpeech.cs` - Speech synthesis
- `NPCDataManager.cs` - NPC data loading

### Combat
- `Enemy.cs` - Base enemy class
- `Skeleton.cs`, `Mushroom.cs`, `FlyingEye.cs`, `Zombie.cs` - Enemy types

### Audio
- `SoundManager.cs` - Audio playback
- `SoundLibrary.cs` - Audio organization

### UI
- `MainMenu.cs`, `PauseMenu.cs`, `OptionsMenu.cs`, `GameOverUI.cs`

### Core Systems
- `LifeSystem.cs` - Health tracking
- `SceneTransition.cs` - Level changes
- `CameraFollow.cs` - Camera

## Dialogue Flow

Player input (voice or text) → Speech recognition → API call → Response generation → Text-to-speech → Audio output

## Tech Stack

- Unity 2022.3+
- C#
- Whisper (speech recognition)
- Google Gemini API (dialogue)
- Piper (text-to-speech)

## Setup

Requires Unity 2022.3 or newer and a Google Gemini API key.

## Notes

- Internet connection required for dialogue
- Microphone needed for voice input