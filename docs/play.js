"use strict";
const get = selector => document.querySelector(selector);
const canvas = get("canvas"), message = get("#message"), play = get("#play");
const progress = get("progress"), touch = get("#touch"), pad = get("#pad");
const mobile = matchMedia("(pointer: coarse)").matches;
function failed(error) {
  console.error(error);
  message.textContent = "Could not start the game. " + error.message;
  progress.hidden = true;
  play.hidden = play.disabled = false;
  play.textContent = "Retry";
  play.onclick = () => location.reload();
}
async function download(url) {
  for (let attempt = 0; ; attempt++) {
    try {
      // Versioned files can be reused even after the host's short cache lifetime.
      const response = await fetch(url, {cache: url.includes("?v=") ? "force-cache" : "no-cache"});
      if (!response.ok) throw new Error(url + " (" + response.status + ")");
      return await response.arrayBuffer();
    } catch (error) {
      if (attempt === 2) throw error;
      await new Promise(resolve => setTimeout(resolve, 800 * (attempt+1)));
    }
  }
}
// Unity LoadImage accepts PNG and JPEG. Decode transparent WebP sheets with the
// browser, preserving alpha for SpriteContour, and release the canvas immediately.
async function asPng(bytes) {
  const bitmap = await createImageBitmap(new Blob([bytes], {type:"image/webp"}));
  const surface = document.createElement("canvas");
  surface.width = bitmap.width;
  surface.height = bitmap.height;
  surface.getContext("2d").drawImage(bitmap,0,0);
  bitmap.close();
  const blob = await new Promise(resolve => surface.toBlob(resolve, "image/png"));
  surface.width = surface.height = 0;
  if (!blob) throw new Error("Unable to decode game art.");
  return new Uint8Array(await blob.arrayBuffer());
}
// Large Unity data chunks may exceed the HTTP cache's per-file limit.
// Cache Storage is optional, including in private windows and on low-storage devices.
async function openDataCache(version) {
  try {
    const prefix = "cinderport-data-" + location.pathname + "-";
    const current = prefix + version;
    const cache = await caches.open(current);
    for (const name of await caches.keys()) {
      if (name.startsWith(prefix) && name !== current) await caches.delete(name);
    }
    return cache;
  } catch { return null; }
}
async function readPart(url, cache) {
  if (cache) {
    try {
      const hit = await cache.match(url);
      if (hit) return await hit.arrayBuffer();
    } catch { /* Download normally if local storage is unavailable. */ }
  }
  const bytes = await download(url);
  if (cache) {
    try { await cache.put(url, new Response(bytes)); }
    catch { /* A full cache must not interrupt gameplay. */ }
  }
  return bytes;
}
async function start(game) {
  play.hidden = true;
  progress.hidden = false;
  const build = name => "Build/Browser." + name + "?v=" + game.version;
  const loader = document.createElement("script");
  await new Promise((resolve, reject) => {
    loader.onload = resolve;
    loader.onerror = () => reject(new Error("Unity loader unavailable."));
    loader.src = build("loader.js");
    document.head.append(loader);
  });
  window.cinderportSheets = new Map();
  const parts = [];
  const cache = await openDataCache(game.version);
  const tasks = game.sheets.map(file => ["StreamingAssets/Cinderport/" + file + "?v=" + game.version, file]);
  game.parts.forEach((path, i) => tasks.splice(i*6, 0, [path + "?v=" + game.version, i]));
  let loaded = 0;
  message.textContent = "Loading the harbor…";
  async function worker() {
    while (tasks.length) {
      const [url, key] = tasks.shift();
      const bytes = new Uint8Array(typeof key === "number" ? await readPart(url, cache) : await download(url));
      if (typeof key === "number") parts[key] = bytes;
      else window.cinderportSheets.set(key.split(".")[0], key.endsWith(".webp") ? await asPng(bytes) : bytes);
      loaded += bytes.length;
      progress.value = Math.min(85, 85*loaded/(game.mb*1e6));
      message.textContent = "Loading the harbor · " + Math.round(loaded/1e6) + " MB";
    }
  }
  await Promise.all(Array.from({length: 5}, worker));
  const dataUrl = URL.createObjectURL(new Blob(parts));
  parts.length = 0;
  message.textContent = "Starting Cinderport…";
  try {
    await createUnityInstance(canvas, {
      dataUrl, frameworkUrl: build("framework.js.unityweb"), codeUrl: build("wasm.unityweb"),
      streamingAssetsUrl: "StreamingAssets", companyName: "Cinderport", productName: "The Last Crossing",
      productVersion: game.version, devicePixelRatio: 1, cacheControl: url => url.includes("?v=") ? "immutable" : "no-store"
    }, p => progress.value = 85 + 15*p);
  } finally { URL.revokeObjectURL(dataUrl); }
  get("article").hidden = true;
  touch.disabled = false;
  canvas.focus();
}
async function init() {
  if (!document.createElement("canvas").getContext("webgl2")) throw new Error("Enable WebGL 2 and hardware acceleration.");
  const game = JSON.parse(new TextDecoder().decode(await download("game.json?format=2")));
  message.textContent = (mobile ? "Experimental touch controls · Rotate to landscape" : "Keyboard & mouse") +
    " · " + game.mb + " MB first load · Saves in this browser";
  play.disabled = false;
  play.onclick = () => start(game).catch(failed);
}
touch.onclick = () => {
  pad.hidden = !pad.hidden;
  touch.textContent = pad.hidden ? "Touch controls" : "Hide controls";
  canvas.focus();
};
get("#full").onclick = () => get("main").requestFullscreen();
get("#full").hidden = !document.fullscreenEnabled;
canvas.oncontextmenu = e => e.preventDefault();
let aim = [1,0];
const directions = {W:[0,-1], S:[0,1], A:[-1,0], D:[1,0]};
function control(parent, label, key) {
  const b = document.createElement("button");
  parent.append(b);
  if (!key) { b.style.visibility = "hidden"; return; }
  b.textContent = label;
  function emit(down) {
    if (down && directions[key]) aim = directions[key];
    if (key === "Attack") {
      const r = canvas.getBoundingClientRect();
      const pos = {clientX:r.left+r.width*(.5+.13*aim[0]),clientY:r.top+r.height*(.5+.23*aim[1]),bubbles:true,buttons:down?1:0};
      canvas.dispatchEvent(new MouseEvent("mousemove",pos));
      canvas.dispatchEvent(new MouseEvent(down?"mousedown":"mouseup",pos));
    } else {
      const code = key.length===1 ? "Key"+key : key;
      const n = key==="Escape"?27:key==="Space"?32:key.charCodeAt(0);
      canvas.dispatchEvent(new KeyboardEvent(down?"keydown":"keyup",{
        code, key:key==="Space"?" ":key.length===1?key.toLowerCase():key, keyCode:n, which:n, bubbles:true
      }));
    }
  }
  b.onpointerdown = e => { e.preventDefault(); b.setPointerCapture(e.pointerId); canvas.focus(); emit(true); };
  b.onlostpointercapture = () => emit(false);
}
[["Menu","Escape"],["▲","W"],["Map","M"],["◀","A"],["▼","S"],["▶","D"]]
  .forEach(pair => control(get("aside"), ...pair));
[["Q","Q"],["E","E"],["R","R"],["Heal","H"],["Swap","X"],["Use","F"],["Guard","V"],["Roll","Space"],["Hit","Attack"]]
  .forEach(pair => control(get("aside:last-child"), ...pair));
init().catch(failed);
