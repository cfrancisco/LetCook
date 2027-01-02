mergeInto(LibraryManager.library, {
  // Called from ResultsUpload.cs. Everything is done by TemplateData/results-upload.js.
  LetsCook_SendResults: function (levels, config) {
    window.letsCookResults.send(UTF8ToString(levels), UTF8ToString(config));
  },

  LetsCook_ShowCode: function (code) {
    window.letsCookResults.showCode(UTF8ToString(code));
  },

  LetsCook_ShowEnd: function (config, finished) {
    window.letsCookResults.showEnd(UTF8ToString(config), finished !== 0);
  },

  LetsCook_LocalTime: function () {
    var text = window.letsCookResults.localTime(new Date());
    var size = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  }
});
