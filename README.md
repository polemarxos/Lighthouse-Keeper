# Lighthouse Keeper

*Keep the light. Bring them home.*

An Android game in Unity 6 where you play the last keeper on a lonely rock. Each night, boats need your light to get past the reefs. You stand in the lamp room, in first person: drag to look around, and the beam shines where you look. Hold it on a boat until its ring fills: it locks on and steers for the harbour. The lock fades in the dark, so keep coming back to light it again. Boats left in the dark drift onto the rocks, and 3 wrecks lose the night.

## Game (0.7.0)
- **First person from the lamp room**: drag left/right to turn and up/down to look near or far. The beam only lights the band of sea you look at, so you can light one boat and skip a pirate beside it. Brass window frames, the great lens below you, rain on the glass in storms, moonlight on the water and clouds.
- **40 handmade nights in 4 regions** with a story about the old keeper Elias, plus **4 boss nights** (the Kraken, the Pirate Armada, the Hurricane, the Ghost Galleon) and **Storm Mode** (New Game+, gold stars).
- **Boats**: fishing smacks, freighters, lifeboats, leaking boats, liners, pirates and ghost ships, all detailed low-poly models with running lights.
- **During a night**: two goals, lamp chores (wipe the glass, trim the wick, pour oil), bottles (20 secret letters) and crates, signal flares, the radio, squalls, gusts, fog, whales and icebergs.
- **Between nights**: lamp repairs and oil, 14 upgrades with tier II, beam colours and tower paints, a weather forecast with preparation, challenge modifiers for bigger rewards.
- **Progress**: 42 medals, 30 keeper ranks, a collection (logbook, letters, ship's log with 60 named ships), Endless Night, the Daily Night and an online Keepers board on the Games Hub server (MQTT, `bg/lighthouse/lb/<id>`).
- **Also**: telescope zoom, lamp shutter, wreck debris and foam wakes, a guided tutorial night, and cloud save on the Games Hub server (`bg/lighthouse/save/<code>`, restore with your code on a new phone).
- **Two Keepers co-op** online (room codes over the Games Hub MQTT server, `bg/lighthouse/coop/<code>/h|g`, host-authoritative), **seasonal events** (Winter Festival, Ghost Fleet Night, Spring Regatta, Lantern Night), quick tips and a night map at dawn.
- Everything is procedural (low-poly meshes and synthesised sound), so the only asset is the app icon.

## Controls
| Touch | Keyboard (editor) |
|---|---|
| Drag: look around (the beam follows your view) | A / D or ← / → |
| CRANK button (storm nights) | Space |
| WIDE / NARROW lens button | Tab |
| FOGHORN button (after buying it) | H |
| FLARE button (after buying flares) | F |
| Chore button (wipe / trim / pour) | C |
| ZOOM button (telescope) | |
| SHUTTER button (hold) | S |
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
  GameManager.Extras.cs   goals, chores, bottles and crates, flares, radio, bosses, medals, XP
  GameManager.More.cs     tutorial night, wreckage, cloud save
  GameManager.Coop.cs     two-keeper co-op, quick tips, night map
  Events.cs          seasonal events
  Progress.cs        medals, ranks, styles, letters, ship names, modifiers, boss nights
  ShipArt.cs         the detailed ship models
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
