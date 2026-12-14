#if UNITY_IOS
using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Tidywick.Editor
{
    // Only the iPhone/iPad export contains ad SDKs. Do not put them in Packages/manifest.json.
    static class AppleDistribution
    {
        const string GooglePackages = "https://github.com/googleads/swift-package-manager-";
        const string AdMobApp = "ca-app-pub-1010890497761295~4438336122";
        const string BasketAd = "ca-app-pub-1010890497761295/6197481210";
        internal const string Version = "1.0";
        internal static string BuildNumber
        {
            get
            {
                string value = Environment.GetEnvironmentVariable("TIDYWICK_IOS_BUILD_NUMBER") ?? "5";
                if (!Regex.IsMatch(value, @"^[1-9][0-9]{0,8}$"))
                    throw new BuildFailedException("Expected a positive integer for TIDYWICK_IOS_BUILD_NUMBER.");
                return value;
            }
        }

        [PostProcessBuild(900)]
        static void Configure(BuildTarget target, string directory)
        {
            if (target != BuildTarget.iOS) return;
            string path = PBXProject.GetPBXProjectPath(directory);
            var project = new PBXProject();
            project.ReadFromFile(path);
            string app = project.GetUnityMainTargetGuid();
            string library = project.GetUnityFrameworkTargetGuid();
            string sdk = project.AddRemotePackageReferenceAtVersion(GooglePackages + "google-mobile-ads.git", "13.13.0");
            string ump = project.AddRemotePackageReferenceAtVersion(GooglePackages + "google-user-messaging-platform.git", "3.1.0");
            project.AddRemotePackageFrameworkToProject(library, "GoogleMobileAds", sdk, false);
            project.AddRemotePackageFrameworkToProject(library, "GoogleUserMessagingPlatform", ump, false);
            project.AddBuildProperty(library, "OTHER_LDFLAGS", "-ObjC");
            project.SetBuildProperty(app, "ALWAYS_EMBED_SWIFT_STANDARD_LIBRARIES", "YES");
            project.SetBuildProperty(app, "MARKETING_VERSION", Version);
            project.SetBuildProperty(app, "CURRENT_PROJECT_VERSION", BuildNumber);
            // The SPM binaries are static. Xcode links them into UnityFramework
            // but doesn't embed the two SDK privacy files from the build products.
            project.AddShellScriptBuildPhase(app, "Include static SDK privacy manifests", "/bin/sh", @"
set -eu
for name in GoogleMobileAds UserMessagingPlatform; do
  source=""$BUILT_PRODUCTS_DIR/$name.framework/PrivacyInfo.xcprivacy""
  bundle=""$TARGET_BUILD_DIR/$UNLOCALIZED_RESOURCES_FOLDER_PATH/${name}Privacy.bundle""
  /usr/bin/plutil -lint ""$source""
  /bin/mkdir -p ""$bundle""
  /usr/bin/install -m 0644 ""$source"" ""$bundle/PrivacyInfo.xcprivacy""
  /usr/bin/plutil -create xml1 ""$bundle/Info.plist""
  /usr/bin/plutil -insert CFBundleIdentifier -string ""$PRODUCT_BUNDLE_IDENTIFIER.${name}Privacy"" ""$bundle/Info.plist""
  /usr/bin/plutil -insert CFBundlePackageType -string BNDL ""$bundle/Info.plist""
  /usr/bin/plutil -insert CFBundleName -string ""${name}Privacy"" ""$bundle/Info.plist""
done");
            string team = Environment.GetEnvironmentVariable("TIDYWICK_APPLE_TEAM");
            if (!string.IsNullOrEmpty(team))
            {
                project.SetBuildProperty(app, "DEVELOPMENT_TEAM", team);
                project.SetBuildProperty(app, "CODE_SIGN_STYLE", "Automatic");
            }
            project.WriteToFile(path);

            var plist = new PlistDocument();
            string info = Path.Combine(directory, "Info.plist");
            plist.ReadFromFile(info);
            var root = plist.root;
            root.SetString("CFBundleShortVersionString", Version);
            root.SetString("CFBundleVersion", BuildNumber);
            root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            root.SetString("GADApplicationIdentifier", AdMobApp);
            root.SetString("TidywickBasketAdUnit", BasketAd);
            root.SetBoolean("GADDelayAppMeasurementInit", true);
            // SKAdNetwork registration for aggregate install attribution without IDFA.
            // https://developers.google.com/admob/ios/quick-start
            var networks = root.CreateArray("SKAdNetworkItems");
            foreach (string id in File.ReadAllLines("Assets/Editor/AppleAdNetworks.txt"))
            {
                if (!Regex.IsMatch(id, @"^[a-z0-9]{10}\.skadnetwork$"))
                    throw new BuildFailedException("Invalid SKAdNetwork identifier in AppleAdNetworks.txt");
                networks.AddDict().SetString("SKAdNetworkIdentifier", id);
            }
            plist.WriteToFile(info);
        }
    }
}
#endif
