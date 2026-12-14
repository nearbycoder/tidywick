# Tidywick

A cozy sorting game about a lighthouse, a storm and a cat called Fig.

[Play in your browser](https://nearbycoder.github.io/tidywick/play/?play=1) · [Explore the island](https://nearbycoder.github.io/tidywick/) · [Watch the 59-second film](https://nearbycoder.github.io/tidywick/gameplay.mp4?v=3) · [Play Fig’s music box](https://nearbycoder.github.io/tidywick/#song)

<img src="docs/screens/desk.webp" alt="The Front Hall, with 216 scattered objects, two packing lists and Fig’s basket" width="960">

Last night’s storm scattered the six singing stars that guide the lantern boats home. There are wet paw prints in the hall. Fig says he can explain.

Choose any of **20 chapters** in two storybooks. Tidy **120 illustrated rooms** with **216 to 288 objects per room**, 672 object designs and 31,320 individual pickups. Find a star underneath each pile. Every six stars complete a different melody and open an illustrated ending.

<img src="docs/screens/intro.webp" alt="Fig’s opening note in the Front Hall" width="23%"> <img src="docs/screens/inspect.webp" alt="Holding an object reveals the name of a towel and its packing list" width="23%"> <img src="docs/screens/atlas.webp" alt="The illustrated chapter map" width="23%"> <img src="docs/screens/music-key.webp" alt="The music box and the story behind the first note" width="23%">

## Your first room

1. Tap anything pictured on either list. As you finish a list, the next one appears.
2. **Hold and slide** over a crowded patch to read the names. Lift your finger without taking anything.
3. Put something in the way into a free basket space. Tap it again to return it. The basket packs matches automatically as new lists appear.
4. Tap a list picture for a specific clue or ask Fig for a hint. Pinch or use the magnifier to zoom, then drag to pan.
5. Collect the singing star. Open **Rooms** to see your photographs, move to a different chapter or visit the music box.

There is no timer. A full basket still lets you pack matches, return an item or undo. Progress and settings stay on the device. Browser saves are separate for each browser profile and can be lost if you clear site data.

All 120 rooms are free. In the iPhone and iPad app, you can watch an optional video ad for two extra basket spaces until you finish or restart that room. Turn off offers in **Settings → Privacy & ads**. The browser, Android, macOS, Windows and Linux editions are ad-free.

[Game support](https://nearbycoder.github.io/tidywick/support.html) · [Privacy and ad choices](https://nearbycoder.github.io/tidywick/privacy.html#choices) · [Apple builds and testing](docs/APPLE.md)

| Keyboard | Action |
| --- | --- |
| Arrow keys | Inspect nearby pieces. Left and right turn pages in the map, room album and music box. |
| Tab and Shift+Tab | Move between controls. The entire pile takes one Tab stop. |
| Enter or Space | Select, start a room or take the suggested step. |
| H, then Enter | Point out a legal move, then take it. |
| U or Z | Undo a move and any automatic basket transfers it triggered. |
| + and − | Zoom and return to the whole room. The mouse wheel also works. |
| Escape | Return, close a page or open the pause menu. |
| 1 through 6 | Play a key on the music box and revisit its discovery. |

## Run the project

Open **Game** in Unity Hub with **Unity 6000.3.29f1** and open [Tidywick.unity](Game/Assets/Scenes/Tidywick.unity). Press Play. The project uses the built-in 2D UI and the classic input manager. The game runs without a service account or third-party design key.

On macOS, close the editor for this project before using the batch commands. Set UNITY_EDITOR to the editor executable if Unity Hub uses a different location.

```sh
./tools/build.sh test
./tools/build.sh touch
./tools/build.sh web
./tools/stage-web.sh
npm ci --prefix tools/qa
npm run site --prefix tools/qa
npm run interface --prefix tools/qa
```

Native targets are mac, windows, linux, android, bundle, ios and simulator. Install the corresponding Unity modules first. The generated players go under Builds. See [builds, checks and release steps](docs/RELEASE.md) for platform details and remaining store work.

## Test coverage

The editor validator exercises overlaps, a full basket, reversible moves, saving, completion and unlocks. The touch check follows hints through every room, checks the actual object silhouettes and exports a route for the browser tests. The longer randomized suite covers alternate picking orders and save recovery.

```sh
./tools/unity.sh -executeMethod Tidywick.Editor.Checks.Run -stress -logFile "$PWD/.work/logs/stress.log"
./tools/check-mac.sh
./tools/check-layout.sh
npm run campaign --prefix tools/qa
```

The browser tests use installed Chrome and a fresh profile. The staged checks serve local files through Playwright and require no server. The interface check also drops a loader, a backdrop and a chapter sheet to test recovery. To try a single chapter on the public build, run `node tools/qa/play.cjs --live --chapter=11`.

## GitHub Pages

The [website](site) includes a before-and-after gallery of every room, chapter links, the opening melody and a captioned film. After staging the Web player, run `./tools/publish-pages.sh` to publish to the origin remote’s gh-pages branch. The script verifies the site and pushes a new tree with a temporary Git index. Configure Pages to publish the root of that branch. Unity’s generated players stay off main.

After UI changes, `npm run film --prefix tools/qa` records a fresh playthrough from the staged player, mixes the original sounds and times the English captions to the new footage. It requires the touch route, Chrome and FFmpeg with libx264.

## Story, art and music

Read the [story and game design](docs/STORY.md), [reference research](docs/RESEARCH.md), [room art](docs/ART.md) and [interface art and prompts](docs/UI-ART.md). The original soundtrack comes from [soundtrack.mjs](tools/soundtrack.mjs) using Node and FFmpeg. Nunito and Fraunces are included under their accompanying SIL Open Font Licenses.
