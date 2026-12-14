#!/usr/bin/env bash
# Signed iPhone/iPad archives and uploads using the account configured in Xcode.
set -euo pipefail
cd "$(dirname "$0")/.."
: "${TIDYWICK_APPLE_TEAM:?Set TIDYWICK_APPLE_TEAM to your Apple developer team ID.}"
export TIDYWICK_IOS_BUILD_NUMBER="${TIDYWICK_IOS_BUILD_NUMBER:-5}"
[[ "$TIDYWICK_IOS_BUILD_NUMBER" =~ ^[1-9][0-9]{0,8}$ && "$TIDYWICK_APPLE_TEAM" =~ ^[A-Z0-9]{10}$ ]] || exit 2
out="$PWD/Builds/Apple/$TIDYWICK_IOS_BUILD_NUMBER"
archive="$out/Tidywick.xcarchive"
app="$archive/Products/Applications/Tidywick.app"
mkdir -p "$out"
auth=()
if [[ -n "${ASC_KEY_PATH:-}${ASC_KEY_ID:-}${ASC_ISSUER_ID:-}" ]]; then
  test -r "${ASC_KEY_PATH:?Provide the path to your App Store Connect signing key.}"
  auth=(-authenticationKeyPath "$ASC_KEY_PATH" -authenticationKeyID "${ASC_KEY_ID:?}" -authenticationKeyIssuerID "${ASC_ISSUER_ID:?}")
fi
inspect_archive() {
  codesign --verify --deep --strict "$app"
  test "$(plutil -extract CFBundleIdentifier raw "$app/Info.plist")" = com.nearbycoder.tidywick
  test "$(plutil -extract CFBundleVersion raw "$app/Info.plist")" = "$TIDYWICK_IOS_BUILD_NUMBER"
  test "$(plutil -extract ApplicationProperties.Team raw "$archive/Info.plist")" = "$TIDYWICK_APPLE_TEAM"
  test "$(plutil -extract GADDelayAppMeasurementInit raw "$app/Info.plist")" = true
  test "$(plutil -extract UIDeviceFamily.0 raw "$app/Info.plist")" = 1
  test "$(plutil -extract UIDeviceFamily.1 raw "$app/Info.plist")" = 2
  test "$(plutil -extract DTPlatformName raw "$app/Info.plist")" = iphoneos
  if plutil -extract NSUserTrackingUsageDescription raw "$app/Info.plist" >/dev/null 2>&1; then
    echo "Unexpected tracking permission in the no-tracking player." >&2
    exit 1
  fi
  for key in GADApplicationIdentifier TidywickBasketAdUnit; do
    value="$(plutil -extract "$key" raw "$app/Info.plist")"
    [[ "$value" == ca-app-pub-* && "$value" != ca-app-pub-3940256099942544* ]] || exit 1
  done
  plutil -lint "$app"/{GoogleMobileAdsPrivacy.bundle,UserMessagingPlatformPrivacy.bundle,Frameworks/UnityFramework.framework}/PrivacyInfo.xcprivacy
  printf 'Verified %s (%s)\n' "$(plutil -extract CFBundleShortVersionString raw "$app/Info.plist")" "$TIDYWICK_IOS_BUILD_NUMBER"
}
case "${1:-archive}" in
  archive)
    ./tools/build.sh ios
    xcodebuild -project Builds/iOS/Unity-iPhone.xcodeproj -scheme Unity-iPhone \
      -configuration Release -destination 'generic/platform=iOS' -jobs 7 -allowProvisioningUpdates \
      -derivedDataPath "$PWD/.work/device-data" -archivePath "$archive" \
      DEVELOPMENT_TEAM="$TIDYWICK_APPLE_TEAM" CODE_SIGN_STYLE=Automatic ${auth[@]+"${auth[@]}"} archive
    inspect_archive
    ;;
  verify) inspect_archive ;;
  upload)
    inspect_archive
    options="$out/ExportOptions.plist"
    plutil -create xml1 "$options"
    plutil -insert method -string app-store-connect "$options"
    plutil -insert destination -string upload "$options"
    plutil -insert teamID -string "$TIDYWICK_APPLE_TEAM" "$options"
    plutil -insert signingStyle -string automatic "$options"
    plutil -insert manageAppVersionAndBuildNumber -bool false "$options"
    plutil -insert uploadSymbols -bool true "$options"
    xcodebuild -exportArchive -archivePath "$archive" -exportPath "$out/Export" \
      -exportOptionsPlist "$options" -allowProvisioningUpdates ${auth[@]+"${auth[@]}"}
    ;;
  *) echo 'Use archive, verify or upload.' >&2; exit 2 ;;
esac
