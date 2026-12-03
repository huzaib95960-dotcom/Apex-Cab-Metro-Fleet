# Apex Cab: Metro Fleet (Unity 3D URP Taxi Game)

A ready-to-open **Unity 6.0 URP 3D** open-city taxi driving game featuring all **5 custom `.glb` car models**, procedural 1024px PBR textures, dynamic Golden Sunset / Neon Night / Crisp Day lighting + Rain weather, 22 autonomous AI traffic vehicles, live RenderTexture minimap, 3D roof GPS navigation, dynamic WAV audio, and a 5-tier taxi fleet career + instant Free-Roam mode.

## Quick Start (Open & Play in Unity)

1. Unzip `ApexCabMetroFleet_Unity.zip`.
2. Open **Unity Hub** → click **Add** → **Add project from disk** → select the extracted `ApexCabMetroFleet` folder.
3. Open with **Unity 6.0 (`6000.0.25f1`)**. The pinned URP 17 package targets Unity 6; Unity 2022.3 is not a supported project version.
4. Wait ~20–40 seconds on first launch while Unity automatically resolves `com.unity.render-pipelines.universal` and `com.unity.cloud.gltfast` (which natively imports all 5 `.glb` car models in `Assets/Resources/Vehicles/`) and auto-configures High-Graphics URP (`HDR`, `4x MSAA`, `Soft Shadows`).
5. Open `Assets/Scenes/MainCity.unity` (opened automatically on first launch, or via top menu **`Apex Cab > Setup High-Graphics URP & Open MainCity`**) and press **Play**!

## All 5 Included Custom GLB Fleet Vehicles

| Key | Vehicle Name | GLB Model | Taxi Class & Specialty | Fare Multiplier |
|---|---|---|---|---|
| `1` | **Apex GT-S Coupe** | `sports-car.glb` | Agile Urban Express Starter | `1.0x` |
| `2` | **Titan Hauler 4x4** | `pickup-truck.glb` | Cargo & Park-Shortcut Utility Cab (90% off-road resistance) | `1.35x` |
| `3` | **Summit Rover 4x4** | `boxy-off-roader.glb` | All-Weather Storm & Luggage SUV (+45% rain grip) | `1.75x` |
| `4` | **Sovereign Executive Limo** | `luxury-limousine.glb` | Black-Tie VIP Chauffeur (huge smoothness payout) | `2.50x` |
| `5` | **Valkyrie Hyper-Cab** | `mid-engine-supercar.glb` | Midnight Hyper-Express Legend (248 km/h + Nitro flames) | `3.50x` |

> **Instant Test Drive:** Free-Roam All 5 Cars is enabled by default so you can press `1`–`5` or `G` (Garage) to drive every model immediately, or toggle **Career Unlock Mode** inside the Garage to earn cash and unlock/tune each car!

## Controls

- `W A S D` / Arrow Keys: Drive & Steer
- `Space`: Handbrake Drift (earns Drift Style bonus & recharges Nitro)
- `Left Shift`: Nitro Boost
- `G`: Open 5-Car Fleet Garage (Select, Buy, Tune Engine/Nitro, Toggle Career/Free-Roam)
- `1`–`5`: Instant Quick-Swap between all 5 GLB cars
- `C`: Cycle Camera (`Dynamic Chase` / `Hood Bumper` / `Cinematic Orbit`)
- `T`: Cycle Time of Day (`Golden Sunset` / `Neon Night` / `Crisp Day`)
- `R`: Toggle Neon Rain Weather (affects tire grip & activates GPU rain VFX)
- `L`: Toggle Headlights • `H`: Taxi Horn • `F`: Unflip Recovery • `Esc`: Pause & Settings


## Android touch controls and build

This project now includes runtime-generated touch controls for mobile devices and the Unity Editor:
- Left / right steering
- Accelerator and brake
- Drift handbrake and nitro
- Horn, camera mode, garage and vehicle recovery buttons

Keyboard controls remain available on desktop. Touch controls are shown on mobile and in the Editor for testing.

### Build for Android
1. Open the project with the pinned Unity Editor version **6000.0.25f1**.
2. In Unity Hub, add **Android Build Support**, including **Android SDK & NDK Tools** and **OpenJDK** for that exact Editor version.
3. Open the project and wait for package import/compilation to finish.
4. Select **Apex Cab > Configure Android Build (Landscape, ARM64)**.
5. Open **File > Build Profiles** (or **File > Build Settings** for this Editor version), select Android, switch platform if needed, and confirm `Assets/Scenes/MainCity.unity` is included.
6. Build an APK for direct phone installation. Use a signed AAB only if publishing through Google Play.
7. Install the APK on the Android phone and test steering, pedals, camera, garage, save/load and performance.

The source archive is not an APK. A successful Unity Editor compile and Android device test are still required before release.
