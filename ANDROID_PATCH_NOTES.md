# Android Patch Notes

## Changes in the patched source archive

- Added `Assets/Scripts/UI/AndroidTouchControls.cs` for runtime-generated mobile touch controls.
- Integrated touch input into `TaxiVehicleController.cs`, retaining keyboard input.
- Initialized the mobile controls from `ApexCabGameManager.cs`.
- Added `Assets/Editor/ApexCabAndroidBuildSetup.cs` to configure landscape orientation, Android package identity, IL2CPP, ARM64, minimum API level, and the main scene in build settings.
- Added Unity-focused `.gitignore`.
- Updated the README to require Unity **6000.0.25f1**.

## Static checks completed

- Asset metadata sidecars and serialized GUID references checked.
- Duplicate GUID scan completed.
- Main scene build inclusion checked.
- New and modified C# brace-balance checks completed.

## Not yet tested

- Unity Editor import and script compilation.
- Play Mode and gameplay interaction.
- Android APK build.
- Touch control behavior on a physical Android device.
- Performance and compatibility on target phones.

Static checks do not replace Unity compilation or device testing.
