// The WebGL page preloads the original, compressed PNGs before the first scene.
// Copy a sheet to Unity only when it is decoded, keeping CPU memory off the WASM heap.
mergeInto(LibraryManager.library, {
  CinderportReadSheet: function (name, destination) {
    var bytes = window["cinderportSheets"].get(UTF8ToString(name));
    if (!bytes) return 0;
    if (destination) HEAPU8.set(bytes, destination);
    return bytes.length;
  }
});
