mergeInto(LibraryManager.library, {
  // Called from ProtocolLink.cs. The text of the configuration named in the link, already
  // downloaded by TemplateData/config-link.js; empty if the page has none.
  LetsCook_ConfigFromPage: function () {
    var chosen = window.letsCookConfig;
    var text = (chosen && chosen.text) || "";
    var size = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  },

  // When the draft was left by the configuration page, as in "01/01 às 21:32"; empty if it isn't one.
  LetsCook_DraftTimeFromPage: function () {
    var chosen = window.letsCookConfig;
    var text = (chosen && chosen.savedAt) || "";
    var size = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  }
});
