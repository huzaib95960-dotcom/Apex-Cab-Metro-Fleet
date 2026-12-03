#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ApexCab.Editor
{
    public static class ApexCabAndroidBuildSetup
    {
        [MenuItem("Apex Cab/Configure Android Build (Landscape, ARM64)")]
        public static void ConfigureAndroidBuild()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.apexcab.metrofleet");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel23;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainCity.unity", true)
            };
            Debug.Log("[ApexCab] Android build settings configured: landscape, IL2CPP, ARM64, Android 6.0+.");
            EditorUtility.DisplayDialog("Apex Cab Android", "Android player settings configured. Switch Build Settings to Android, install Android Build Support (SDK/NDK/OpenJDK), then Build an APK.", "OK");
        }
    }
}
#endif
