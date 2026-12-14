using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;

namespace Tidywick.Editor
{
    public static class BuildGame
    {
        const string ScenePath = "Assets/Scenes/Tidywick.unity";
        const string Bundle = "com.nearbycoder.tidywick";

        // Run once when bootstrapping a clean scene. Normal builds leave
        // authored scene changes and the developer's signing settings intact.
        [MenuItem("Tidywick/Configure project")]
        public static void Setup()
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camera.tag = "MainCamera";
                var cam = camera.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(27, 93, 86, 255);
                cam.cullingMask = 0;
                cam.orthographic = true;
                cam.allowHDR = false;
                cam.allowMSAA = false;
                new GameObject("Tidywick", typeof(TidywickGame));
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "nearbycoder";
            PlayerSettings.productName = "Tidywick";
            PlayerSettings.bundleVersion = "0.3.0";
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Bundle);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, Bundle);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, Bundle);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.bundleVersionCode = 3;
            PlayerSettings.iOS.buildNumber = "3";
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 800;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = false;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/AppIcon.png");
            if (!icon) throw new FileNotFoundException("AppIcon");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
            AssetDatabase.SaveAssets();
        }

        public static void Build()
        {
            Checks.Run();
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            bool simulator = Environment.GetCommandLineArgs().Contains("-tidySimulator");
            bool bundle = Environment.GetCommandLineArgs().Contains("-tidyBundle");
            bool verifyPlayer = Environment.GetCommandLineArgs().Contains("-tidyVerifyPlayer");
            string app;
            switch (target)
            {
                case BuildTarget.WebGL: app = "Web/Tidywick"; break;
                case BuildTarget.StandaloneOSX: app = "macOS/Tidywick.app"; break;
                case BuildTarget.StandaloneWindows64: app = "Windows/Tidywick.exe"; break;
                case BuildTarget.StandaloneLinux64: app = "Linux/Tidywick.x86_64"; break;
                case BuildTarget.iOS: app = simulator ? "Simulator" : "iOS"; break;
                case BuildTarget.Android: app = "Android/Tidywick." + (bundle ? "aab" : "apk"); break;
                default: throw new NotSupportedException("Unsupported target " + target);
            }
            string output = verifyPlayer ? "../../.work/players" : "../../Builds";
            string dest = Path.GetFullPath(Path.Combine(Application.dataPath, output, app));
            Directory.CreateDirectory(Path.GetDirectoryName(dest));
            var oldSdk = PlayerSettings.iOS.sdkVersion;
            var oldSimArch = PlayerSettings.iOS.simulatorSdkArchitecture;
#if UNITY_IOS
            string oldVersion = PlayerSettings.bundleVersion;
            string oldNumber = PlayerSettings.iOS.buildNumber;
            string oldBundleId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS);
            if (verifyPlayer && !simulator) throw new BuildFailedException("The QA player requires the simulator.");
#endif
            bool oldBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
#if UNITY_IOS
                PlayerSettings.bundleVersion = AppleDistribution.Version;
                PlayerSettings.iOS.buildNumber = AppleDistribution.BuildNumber;
                if (verifyPlayer) PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, Bundle + ".qa");
#endif
                if (target == BuildTarget.iOS) PlayerSettings.iOS.sdkVersion = simulator ? iOSSdkVersion.SimulatorSDK : iOSSdkVersion.DeviceSDK;
                if (simulator)
                    PlayerSettings.iOS.simulatorSdkArchitecture = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture ==
                        System.Runtime.InteropServices.Architecture.Arm64 ? AppleMobileArchitectureSimulator.ARM64 : AppleMobileArchitectureSimulator.X86_64;
                if (target == BuildTarget.Android) EditorUserBuildSettings.buildAppBundle = bundle;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = dest,
                    target = target,
                    extraScriptingDefines = verifyPlayer ? new[] { "TIDYWICK_VERIFY_PLAYER" } : Array.Empty<string>(),
                    options = simulator ? BuildOptions.Development : BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException(target + " build " + report.summary.result);
                Debug.Log($"TIDYWICK BUILT / {target}: {report.summary.totalSize} bytes / {dest}");
            }
            finally
            {
#if UNITY_IOS
                PlayerSettings.iOS.buildNumber = oldNumber;
                PlayerSettings.bundleVersion = oldVersion;
                if (verifyPlayer) PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, oldBundleId);
#endif
                if (simulator) PlayerSettings.iOS.simulatorSdkArchitecture = oldSimArch;
                if (target == BuildTarget.iOS) PlayerSettings.iOS.sdkVersion = oldSdk;
                if (target == BuildTarget.Android) EditorUserBuildSettings.buildAppBundle = oldBundle;
            }
        }
    }
}
