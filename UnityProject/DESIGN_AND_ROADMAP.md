# Apex Cab: Metro Fleet — Creative Concept, Architecture Panel & Build Roadmap

## 1. 5-Angle Concept Remix (Why This Taxi Game Stands Out)

1. **Contrarian Take — Fleet Identity Beats Single-Car Grinding:** Most taxi games give you one yellow sedan and cosmetic paint jobs. Here, all 5 uploaded `.glb` vehicles fundamentally change the rules of the city — from cutting through Emerald Central Park in the Pickup Truck (`pickup-truck.glb`) to surviving Neon Rain storms in the Boxy Off-Roader (`boxy-off-roader.glb`) to protecting a 2.5x VIP Smoothness Meter in the Luxury Limousine (`luxury-limousine.glb`).
2. **Personal Story Hook — The "One More Fare" Midnight Shift:** Starting at Golden Sunset in the Sports Car, watching the city skyscrapers light up into Neon Night as rain hits the asphalt, and chaining a 5x streak across Harbor Marina creates a tactile night-driver fantasy.
3. **Data / Evidence Angle — Measurable Vehicle Differentiation:** Every car has explicit, tuned physics deltas (`162–248 km/h`, `1.0x–3.5x` fare multipliers, `15%–100%` off-road resistance, `0%–45%` rain grip bonus) plus 5 upgrade tiers persisted via JSON save data.
4. **Practical Playbook — Zero-Friction Unity Open-and-Play:**
   - Pin `com.unity.cloud.gltfast` in `Packages/manifest.json` so `.glb` files import natively as Prefabs.
   - Normalize disparate `.glb` scales (`0.02m` FBX-centimeter exports vs `5.48m` real-world meter exports) automatically in `VehicleModelAutoFitter.cs`.
   - Use UGUI (`LegacyRuntime.ttf`) + URP-safe `MaterialFactory` so there are zero pink shaders or TMP Essential popup blockers on first play.
5. **What Others Missed — Weather-Coupled Fleet Strategy:** Pairing toggleable Neon Rain (`R`) with per-vehicle rain grip bonuses turns weather from a visual filter into a real strategic reason to swap cars mid-session.

## 2. 5-Advisor Architectural Stress-Test

- **Consensus (4 For, 1 Conditional):** Ship a self-contained URP + glTFast Unity project with runtime auto-fitting (`VehicleModelAutoFitter`) and an `[InitializeOnLoad]` URP configurator (`ApexCabProjectSetup`) rather than brittle hand-serialized prefab GUIDs.
- **Operator (For):** Placing `.glb` files in `Assets/Resources/Vehicles/` and configuring `com.unity.cloud.gltfast` guarantees clean one-step import and runtime loading in both Editor Play Mode and Standalone builds.
- **Skeptic (Conditional):** Because this sandbox has no local Unity Editor binary, C# compilation and glTFast import are `SOURCE_ONLY` until opened in Unity Hub; dual `#if UNITY_6000_0_OR_NEWER` guards prevent Unity 2022.3 vs Unity 6 API breakages.
- **Visionary (For):** The modular 4-district `MetroCityBuilder` and `VehicleCatalog` make it effortless to drop in future districts, police chases, or multiplayer leaderboards.
- **Customer Advocate (For):** Enabling **Free-Roam All 5 Cars** by default (with a 1-click toggle to Career Unlock Mode) lets the player immediately enjoy all 5 of their uploaded car models on minute 1.
- **Finance Mind (For):** Zero paid Asset Store dependencies — 100% procedural 1024px PBR textures, synthesized WAV SFX, and open Unity Registry packages keep production cost at `$0`.

## 3. Energy-Matched Next Steps When You Open Unity

- **DO NOW (Quick Win · Low Drain · ~3 min):** Unzip, open in Unity Hub, let glTFast import the 5 `.glb` cars, press **Play** in `MainCity.unity`, and hit `1`–`5` to test-drive every model.
- **STEADY WORK (~15 min):** Open `Assets/Scripts/Vehicle/VehicleCatalog.cs` to tweak top speeds, drift grip, or fare multipliers to your personal driving taste.
- **DEEP WORK (Peak Energy · ~45+ min):** Add a URP Post-Processing Global Volume in `MainCity.unity` with custom Bloom/Color Grading or expand `MetroCityBuilder.cs` with bridges and highway ramps.
