namespace Tidywick
{
    public sealed partial class TidywickGame
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void TidywickFocus(string text);

        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void TidywickStatus(string room, string state, int packed, int total, int basket, string message);

        void Announce()
        {
            bool room = view == View.Game && board != null;
            string state = loading ? "Loading" : loadFailed ? "Error" : sheet != Sheet.None
                ? sheet.ToString() : room && board.Clear ? "Clear" : view.ToString();
            int stored = 0;
            if (room)
                for (int n = 0; n < Board.Capacity; n++) if (board.State.Slot(n) >= 0) stored++;
            string summary;
            if (loadFailed) summary = "Could not load the picture. Press Enter to try again or Escape to go back.";
            else if (loading) summary = "Opening " + island.rooms[pendingRoom].name;
            else if (sheet == Sheet.Intro) summary = Room.name + ". " + Room.introduction + " Press Enter to start.";
            else if (sheet == Sheet.Found) summary = Room.note + ". " + Room.discovery;
            else if (sheet == Sheet.Chapters)
                summary = $"Book {book + 1} of {BookCount}. Choose a chapter. Use the left and right arrows to change books.";
            else if (sheet == Sheet.Rooms)
                summary = $"{island.chapters[browseChapter].name}. {save.ChapterStars(browseChapter)} of {Island.ChapterSize} stars. Use the left and right arrows to change chapters.";
            else if (sheet == Sheet.Songs)
            {
                summary = "Music box. " + island.chapters[songChapter].name + ". " +
                    save.ChapterStars(songChapter) + " of six notes. Use number keys 1 to 6 to play them. Left and right change chapters.";
                if (tuneKey >= 0) summary += lockedKey ? " Find the note in " + island.rooms[tuneKey].name :
                    " " + island.rooms[tuneKey].note + ". " + island.rooms[tuneKey].discovery;
            }
            else if (sheet == Sheet.Menu) summary = "Game menu. Tab to choose a setting, Return to change it, Escape to close.";
            else if (sheet == Sheet.How) summary = "Match either list. Select an extra item to save it in the basket. " +
                "Select it there to put it back. Use the arrows to inspect items, H for a hint and Enter to take it.";
            else if (sheet == Sheet.Memory) summary = island.rooms[memory].note + ". " + island.rooms[memory].discovery;
            else if (sheet == Sheet.Restart) summary = "Restart this room? This puts every item back. Choose Cancel or Restart.";
            else if (view == View.Finale) summary = island.chapters[CurrentChapter].ending + ". " + island.chapters[CurrentChapter].caption;
            else if (Playing)
            {
                summary = $"{Room.name}. {board.PackedCount} of {board.Pieces.Length} packed. {stored} in basket. ";
                if (message != null || board.Clear) summary += Guidance() + (suggested >= 0 ? " Press Enter to take this step." : "");
                else for (int card = 0; card < 2; card++)
                {
                    int q = board.RequestAt(card);
                    if (q < 0) break;
                    var list = Room.requests[q];
                    summary += list.name + ". ";
                    for (int n = 0; n < 3; n++)
                    {
                        int goal = q * 3 + n;
                        if (!board.GoalDone(goal)) summary += list.items[n] + " " + (Room.quantities[goal] - board.State.Count(goal)) + " left. ";
                    }
                }
            }
            else summary = "Tidywick. " + state + ".";
            TidywickStatus(room ? Room.key : "", state, room ? board.PackedCount : 0,
                room ? board.Pieces.Length : 0, stored, summary);
        }
#endif
    }
}
