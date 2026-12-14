namespace Tidywick
{
    public sealed partial class TidywickGame
    {
#if UNITY_WEBGL && !UNITY_EDITOR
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
            if (loadFailed) summary = "Could not open this room. Try again or go back.";
            else if (loading) summary = "Opening " + island.rooms[pendingRoom].name;
            else if (sheet == Sheet.Intro) summary = Room.name + ". " + Room.introduction + " Press Enter to start.";
            else if (sheet == Sheet.Found) summary = Room.note + ". " + Room.discovery;
            else if (sheet == Sheet.Chapters)
                summary = $"Book {book + 1} of {BookCount}. Choose a chapter. Use the left and right arrows to change books.";
            else if (sheet == Sheet.Rooms)
                summary = $"{island.chapters[browseChapter].name}. {save.ChapterStars(browseChapter)} of {Island.ChapterSize} stars. Use the left and right arrows to change chapters.";
            else if (Playing)
            {
                summary = $"{Room.name}. {board.PackedCount} of {board.Pieces.Length} packed. {stored} in basket. ";
                if (message != null || board.Clear) summary += Guidance();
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
