# Tidywick • Story and game design

## The hook

A storm has knocked the music out of the lighthouse. Fig, a small orange cat with suspiciously wet paws, has until the keeper comes home to find the six missing notes. The notes are hiding under everyone’s things.

The first room tells the player what to do through the objects themselves. A sun hat, a shell and a towel belong together. A toy boat and its life ring belong on the second list. A player who finds something else can lift it into the basket, see what was underneath and put it back. The more they clear, the more of the hand-painted setting they see.

## A rhythm that fits a phone

- **One tap** sends a matching object home. Hold and slide across pieces to inspect them. Let go without taking anything. A list picture can point out the item covering a match. Pinch to look closer.
- **One list** needs three kinds of objects, four to eight of each, for 18 individual pickups. Two lists are live. As a list changes, matches in the basket transfer automatically.
- **One room** holds 12 to 16 lists and 216 to 288 pieces. The same recognizable shapes appear at different angles and different depths. A full five-space basket still lets the player take a match, put something back or undo. Progress saves after every move.
- **One chapter** tells a complete six-room story. Each cleared room gives the player a star they can tap to hear a note. The sixth star plays their tune over an illustrated ending. The music box pairs each note with the discovery that earned it. A locked key names the room where it can be found.
- **One book** contains ten independently playable chapters. The first book has 15,120 pickups. The second adds 16,200. Completing all 120 rooms unlocks a performance of the full score.

There is no countdown. Fig’s problem gives the search a purpose while the player sets the pace. A player with two minutes to spare can leave a room with its basket half full and return to the same pile.

## How the journal helps

Each chapter starts at a landmark on the map. Six photographs show where the story goes. The little paw points to the current room and stars mark the ones Fig has already searched. A player can come back to finish a pile, read an earlier discovery, replay a room or listen to the notes collected so far. The same landmarks appear on the map and the packing desk.

## Book one — Around the island

Fig starts by trying to bring the keeper home. Once the lantern is lit, deliveries and invitations carry him farther from the lighthouse. Pip, the smallest mail gull, joins the search. By the end of the festival, Fig and Pip can take the first lantern boat out themselves.

| Chapter | Rooms | The mystery |
| --- | --- | --- |
| Tidywick Light | 1–6 | Who left a line of wet prints between the door and the lantern? |
| Honeybell Market | 7–12 | What is the last line of Aunt Bea’s recipe, and why did the dough sneeze? |
| Fernwake Gardens | 13–18 | Where does a vine go when it outgrows the roof? |
| Gullpost Island | 19–24 | Who lives behind the blue door on Pip’s last envelope? |
| Patchwork Row | 25–30 | Where did the missing square of sky go? |
| Driftwood Docks | 31–36 | Who needs a boat the size of a slipper? |
| Painted Pier | 37–42 | Why have the painters run out of orange? |
| Clockwork Hill | 43–48 | Where is the town’s missing minute? |
| Moonrise Ridge | 49–54 | How can someone four inches tall see a comet? |
| Starfall Fair | 55–60 | Who should captain the first lantern boat? |

## Book two — Beyond the bay

An old travel book with a key tucked between the pages gives the friends a route beyond the island. A recurring motif is an ordinary object that becomes a way to see something differently. A polished tray shows the lighthouse, holes in a tent become a map of fireflies, and a folded page becomes a boat. Their final delivery is a book of their own.

| Chapter | Rooms | The mystery |
| --- | --- | --- |
| Gullwing Inn | 61–66 | How did the keeper draw an upside-down view of the sea? |
| The Poppy Line | 67–72 | Why does the luggage need water and a window seat? |
| Acorn School | 73–78 | Whose voice would complete the school song? |
| Sunpool Bay | 79–84 | Can a castle set sail when the tide comes in? |
| Marble Museum | 85–90 | What belongs on the smallest plinth under the biggest skeleton? |
| Mistfall Springs | 91–96 | Can Fig and Pip make a floating nest for a cold gull chick? |
| Firefly Camp | 97–102 | Why leave holes in the roof of a tent? |
| Snowberry Lodge | 103–108 | Where does the green thread end? |
| Cloudtop Harbor | 109–114 | How do you mend a balloon with a star? |
| Letter Cove | 115–120 | What happens when the travel book runs out of pages? |

## How to add a chapter

Start with a mystery whose answer is visible in the final picture. Write the opening question and the discovery in each room before picking the objects. A room should answer one question and leave another small lead. Keep it readable if the player starts that chapter first.

1. Add a chapter and six rooms to [island.json](../Game/Assets/Resources/Content/island.json). Keep existing keys, seeds, request order, surfaces and item indices stable so recorded moves still identify the same pieces.
2. Give the chapter six notes, a unique melody, 64 labeled icons and a 1536 × 1536 transparent sheet. The four 768-pixel quadrants each contain 16 items. Reuse helpful visual vocabulary, then introduce local sets such as a stamp punch and a ticket stub on the railway. The two opening lists should describe the room.
3. Paint a clean backdrop for each room, then mark its usable surfaces in 1000 × 1250 coordinates. Store each rectangle as left, top, width and height. Make the biggest region the floor. Add smaller regions where objects could sit on tables, bunks and window seats. Keep the top right clear for zoom.
4. Add the six JPEG backdrops, chapter PNG and widescreen ending to [StreamingAssets](../Game/Assets/StreamingAssets). Pack a two-column, three-row JPEG preview named preview-KEY.bytes in Resources/Art. Draw a new landmark, extend the [landmark sheet](UI-ART.md) and export a matching WebP for the website. The website also needs a short clue and a chapter image. Keep the website book picker in sync when a new book begins.
5. Run the editor checks, the silhouette touch routes and a phone playthrough. Review the first pile, the half-cleared floor and the clean room. Check the finale in both orientations, especially the framing of Fig’s face.

The first follow-up playtest should measure whether new players can find an exposed match, understand what filled their basket, and recover without a prompt. Watch for accidental pickups at the edges of slender objects and whether the pile is still interesting after the first hundred taps. Ask players what they think the clue means before offering a hint. Use that evidence to tune spacing and object contrast before expanding another book.
