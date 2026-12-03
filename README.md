# Apex Cab Metro Fleet

A Unity 6 urban taxi-driving project being prepared for Android.

## Project details

- Unity Editor version: **6000.0.25f1**
- Render pipeline: Universal Render Pipeline (URP) 17.0.3
- Main scene: `Assets/Scenes/MainCity.unity`
- Android package ID configured by the Android setup helper: `com.apexcab.metrofleet`
- Target orientation: Landscape
- Android architecture: ARM64 / IL2CPP
- Minimum Android API: 23

## Android source patch

The Android-ready source patch adds:
- Runtime-generated touch controls for steering, accelerator, brake, handbrake, nitro, horn, camera, garage and vehicle recovery.
- Touch input integration while preserving keyboard input for desktop testing.
- An Editor menu command: **Apex Cab → Configure Android Build (Landscape, ARM64)**.
- Android build notes and a Unity-focused `.gitignore`.

## Import and build

1. Download the **Apex Cab Metro Fleet – Android Patched Source ZIP** supplied with this project conversation.
2. Extract it on a computer with Unity Hub and Unity Editor **6000.0.25f1** installed.
3. Install the matching Android Build Support module, including Android SDK & NDK Tools and OpenJDK.
4. Open the extracted project in Unity.
5. Run **Apex Cab → Configure Android Build (Landscape, ARM64)**.
6. Open **File → Build Profiles**, select Android, and build an APK.
7. Test the APK on a real Android device before distribution.

## Verification status

The source patch received static archive and GUID-reference checks. Unity Editor import, C# compilation, Play Mode, Android APK build, and physical-device testing have **not** yet been verified in this environment.

## Repository status

This repository currently contains project setup documentation. The full Unity source archive has not yet been committed here.
