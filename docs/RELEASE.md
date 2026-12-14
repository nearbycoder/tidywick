# Tidywick releases

[Play on GitHub Pages](https://nearbycoder.github.io/tidywick/play/?play=1) · [Start book two](https://nearbycoder.github.io/tidywick/play/?play=1&chapter=11) · [Watch the film](https://nearbycoder.github.io/tidywick/gameplay.mp4?v=3)

The [Web edition](https://nearbycoder.github.io/tidywick/) is public. The iPhone and iPad release is version 1.0, build 5, submitted for App Review with manual release. See the [Apple release record](APPLE.md) for signing, TestFlight, advertising, availability and screenshots. Web, desktop and Android use version 0.3.0. The Android test packages use build number 3. The application ID is `com.nearbycoder.tidywick`.

## What has been exercised

| Target | Build and checks | Remaining before a public native release |
| --- | --- | --- |
| Web | The staged Web player cleared all 120 rooms and 31,320 pickups in order using browser touch events. The public player passed phone and desktop runs in Inn Lobby and Paper Mill, plus keyboard, album, music box, film and save tests. Safari on the iPhone simulator exercised the live game, rotation, film and music box. | Check low-memory physical phones and slow connections. The player fetches new room art as you play, so it needs a connection. |
| iPhone and iPad | The signed archive passed upload processing and is in internal TestFlight. Simulator tests exercised a full chapter, rotation, basket rewards, privacy, undo, restart and relaunch. Layout checks cover both Duo sizes, including a simulated resize. | Test on hardware, including the Duo hinge, then review Apple’s decision and release manually. Link the public listing in AdMob. |
| Android | ARM64 test APK and Android App Bundle. The Android emulator restored a 0.2 save, packed items, undid a move, changed chapters and restored the new position after a cold start. A separate tablet run covered the wide layout and Painted Pier. | Use a release key and [Android app signing](https://developer.android.com/studio/publish/app-signing) for the bundle. Run [Google Play testing](https://support.google.com/googleplay/android-developer/answer/11926878?hl=en) and check real devices. |
| macOS | Universal ARM64 and x86-64 player. A separate QA player finished all 120 rooms, all 20 endings and all 31,320 pickups. The local build has an ad hoc signature. | Test both processor families and [sign and notarize](https://developer.apple.com/documentation/security/notarizing-macos-software-before-distribution) for public distribution. |
| Windows | x86-64 player package. Its compiled game logic cleared 120 rooms and restored a mid-room save in each. | Run the native window, rendering, audio, keyboard and persistence checks on Windows. |
| Linux | x86-64 tarball with the executable bit preserved. Its compiled game logic passed the same campaign and restore checks. | Run the native player with graphics and audio on the target distributions. |

The desktop rules check runs the packaged assemblies under Unity’s Mono runtime on the development Mac. It does not exercise the Windows and Linux graphics or audio drivers. The iOS and Android journeys used dedicated test devices in simulators and emulators.

## Rebuild

Open the Unity project once with the matching modules installed. Close the editor before running batch jobs. Run one Unity build at a time from the repository root.

```sh
./tools/build.sh test
./tools/build.sh touch
./tools/build.sh web
./tools/stage-web.sh
npm ci --prefix tools/qa
node tools/qa/verify-site.cjs
node tools/qa/interface.cjs
node tools/qa/play.cjs --all
```

The following commands produce local desktop and Android packages, including an Android test APK. Keep the release key and signing credentials outside the checkout. The locally generated test bundle must be rebuilt with the intended signing configuration before distribution.

```sh
./tools/build.sh mac
./tools/build.sh windows
./tools/build.sh linux
./tools/build.sh android
./tools/build.sh bundle
./tools/check-desktop.sh
python3 tools/qa/check-ad-targets.py
./tools/pack.sh macOS Windows Linux Android Web
```

For a signed device archive or an upload, see [Apple builds](APPLE.md#archive-and-upload). To compile the iOS simulator build on Apple silicon, use the simulator SDK with the generated simulator project. The default packaging path matches this command. Set SIMULATOR_APP to point to an alternate Simulator app.

```sh
./tools/build.sh simulator
xcodebuild -project Builds/Simulator/Unity-iPhone.xcodeproj -scheme Unity-iPhone \
  -configuration Release -destination 'generic/platform=iOS Simulator' \
  -sdk iphonesimulator -derivedDataPath "$PWD/.work/sim-data" \
  ARCHS=arm64 ONLY_ACTIVE_ARCH=YES CODE_SIGNING_ALLOWED=NO
./tools/pack.sh Simulator
```

For a device compile check, use the device SDK and a separate generated Xcode project. This command produces an unsigned build. Use that Xcode project with the intended signing configuration for a device archive.

```sh
./tools/build.sh ios
xcodebuild -project Builds/iOS/Unity-iPhone.xcodeproj -scheme Unity-iPhone \
  -configuration Release -destination 'generic/platform=iOS' -sdk iphoneos \
  -derivedDataPath "$PWD/.work/device-data" \
  ARCHS=arm64 ONLY_ACTIVE_ARCH=YES CODE_SIGNING_ALLOWED=NO
```

The packages and SHA256SUMS live in `Builds/Packages/0.3.0` for Web, desktop and Android. The Apple Simulator package uses its own version under `Builds/Packages/1.0`. The Web ZIP contains both the marketing site and player. Serve the unpacked files over HTTP or HTTPS. Directly opening the HTML from disk will prevent the browser from fetching parts of the Unity build.

## Regression checks

- The normal editor pass checks both storybooks, inventory, touch geometry, progression, undo and journal restoration. The stress pass completed 11,976,061 checks with 500 randomized trials per room.
- The [touch checks](../Game/Assets/Editor/TouchChecks.cs) find a path through all 31,320 pieces using the actual painted silhouettes. The [browser route](../tools/qa/play.cjs) sends those positions through the shipped input surface. In the Front Hall it also fills the basket, attempts a sixth spare, verifies free play and undoes the moves. A browser update test restored saved games from the earlier 60-room and 120-room builds.
- Run `./tools/check-mac.sh` and `./tools/check-layout.sh` for the native checks. The QA player uses a temporary journal. Its scripted screenshots cover settings, guide, error, progress, inspect, zoom, map, music, endings and replay. The QA code is excluded from the shipping player.
- The [interface test](../tools/qa/interface.cjs) exercises the gallery, short-screen music keys, film and captions, keyboard announcements, undo, reload and chapter changes. The local test interrupts three downloads and requires recovery. Use `node tools/qa/interface.cjs --live` to test the public build without injecting failures.
- On a new device, play until one item is saved in the basket, then close and reopen the app. Check that the same item and count return. Rotate with a room active, zoom out, move to a different chapter and return to the first. Finish a room, listen to the note, then replay it and verify that the earned star remains.

## Publish the web build

Build and stage Web, run the checks, commit the source and push main. Run `./tools/publish-pages.sh` to update gh-pages. The generated Unity build and streaming assets are included only on that branch. The script checks the site against the Unity content and refuses to publish if required files are missing. Review [Unity Web deployment](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-deploying.html) and [GitHub Pages limits](https://docs.github.com/en/pages/getting-started-with-github-pages/github-pages-limits) when changing the hosting setup.

Keep the Unity version in BuildGame, PlayerSettings and the Web loader aligned. Refresh changed stylesheet, script and film query versions. To recreate the social link preview, use `node tools/qa/share.cjs`. To refresh the captioned video, run `npm run film --prefix tools/qa` after the Web build and touch route are ready.

## Rollout

Run `node tools/qa/share.cjs --store` to prepare the store icons, Google Play feature graphic, link preview, film, captions and [English listing](STORE.md) under Builds/Marketing. The script checks the copy lengths and leaves existing screenshots in place. The iOS 1.0 submission has a separate [screenshot package](APPLE.md#store-media).

Use the playable website to observe how first-time players clear the Front Hall, find an item under an overlap, return an item and recover a note. On TestFlight, ask testers to try both ways of continuing with a full basket. Expand desktop distribution after each packaged app has passed the native checks above.
