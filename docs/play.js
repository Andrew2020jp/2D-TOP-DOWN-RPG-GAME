"use strict";
const get = selector => document.querySelector(selector);
const canvas = get("canvas"), message = get("#message"), play = get("#play");
const progress = get("progress"), touch = get("#touch"), pad = get("#pad");
const mobile = matchMedia("(pointer: coarse)").matches;
// This language setting belongs to the archived launcher. The Unity game is in English.
const language = get("#language");
const labels = {
  en: {
    subtitle: "THE LAST CROSSING", details: "Loading game details…", play: "Play", retry: "Retry",
    desktop: "Keyboard & mouse", mobile: "Experimental touch controls · Rotate to landscape",
    size: "First load", saves: "Saves in this browser", harbor: "Loading the harbor", launch: "Starting Cinderport…",
    controls: "WASD Move · F Interact · Space Roll · Esc Menu", full: "Fullscreen",
    touch: "Touch controls", hide: "Hide controls", failure: "Could not start the game.",
    graphics: "Enable WebGL 2 and hardware acceleration.", decode: "Could not decode the artwork.",
    loader: "Unity loader unavailable.", connection: "Check the files and connection, then try again.",
    Menu: "Menu", Map: "Map", Heal: "Drink", Swap: "Swap", Use: "Use", Guard: "Guard", Roll: "Roll", Hit: "Hit"
  },
  ja: {
    subtitle: "最後の渡し船", details: "ゲーム情報を読み込み中…", play: "プレイ", retry: "再試行",
    desktop: "キーボード・マウス", mobile: "試験版タッチ操作 · 画面を横向きにしてください",
    size: "初回の読込量", saves: "セーブはこのブラウザーに保存", harbor: "港を読み込み中", launch: "Cinderport を起動中…",
    controls: "WASD 移動 · F 調べる · Space 回避 · Esc メニュー", full: "全画面",
    touch: "タッチ操作", hide: "操作を隠す", failure: "起動できませんでした。",
    graphics: "WebGL 2 とハードウェアアクセラレーションを有効にしてください。", decode: "画像を読み取れませんでした。",
    loader: "Unity ローダーが見つかりません。", connection: "ファイルと接続を確認し、もう一度お試しください。",
    Menu: "メニュー", Map: "地図", Heal: "飲む", Swap: "切替", Use: "調べる", Guard: "ガード", Roll: "回避", Hit: "攻撃"
  },
  "zh-Hans": {
    subtitle: "末班渡船", details: "正在读取游戏信息…", play: "开始游戏", retry: "重试",
    desktop: "键盘和鼠标", mobile: "试验性触控 · 请横屏游玩",
    size: "首次加载", saves: "进度保存在此浏览器中", harbor: "正在加载港城", launch: "正在启动余烬港…",
    controls: "WASD 移动 · F 互动 · 空格 翻滚 · Esc 菜单", full: "全屏",
    touch: "触屏按键", hide: "隐藏按键", failure: "游戏启动失败。",
    graphics: "请开启 WebGL 2 和硬件加速。", decode: "无法解码游戏图片。",
    loader: "无法获取 Unity 加载器。", connection: "请检查文件和网络连接后重试。",
    Menu: "菜单", Map: "地图", Heal: "喝药", Swap: "切换", Use: "互动", Guard: "格挡", Roll: "翻滚", Hit: "攻击"
  }
};
const preferred = navigator.language.split("-")[0];
language.value = preferred === "zh" ? "zh-Hans" : preferred === "ja" ? "ja" : "en";
let words = labels[language.value], statusText = () => words.details, retry = false;
function showStatus(render) {
  statusText = render;
  message.textContent = render();
}
function translate() {
  words = labels[language.value];
  document.documentElement.lang = language.value;
  document.title = "Cinderport · " + words.subtitle;
  get("small").textContent = words.subtitle;
  get("footer span").textContent = words.controls;
  play.textContent = retry ? words.retry : words.play;
  touch.textContent = pad.hidden ? words.touch : words.hide;
  get("#full").textContent = words.full;
  for (const button of pad.querySelectorAll("button")) {
    button.textContent = words[button.dataset.label] || button.dataset.label;
  }
  message.textContent = statusText();
}
function problem(code) {
  return Object.assign(new Error(words[code]), { launcherCode: code });
}
function failed(error) {
  console.error(error);
  const reason = error?.launcherCode || "connection";
  showStatus(() => words.failure + " " + words[reason]);
  progress.hidden = true;
  retry = true;
  play.hidden = play.disabled = false;
  play.textContent = words.retry;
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
  if (!blob) throw problem("decode");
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
    loader.onerror = () => reject(problem("loader"));
    loader.src = build("loader.js");
    document.head.append(loader);
  });
  window.cinderportSheets = new Map();
  const parts = [];
  const cache = await openDataCache(game.version);
  const tasks = game.sheets.map(file => ["StreamingAssets/Cinderport/" + file + "?v=" + game.version, file]);
  game.parts.forEach((path, i) => tasks.splice(i*6, 0, [path + "?v=" + game.version, i]));
  let loaded = 0;
  showStatus(() => words.harbor + "…");
  async function worker() {
    while (tasks.length) {
      const [url, key] = tasks.shift();
      const bytes = new Uint8Array(typeof key === "number" ? await readPart(url, cache) : await download(url));
      if (typeof key === "number") parts[key] = bytes;
      else window.cinderportSheets.set(key.split(".")[0], key.endsWith(".webp") ? await asPng(bytes) : bytes);
      loaded += bytes.length;
      progress.value = Math.min(85, 85*loaded/(game.mb*1e6));
      showStatus(() => words.harbor + " · " + Math.round(loaded/1e6) + " MB");
    }
  }
  await Promise.all(Array.from({length: 5}, worker));
  const dataUrl = URL.createObjectURL(new Blob(parts));
  parts.length = 0;
  showStatus(() => words.launch);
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
  if (!document.createElement("canvas").getContext("webgl2")) throw problem("graphics");
  const game = JSON.parse(new TextDecoder().decode(await download("game.json?format=2")));
  showStatus(() => (mobile ? words.mobile : words.desktop) + " · " + words.size + " " + game.mb + " MB · " + words.saves);
  play.disabled = false;
  play.onclick = () => start(game).catch(failed);
}
touch.onclick = () => {
  pad.hidden = !pad.hidden;
  touch.textContent = pad.hidden ? words.touch : words.hide;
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
  b.dataset.label = label;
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
language.onchange = translate;
translate();
init().catch(failed);
