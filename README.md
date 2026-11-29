# Lighthouse Keeper

*Keep the light. Bring them home.*

An Android game in Unity 6 where you play the last keeper on a lonely rock. Each night, boats need your light to get past the reefs. You stand in the lamp room, in first person: drag to look around, and the beam shines where you look. Hold it on a boat until its ring fills: it locks on and steers for the harbour. The lock fades in the dark, so keep coming back to light it again. Boats left in the dark drift onto the rocks, and 3 wrecks lose the night.

## Prototype (0.2.0)
- **10 handmade nights** in the first region, the *Northern Fjords*, each with its own reef layout and keeper's log entry.
- **Ships**: fishing boats (fast, quick lock), freighters (slow, long lock), **pirates** (black sails: keep them out of the light, because once locked they raid the harbour).
- **Fog banks** hide boats until the beam finds them. **Icebergs** drift with the current.
- **Storms**: rain, lightning, a flickering lamp, and the **clockwork crank**. Tap it to keep the light turning.
- **Two lenses**: WIDE catches more boats, NARROW locks them faster.
- **Upgrades** between nights: Brighter Lamp, Wider Lens, Smooth Gears, Strong Spring, Foghorn (stops nearby boats for 3 s).
- 1–3 stars per night, coins at dawn (half pay if the night is lost).
- First person from the lamp room, portrait, one-handed. A bell rings where a new boat appears, and a horn sounds from boats about to hit the rocks. Everything is procedural (low-poly meshes and synthesised sound), so the only asset is the app icon.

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
  GameManager.cs     night flow, beam control, ships, scoring, camera, lightning
  GameManager.UI.cs  all screens and the HUD (IMGUI)
  Ship.cs            drift toward the rocks, lock-on, guided sailing, wrecks
  World.cs           sea, lighthouse, coast and harbours, reefs, icebergs, fog, rain
  Levels.cs          the 10 nights and the ship types
  Core.cs            boot, save data, upgrades
  Sfx.cs             synthesised waves, storm, bells, foghorn
  MeshKit.cs         low-poly mesh builder
Assets/Lighthouse/Resources/   LowPoly (lit), Glow (additive beam) and Fog shaders
Assets/Lighthouse/Editor/LighthouseBuild.cs   project setup + CI build entry point
tools/make_icon.py             regenerates the app icon
```
