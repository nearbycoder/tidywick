#if UNITY_IOS && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Tidywick
{
    public sealed partial class TidywickGame
    {
        // Values correspond to TWResult in the iOS plug-in.
        enum Result { Unavailable, Closed, Earned, ChoicesSaved, NoChoices, PrivacyUnavailable }
        delegate void NativeReply(int ticket, Result result);
        [DllImport("__Internal")] static extern void TidywickRequest(int ticket, int privacy, int muted, NativeReply reply);
        [DllImport("__Internal")] static extern void TidywickCancel(int ticket);
        [DllImport("__Internal")] static extern IntPtr TidywickResponseID();

        static readonly NativeReply Reply = Received;
        static TidywickGame pending;
        static int sequence;
        int ticket;
        Board offeredBoard;
        bool offerSeen, previousPause;
        string outcome;
        bool CanOfferSpaces => view == View.Game && board != null && board.Full && !board.Expanded && !save.hideOffers;
        bool Waiting => ticket != 0;

        void OfferSpaces()
        {
            if (!CanOfferSpaces || Waiting) return;
            offerSeen = true;
            offeredBoard = board;
            outcome = null;
            ClearMessage();
            Show(Sheet.Basket);
        }

        void OpenPrivacy()
        {
            outcome = null;
            Show(Sheet.Privacy);
        }

        void BeginRequest()
        {
            if (Waiting || pending != null) return;
            bool privacy = sheet == Sheet.Privacy;
            if (!privacy && (!CanOfferSpaces || sheet != Sheet.Basket || offeredBoard != board)) return;
            outcome = null;
            Persist();
            pending = this;
            ticket = ++sequence;
            previousPause = AudioListener.pause;
            AudioListener.pause = true;
            CancelGesture();
            dirty = true;
            TidywickRequest(ticket, privacy ? 1 : 0, save.silent ? 1 : 0, Reply);
        }

        void EndRequest()
        {
            if (!Waiting) return;
            TidywickCancel(ticket);
            pending = null;
            ticket = 0;
            AudioListener.pause = previousPause;
            CancelGesture();
            dirty = true;
        }

        void OnDestroy()
        {
            if (pending == this) EndRequest();
        }

        void ClosePrivacy()
        {
            EndRequest();
            Show(Sheet.Menu);
        }

        void DismissBasket()
        {
            EndRequest();
            offeredBoard = null;
            Show(Sheet.None);
            Say("Tap any spare to put it back.");
        }

        [AOT.MonoPInvokeCallback(typeof(NativeReply))]
        static void Received(int response, Result result)
        {
            if (pending && pending.ticket == response) pending.CompleteRequest(result);
        }

        void CompleteRequest(Result result)
        {
            EndRequest();
            if (sheet == Sheet.Privacy)
            {
                outcome = result == Result.ChoicesSaved ? "Privacy choices updated." :
                    result == Result.NoChoices ? "No regional choices are required here." :
                    "Couldn’t open choices. Check your connection.";
                return;
            }
            if (sheet != Sheet.Basket || offeredBoard != board || !CanOfferSpaces) return;
            if (result == Result.Earned)
            {
                board.Expand();
                Current.extraSpaces = true;
                offeredBoard = null;
                Show(Sheet.None);
                Persist();
                score.Pack(true, board.PackedCount);
                Say("Two more spaces for this room!", 4);
            }
            else outcome = result == Result.Closed ? "Video closed. Your basket is unchanged." :
                result == Result.PrivacyUnavailable ? "Ad choices unavailable. You can still play." :
                "No video available. You can still play.";
        }

        void DrawBasketOffer()
        {
            var r = SheetRect(886, 926);
            Binding(modal, Pad(r, 25), 1, -1.6f);
            PaperPage(modal, r, 1.08f);
            modal.Fig(Waiting ? Pose.Rest : Pose.Welcome, Box(r.center.x, r.y + 39, 232), -4);
            CloseAt(r, DismissBasket);
            modal.Label("Basket full", Across(r, 163, 93, 74), 68, Ink, Face.Title);
            modal.Label("Put an item back to keep playing, or watch one video ad for two extra spaces until you finish or restart this room.",
                Across(r, 270, 167, 81), 38, Ink, Face.Body, TextAnchor.MiddleCenter, true);
            var tray = At(r, 99, 452, 688, 135);
            modal.Picture("tray", tray);
            for (int s = 0; s < Board.MaxCapacity; ++s)
            {
                Rect pocket = Box(tray.center.x + (s - 3) * 91, tray.center.y, 83);
                if (s >= Board.Capacity) modal.Shape(Pad(pocket, 4), Yellow, 22);
                modal.Pocket(1, pocket);
                if (s < Board.Capacity) modal.Item(board.Pieces[board.State.Slot(s)].icon, Pad(pocket, -3));
                else modal.Label("+", pocket, 52, Cream, Face.Bold);
            }
            string status = Waiting ? "Getting your video ready…" : outcome ?? "You can always play for free.";
            modal.Label(status, Across(r, 601, 86, 60), 34, outcome == null ? Teal : Red,
                Face.Bold, TextAnchor.MiddleCenter, true);
            Button(modal, At(r, 63, 727, 372, 121), "Keep playing", DismissBasket, Enamel.Teal, null, 39);
            Button(modal, At(r, 451, 727, 372, 121), Waiting ? "Loading…" : "Watch ad",
                BeginRequest, Enamel.Orange, null, 41, Waiting);
        }

        void DrawPrivacy()
        {
            var r = SheetRect(890, 1134);
            Binding(modal, Pad(r, 23), 1, -1.3f);
            PaperPage(modal, r, 1.05f);
            CloseAt(r, ClosePrivacy);
            modal.Badge(Pin.Seal, Box(r.center.x, r.y + 20, 148), -7);
            modal.Label("Privacy & ads", Across(r, 111, 83, 82), 59, Ink, Face.Title);
            modal.Label("Each video is optional. Google chooses general-audience ads using context like the app, language, device and approximate region from your internet address. We request non-personalized ads.",
                Across(r, 219, 234, 83), 35, Ink, Face.Body, TextAnchor.MiddleCenter, true);
            Switch(r, 463, "Offer videos", Pin.Parcel, !save.hideOffers, () => save.hideOffers = !save.hideOffers);
            Button(modal, At(r, 87, 609, 716, 108), Waiting ? "Checking…" : "Ad privacy choices",
                BeginRequest, Enamel.Teal, Pin.Settings, 40, Waiting);
            Button(modal, At(r, 87, 731, 348, 103), "Privacy policy", () =>
                Application.OpenURL("https://nearbycoder.github.io/tidywick/privacy.html"), Enamel.Ivory, null, 34);
            Button(modal, At(r, 455, 731, 348, 103), "Report an ad", ReportAd, Enamel.Ivory, null, 34);
            modal.Label(outcome ?? "Turning off offers keeps all your progress.",
                Across(r, 846, 88, 68), 31, Teal, Face.Bold, TextAnchor.MiddleCenter, true);
            Button(modal, At(r, 204, 951, 482, 114), "Done", ClosePrivacy, Enamel.Orange, Pin.Check, 43);
        }

        void ReportAd()
        {
            EndRequest();
            string response = Marshal.PtrToStringAnsi(TidywickResponseID());
            string body = "Please review this Tidywick ad.\n\nWhat was shown and why it was inappropriate:\n\n" +
                (string.IsNullOrEmpty(response) ? "" : "\nAd reference: " + response);
            outcome = "You can also email nearbycoder@gmail.com.";
            dirty = true;
            Application.OpenURL("mailto:nearbycoder@gmail.com?subject=Tidywick%20ad%20report&body=" + Uri.EscapeDataString(body));
        }
    }
}
#endif
