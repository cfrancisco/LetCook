mergeInto(LibraryManager.library, {
  // Called from PointerCursor.cs. pointer = 1 shows the hand cursor, 0 restores the default.
  LetsCook_SetPointerCursor: function (pointer) {
    var canvas = (typeof Module !== "undefined" && Module.canvas)
      ? Module.canvas
      : document.querySelector("#unity-canvas");
    if (canvas) {
      canvas.style.cursor = pointer ? "pointer" : "";
    }
  }
});
