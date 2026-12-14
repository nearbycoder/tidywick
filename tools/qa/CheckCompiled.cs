using System;
using System.IO;
using System.Web.Script.Serialization;
using Tidywick;

// Compile against each player's shipped Assembly-CSharp instead of the
// editor assemblies. This checks the puzzle logic without a window system.
public static class CheckCompiled
{
    public static void Main(string[] args)
    {
        var island = new JavaScriptSerializer().Deserialize<Island>(File.ReadAllText(args[0]));
        island.Compile();
        int taps = 0;
        foreach (Room room in island.rooms)
        {
            var board = new Board(room);
            int start = taps;
            bool resumed = false;
            while (!board.Clear)
            {
                int id = board.Hint();
                if (id < 0 || ++taps - start > 3 * board.Pieces.Length)
                    throw new InvalidDataException("No solution for " + room.key);
                Move result = board.Tap(id);
                if (result == Move.Covered || result == Move.Full || result == Move.Invalid)
                    throw new InvalidDataException("Illegal move in " + room.key);
                if (!resumed && board.PackedCount >= 15)
                {
                    var loaded = Board.Restore(room, board.Save());
                    if (!board.State.Same(loaded.State)) throw new InvalidDataException("Failed to resume " + room.key);
                    board = loaded;
                    resumed = true;
                }
            }
            if (!resumed) throw new InvalidDataException("Room too short for the resume check " + room.key);
        }
        Console.WriteLine("TIDYWICK MANAGED PLAYER PASS / {0} / {1} rooms, {2} taps", args[1], island.rooms.Length, taps);
    }
}
