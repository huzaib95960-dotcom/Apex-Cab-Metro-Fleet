# Android preparation patch

- Added runtime touch HUD: steering, accelerator, brake, drift, nitro, horn, camera, garage and recover.
- Wired touch inputs into the existing vehicle controller; keyboard controls remain. Multi-touch steering/pedals resolve simultaneous presses, and touch input clears while menus are modal; the controls dim and stop intercepting menu input. Added a public horn method so UI code does not invoke a C# event externally.
- Added an Editor menu to configure landscape Android / IL2CPP / ARM64 and include MainCity.
- Preserved original asset files and all existing .meta GUIDs.
- New script GUIDs: AndroidTouchControls=b46136bdf352468ab4e5b613652900e6; ApexCabAndroidBuildSetup=ee0629ee7f7245249bec6cd8356e4d5c.

## Validation limits
- Static ZIP inventory found no asset files missing their `.meta` sidecars, no duplicate GUIDs, and no unresolved GUID references in serialized scene/prefab/asset files.
- Unity Editor, Android SDK/NDK and .NET compiler are not available in this execution environment. Unity import, C# compilation, Android APK build and physical-device QA have NOT been run.

- Added a Unity `.gitignore` to keep generated Library/Temp/build/editor files out of source control.
