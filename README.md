# Lighthouse Keeper

*Keep the light. Bring them home.*

An Android game in Unity 6 where you play the last keeper on a lonely rock. Each night, boats need your light to get past the reefs. You stand in the lamp room, in first person: drag to look around, and the beam shines where you look. Hold it on a boat until its ring fills: it locks on and steers for the harbour. The lock fades in the dark, so keep coming back to light it again. Boats left in the dark drift onto the rocks, and 3 wrecks lose the night.

## Game (0.4.0)
- **40 handmade nights in 4 regions**: Northern Fjords (snow, icebergs), Cornwall Cliffs (smugglers, lifeboats), Tropic Isles (coral, whales, typhoons), Haunted Isle (ghost ships). A story about the old keeper Elias runs through the keeper's logbook and ends on night 40.
- **Boats**: fishing boats, freighters, lifeboats (fetch a sailor from the water, then home), leaking boats (lose their way fast), liners (a wreck counts twice), pirates (keep them out of the light), ghost ships (hold the beam on them to banish them before they curse a boat).
- **Hazards**: fog banks, drifting icebergs, surfacing whales, storms with the clockwork crank, and random squalls, gusts and fog rolling in. Each night runs from dusk to first light.
- **Keeper life**: the lamp wears down every night and needs repairs; one barrel of oil burns per night; 7 upgrades across the Lamp Room, Clockwork Room, Fog Signal, Workshop and Keeper's Quarters.
- **Endgame**: Endless Night (survive as long as you can) and the Daily Night (same night for everyone, streaks), with an online Keepers board on the Games Hub server (MQTT, `bg/lighthouse/lb/<id>`).
- First person from the lamp room, portrait, one-handed. Bells ring where new boats appear, horns sound from boats in danger.
- Everything is procedural (low-poly meshes and synthesised sound), so the only asset is the app icon.

## Controls
| Touch | Keyboard (editor) |
|---|---|
| Drag: look around (the beam follows your view) | A / D or ← / → |
| CRANK button (storm nights) | Space |
| WIDE / NARROW lens button | Tab |
| FOGHORN button (after buying it) | H |
| II or Back: pause | Esc |

## Build the APK on GitHub (no Unity install needed)
1. Repository secrets (Settings → Secrets and variables → Actions):
   - `UNITY_LICENSE`, `UNITY_EMAIL`, `UNITY_PASSWORD`: your Unity Personal licence and login
   - `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`: the permanent signing key (from the signing kit). Without them the build uses a temporary debug key.
2. Push to `main`, or open **Actions → Build Android APK → Run workflow**.
3. Each build is published as a GitHub Release (`LighthouseKeeper.apk`) and updates `hub/feed.json`, so the Games Hub picks it up automatically.

## Open it in Unity
- Unity **6000.0.73f1** (Unity 6 LTS) or newer. Press **Play** in any scene: the game starts itself.
- **Lighthouse Keeper → Configure Project** creates the scene and applies the Android settings (portrait, IL2CPP, ARM64, icon).

## Project layout
```
Assets/Lighthouse/Scripts/
  GameManager.cs     night flow (campaign / endless / daily), beam, ships, scoring, keeper life
  GameManager.UI.cs  all screens and the HUD (IMGUI)
  GameManager.Weather.cs  squalls, gusts, fog banks, lightning
  GameManager.Ranks.cs    online Keepers board
  Mqtt.cs            tiny MQTT client for the Games Hub server
  Ship.cs            drift toward the rocks, lock-on, guided sailing, wrecks
  World.cs           sea, lighthouse, coast and harbours, reefs, icebergs, fog, rain
  Levels.cs          regions, the 40 nights, story, generated layouts, endless + daily
  Core.cs            boot, save data, upgrades
  Sfx.cs             synthesised waves, storm, bells, foghorn
  MeshKit.cs         low-poly mesh builder
Assets/Lighthouse/Resources/   LowPoly (lit), Glow (additive beam) and Fog shaders
Assets/Lighthouse/Editor/LighthouseBuild.cs   project setup + CI build entry point
tools/make_icon.py             regenerates the app icon
```
