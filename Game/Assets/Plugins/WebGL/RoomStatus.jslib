// A text equivalent of the progress line for the page hosting the canvas.
// It is deliberately one-way. The page cannot set a score or unlock a room.
mergeInto(LibraryManager.library, {
  TidywickFocus: function (text) {
    var label = document.getElementById('focus-status');
    if (label) label.textContent = UTF8ToString(text);
  },
  TidywickStatus: function (room, state, packed, total, basket, message) {
    var canvas = Module.canvas;
    canvas.dataset.room = UTF8ToString(room);
    canvas.dataset.view = UTF8ToString(state);
    canvas.dataset.packed = packed;
    canvas.dataset.total = total;
    canvas.dataset.basket = basket;
    var info = document.getElementById('room-status');
    var summary = UTF8ToString(message);
    if (info && info.textContent !== summary) info.textContent = summary;
  }
});
