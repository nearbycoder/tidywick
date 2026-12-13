# What we learned from Tidy House

Research pass, December 13, 2026. We looked at the public listing and promotional screenshots, sampled three public gameplay videos, and read their descriptions. We did not run the reference app. These are design observations, not estimates of retention, monetization, or typical session length.

## The loop

The [US iPhone listing](https://apps.apple.com/us/app/tidy-house-clean-room-sort/id6829605223) describes picking scattered items for active categories. An item that does not fit occupies limited space. As each category finishes, the task changes. [Google Play](https://play.google.com/store/apps/details?id=find.tidy.house.sort.puzzle.game) lists the same developer and loop under the name *Tidy House: Find Objects*. Other games share similar titles. We excluded *Tidy Room!* videos from the evidence.

Apple’s screenshots show crowded spaces such as a rooftop, a pool and a school cafeteria. The cleanup itself provides a clear before-and-after image. The screenshots feature three category bins, while the gameplay samples below show two active categories with additional capacity advertised. An advertised setup may differ from a player's first view.

## Gameplay footage

| Source and point in footage | Observation | Decision for Tidywick |
| --- | --- | --- |
| [Drawing Tutorial With Nei, opening](https://www.youtube.com/watch?v=RFPg7dkXtIk&t=1s) and [1:12](https://www.youtube.com/watch?v=RFPg7dkXtIk&t=72s) | The video description names Shycheese. A directed opening tap introduces the task. Soon a viewer can see a heap on the bed and two target counts. | Use pictures of the actual items at each destination. Tapping any missing picture gives a clue. |
| [Drawing Tutorial With Nei, 3:35](https://www.youtube.com/watch?v=RFPg7dkXtIk&t=215s) and [8:21](https://www.youtube.com/watch?v=RFPg7dkXtIk&t=501s) | Several minutes of play reveal more of the living room furniture and change the active tasks. | Keep the transformation visible on screen. Save after individual actions so players can leave mid-room. |
| [Crazy Games Walkthrough, classroom at 0:01](https://www.youtube.com/watch?v=7PbQQfeek1o&t=1s), [2:24](https://www.youtube.com/watch?v=7PbQQfeek1o&t=144s) and [9:32](https://www.youtube.com/watch?v=7PbQQfeek1o&t=572s) | The creator magnifies a desk full of overlapping things. The same desks are easy to recognize as the clutter recedes. | Offer zoom, pan, front-to-back silhouette checks and a way to find the piece on top. |
| [Crazy Games Walkthrough, playground at 0:01](https://www.youtube.com/watch?v=-yNC2sGoxCI&t=1s), [2:24](https://www.youtube.com/watch?v=-yNC2sGoxCI&t=144s) and [8:21](https://www.youtube.com/watch?v=-yNC2sGoxCI&t=501s) | Props change with the environment. Clothing and footwear collect on sports tables. A category finishes and the targets rotate. | Give each location its own vocabulary, with small sets such as a sun hat, shell and towel for a beach outing. Let either set advance the room. |

Crazy Games Walkthrough labels its videos *Tidy House* by level. We could match the interface to the other footage, but could not independently identify that recording's exact store build. The timestamps point to samples, not complete playthroughs. We used no video frames, store images, code, dialogue, level designs or sound from the reference in our game.

## A design opportunity

Some players on [Apple](https://apps.apple.com/us/app/tidy-house-clean-room-sort/id6829605223?see-all=reviews) and [Google Play](https://play.google.com/store/apps/details?id=find.tidy.house.sort.puzzle.game&hl=en) describe frustration with full trays, long ad breaks, or strict move sequences. These are individual reports. They do not establish how often a level is unbeatable.

Our basket is a reversible choice. A full basket still accepts direct matches. A single undo rewinds a chain of automatic transfers. The validator limits how many later objects can sit above an earlier set. The hint system uses that limit to work toward a solution, and every level is checked without an ad, consumable, timer, or purchase. The long-term payoff is the music the player reconstructs and the people who hear it.
