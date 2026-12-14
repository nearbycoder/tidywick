# Tidywick for iPhone and iPad

Version 1.0, build 5, is a free download targeting iOS and iPadOS 15 or later. The app uses the identifier `com.nearbycoder.tidywick`. Apple processed the signed build for internal TestFlight and accepted the submission into the App Review queue on December 14, 2026 UTC. Release is manual. The submission covers 145 storefronts. The 27 EU storefronts, mainland China, Russia and Vietnam are excluded from this first release.

The [Web game](https://nearbycoder.github.io/tidywick/play/?play=1), native Mac game, Windows, Linux and Android editions remain ad-free. The iOS build is distributed for iPhone and iPad.

## Playing with a full basket

Five unmatched items fill the normal basket. Try to take a sixth unmatched item to see the offer, or use **Pause → More basket space** while the basket is full. **Keep playing** leaves every object in place. Return any spare by tapping it, use Undo or pack an item from a current list. No network connection, purchase or ad is needed to finish any of the 120 rooms.

**Watch ad** starts a request. Finishing the rewarded video unlocks two more spaces for this room. The seven-space basket survives Undo, moving between rooms and relaunching. Completing or restarting the room clears that reward. A closed or unavailable video leaves the free controls available.

**Settings → Privacy & ads** is also available in the pause menu. Turn off **Offer videos** to hide the offer. Open **Ad privacy choices** for the applicable regional options. **Report an ad** prepares a draft the player can review before sending. See [support](https://nearbycoder.github.io/tidywick/support.html) and [privacy and ad choices](https://nearbycoder.github.io/tidywick/privacy.html#choices).

## Advertising configuration

- [AppleDistribution.cs](../Game/Assets/Editor/AppleDistribution.cs) adds Google Mobile Ads 13.13.0 and User Messaging Platform 3.1.0 as pinned Swift packages on iOS export. It sets the two public AdMob identifiers, delays measurement initialization, registers the attribution networks and bundles the static SDKs’ privacy manifests.
- [TidywickRewards.mm](../Game/Assets/Plugins/iOS/TidywickRewards.mm) checks privacy requirements before requesting a video. The player requests general-audience, non-personalized ads with restricted data processing and disables publisher first-party ID. It does not request tracking permission. The privacy choices button can contact the consent service independently of the ad request.
- [AppleBasket.cs](../Game/Assets/Scripts/UI/AppleBasket.cs) binds the reward to the current room and request. Dismissing a pending offer cancels it. A callback from an earlier attempt cannot grant a reward to a new room.
- Debug builds, Simulator and TestFlight installations with a sandbox receipt select Google’s sample rewarded unit. Use [test ads](https://developers.google.com/admob/ios/test-ads) during development. Avoid live ad impressions during QA.

For another publisher, replace the app ID and rewarded unit, configure privacy messages and verify the support and privacy links before distributing your own build. Check the SDK privacy manifests and App Store privacy answers whenever dependencies or collection practices change.

## Archive and upload

Use the Unity editor version in [ProjectVersion.txt](../Game/ProjectSettings/ProjectVersion.txt) with the iOS module, Xcode and a signed-in developer account. Run commands from the repository root. Set `TIDYWICK_APPLE_TEAM` to the developer team ID in the local environment. For API authentication, set `ASC_KEY_PATH`, `ASC_KEY_ID` and `ASC_ISSUER_ID` together, keeping the key outside the checkout.

Select a new build number for each upload. For example, the next build after 5 would use 6.

```sh
export TIDYWICK_IOS_BUILD_NUMBER=6
./tools/apple.sh archive
./tools/apple.sh verify
```

The archive is under `Builds/Apple/<build>/Tidywick.xcarchive`. Verification checks the signature, version, team, device families, identifiers and privacy manifests. Once the archive is ready to send, run `./tools/apple.sh upload`. The upload preserves the build number. Assign the processed build to TestFlight and select it for the appropriate version in App Store Connect. App Review submission and release are separate actions.

The iOS export overrides the common project version. The separate Simulator build and packaging commands are in [RELEASE.md](RELEASE.md). The Simulator archive is named `Tidywick-1.0-Simulator-5.zip` for build 5. A QA player has a separate bundle ID and cannot be packaged by that command.

## Display and gameplay tests

The build 5 layout run passed all 34 iPhone and 30 iPad configurations installed with the iOS 27.2 runtimes on the build Mac. Fourteen additional Unity canvases exercised the inner Duo display, asymmetric insets, narrow windows and older resolutions. The checks covered 78 configurations and 2,186 frames, including every full portrait size used in the store listing.

On an Apple silicon Mac with iOS runtimes installed, use the isolated Simulator player. The default check covers a phone, a tablet and an exact-size open Duo canvas. The full run uses the newest available runtime for every installed iPhone and iPad model and extra layouts for older resolutions and asymmetrical safe areas.

```sh
python3 tools/qa/apple-displays.py
python3 tools/qa/apple-displays.py --reuse --all
python3 tools/qa/apple-displays.py --reuse iPhone-Duo DuoOpen DuoSpread
```

Use `--reuse` only for an unchanged QA build. Each run creates disposable devices, installs `com.nearbycoder.tidywick.qa`, saves the images and a CSV report under `Builds/QA/Apple` and removes the devices it created. The [journey](../Game/Assets/Scripts/UI/AppleProofs.cs) checks control hit targets, both books, inspection, basket choices, seven slots, rotation, undo, six rooms, the ending and music box. It grants a test expansion locally without requesting an ad. The report distinguishes a simulator screen from a Unity canvas rendered at specified pixel dimensions and insets.

Separately, the regular Simulator build was exercised with Google’s sample rewarded video on iPhone 16 Pro, iPhone Duo outer display and 13-inch iPad Pro. The checks included declining, earning the extra spaces, returning the seventh item, Undo, relaunch, restart and disabling offers. Additional iPhone SE and iPad mini tests verified free continuation, rotation and the saved opt-out after a cold start. Device orientation changes in the Duo simulator left its outer window in portrait. Tests at the inner dimensions and transitions between the two layouts used a Unity render target.

Before public release, try the signed TestFlight build on physical devices. Fold and unfold a Duo mid-room, rotate the iPad with a full basket, and relaunch with seven spaces. Also try a connection loss during ad loading, close the offer and put a spare back. Verify that the puzzle stays playable and that the reward is applied at most once.

## Store media

The English (US) submission includes ten screenshots in each of nine iPhone and five iPad groups. The 140 files cover 27 distinct portrait pixel sizes. Each group presents a sequence of scenes. Several resolutions can share one Apple group. The submitted files were checked against App Store Connect by checksum, dimensions, processing status and position.

To prepare a new set, run the full display check, install the dependencies with `npm ci --prefix tools/qa` and pass its output directory to `node tools/qa/apple-screenshots.cjs <directory>`. If a run was split across machines, pass the directories for the same build together. The script checks dimensions, format and image content, then copies the original frames and writes a SHA-256 manifest in a new candidate folder under `Builds/Marketing`. Inspect the sequence before uploading it in App Store Connect. The command leaves prior packages and remote listings untouched.

| Group | Portrait pixels |
| --- | --- |
| iPhone, Dynamic Island, large | 1320×2868, 1290×2796, 1260×2736 |
| iPhone, Dynamic Island, medium | 1206×2622, 1179×2556 |
| iPhone Duo | 1398×2034, 2007×2853 |
| iPhone, Face ID, large | 1284×2778, 1242×2688 |
| iPhone, Face ID, medium | 1170×2532, 1125×2436, 1080×2340 |
| iPhone, 5.5-inch | 1242×2208 |
| iPhone, 4.7-inch | 750×1334 |
| iPhone, 4-inch | 640×1136 |
| iPhone, 3.5-inch | 640×960, 320×480 |
| iPad, 13-inch | 2064×2752, 2048×2732 |
| iPad, 12.9-inch | 2048×2732 |
| iPad, 11-inch and mini | 1668×2420, 1668×2388, 1640×2360, 1512×2316, 1488×2266 |
| iPad, 10.5-inch | 1668×2224 |
| iPad, 9.7-inch | 1536×2048, 768×1024 |

The [store artwork](ART.md#app-store-header-and-search-illustration) is shared by the header and search placements. The local `Builds/Marketing/1.0` package keeps the submitted media, verification CSV, [listing text](STORE.md) and TestFlight notes. The [Apple screenshot specifications](https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications/) describe the available media groups. Legacy image sizes do not change the minimum OS for the app.

## After approval

1. Check the review decision, TestFlight feedback, free price and storefront selection before manually releasing the approved version. Keep the EU storefronts disabled until trader verification is complete. Reassess additional storefronts individually.
2. Once the public listing is available, link the existing app in AdMob, verify [app-ads.txt](https://nearbycoder.github.io/app-ads.txt), and check account and [app readiness](https://support.google.com/admob/answer/10564477?hl=en). The seller file is served from the domain root, outside the game site’s subdirectory.
3. Confirm Google has approved ad serving. A working sample video verifies the integration and reward. Paid impressions depend on approval and available inventory.
