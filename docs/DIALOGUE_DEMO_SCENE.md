# Dialogue demo scene

Unity 2022.3 LTS or newer, URP. These scripts compile in `Assembly-CSharp` (they sit outside `Valley.Core`, which is engine-free).

## One-time setup

1. Copy is already at `Assets/StreamingAssets/Characters/<id>/` (`ai_persona.md`, `memory_schema.json`, `character.json`).
2. Portraits are at `Assets/UI/Portraits/<id>_<emotion>.png`. Missing emotions are listed in `characters/portraits_map.json` and will show the neutral sprite plus a console warning.
3. Menu **Valley → Build Dialogue Demo Scene**.
   The editor script creates:
   - a URP scene `Assets/Scenes/DialogueDemo.unity` if you save it when prompted
   - one prefab per character under `Assets/Characters/<Name>/<Name>.prefab`
   - an animator controller with states Idle, Talk, EmoteHappy, EmoteSad, EmoteAngry, EmoteSurprised, EmoteShy
   - a canvas: portrait `Image`, name label, body text, input field, send button
4. Press Play. Type to Iris (default). The client loads her persona and memory, asks for JSON `{"text","emotion"}`, and `PortraitSwitcher` swaps the sprite.

## Without a model

Leave `AiChatClient.endpoint` empty. The client uses the scripted fallback lines in `character.json` and still returns the JSON shape. This matches the project rule: the model is optional, the fallback is not.

## With a model

Assign a bearer token only in a local untracked secrets file, never in git.
Set `endpoint` to an OpenAI-compatible chat completions URL.
The request system message is the whole `ai_persona.md`.
Max tokens: 80. Timeout: 8 seconds. On failure, fallback.

## Emotion tags

`neutral` `happy` `sad` `angry` `surprised` `shy`

Anything else becomes `neutral`.

## What is code vs manual

| piece | status |
|---|---|
| C# dialogue, portraits, memory clamp, animator generator | generated, not yet opened in the Editor on a machine with Unity |
| FBX blockout | script only, run Blender locally |
| Sculpt, 2048 atlas paint, real clips | TODO in each `model_spec.md` |
| Missing face portraits | TODO prompts in `portraits_map.json` |
