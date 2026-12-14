using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tidywick.Editor
{
    // Follow the normal hints offline to find a route. The exported touch
    // points drive the player through its regular input path in browser QA.
    public static class TouchChecks
    {
        [Serializable] class RouteBook
        {
            public List<Route> rooms = new List<Route>();
            public List<Tap> basket = new List<Tap>();
        }
        [Serializable] class Route { public string key; public List<Tap> taps = new List<Tap>(); }
        [Serializable] class Tap { public int x, y, slot, packed, spare; }
        [MenuItem("Tidywick/Check touch targets")]
        public static void Run()
        {
            var island = JsonUtility.FromJson<Island>(Resources.Load<TextAsset>("Content/island").text);
            island.Compile();
            var routes = new RouteBook();
            int adjusted = 0, taps = 0;
            foreach (var chapter in island.chapters)
            {
                string file = "Assets/StreamingAssets/sheets/" + chapter.key + ".png";
                var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!atlas.LoadImage(File.ReadAllBytes(file))) throw new Exception(file);
                CanvasKit.UseSheet(atlas);
                foreach (var room in island.rooms)
                {
                    if (room.chapter != chapter) continue;
                    if (room == island.rooms[0]) CheckOverflow(room, routes);
                    var board = new Board(room);
                    var path = new Route { key = room.key };
                    routes.rooms.Add(path);
                    while (!board.Clear && path.taps.Count < board.Pieces.Length * 3)
                    {
                        int id = board.Hint();
                        var p = board.Pieces[id];
                        var tap = new Tap { x = p.x, y = p.y, slot = board.State.SlotOf(id) };
                        if (tap.slot < 0 && !Reachable(board, id, tap.x, tap.y))
                        {
                            bool found = false;
                            for (int radius = 5; radius < p.size / 2 && !found; radius += 5)
                                for (int i = 0; i < 16; i++)
                                {
                                    int x = p.x + Mathf.RoundToInt(Mathf.Cos(i * Mathf.PI / 8) * radius);
                                    int y = p.y + Mathf.RoundToInt(Mathf.Sin(i * Mathf.PI / 8) * radius);
                                    if (!Reachable(board, id, x, y)) continue;
                                    tap.x = x; tap.y = y; found = true;
                                    break;
                                }
                            if (!found) room.Fail("Cannot tap " + id);
                            adjusted++;
                        }
                        board.Tap(id);
                        tap.packed = board.PackedCount;
                        for (int n = 0; n < Board.Capacity; n++) if (board.State.Slot(n) >= 0) tap.spare++;
                        path.taps.Add(tap);
                        taps++;
                    }
                    if (!board.Clear) room.Fail("Could not clear room using touch targets.");
                }
                Object.DestroyImmediate(atlas);
            }
            Directory.CreateDirectory("../.work");
            File.WriteAllText("../.work/routes.json", JsonUtility.ToJson(routes));
            Debug.Log($"TIDYWICK TOUCH PASS / {routes.rooms.Count} rooms, {taps} taps, {adjusted} off center.");
        }

        // Supply deterministic tap targets for the Simulator test. Use the same
        // alpha hit tests and collision rules as the player, including after undo.
        static void CheckOverflow(Room room, RouteBook routes)
        {
            var board = new Board(room);
            for (int i = board.DrawOrder.Length - 1; i >= 0 && routes.basket.Count < 7; --i)
            {
                int id = board.DrawOrder[i];
                var item = board.Pieces[id];
                if (!board.Visible(id) || board.IsOpen(id) || board.Cover(id) >= 0 ||
                    item.y < 120 || item.y > 1160 || !Reachable(board, id, item.x, item.y)) continue;
                if (board.Full)
                {
                    if (board.Tap(id) != Move.Full) room.Fail("Expected the basket offer.");
                    board.Expand();
                }
                if (board.Tap(id) != Move.Stashed) room.Fail("Cannot stash spare.");
                routes.basket.Add(new Tap { x = item.x, y = item.y, slot = board.State.SlotOf(id) });
            }
            if (!board.Full || !board.Expanded) room.Fail("Could not fill seven basket spaces.");
        }

        static bool Reachable(Board b, int id, int x, int y)
        {
            for (int dx = -3; dx <= 3; dx += 3)
                for (int dy = -3; dy <= 3; dy += 3)
                    if (CanvasKit.HitPiece(b, new Vector2(x + dx, y + dy), 1) != id) return false;
            return true;
        }
    }
}
