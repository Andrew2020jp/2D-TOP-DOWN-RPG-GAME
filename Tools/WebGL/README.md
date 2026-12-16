# Cinderport WebGL · ブラウザー版のビルド · 网页版构建

[English](#en) · [日本語](#ja) · [简体中文](#zh) · [Commands / コマンド / 命令](#build)

<a id="en"></a>

## English

**The public demo is offline.** The archived build in `docs/` is older than the Unity project. Rebuild after changes to `Assets/`. Running the commands below serves a local copy and leaves GitHub Pages disabled.

1. Install Unity 2022.3.41f1 with WebGL Build Support. Put Node.js 18 or later and FFmpeg with libwebp on `PATH` before the first asset import.
2. Copy `Assets`, `Packages` and `ProjectSettings` into a scratch project so the WebGL target and compression settings stay isolated. Set `UNITY` to the editor executable and `COPY` to that project directory.
3. From the repository root, run the [commands](#build). The second command replaces the local browser assets in `docs/`. Visit [the local player](http://127.0.0.1:8169/) and test **New story**, **Continue** and the in-game **Pause → Quests** screen.

Use the player in `docs/`. It preloads JPEG backgrounds and WebP sprites, rejoins the data chunks and starts Unity. The encoder checks each transparent sheet against its original alpha channel. The player converts the sheets to PNG in memory. The menu theme, artwork, engine and data count toward the initial download. Other songs stream individually from `StreamingAssets/WebTracks`. The default Unity page skips these steps.

Progress stays in that browser. Keyboard and mouse work best. For experimental touch input, rotate to landscape and enable **Touch controls** after loading. The virtual controls assume the default bindings.

<a id="ja"></a>

## 日本語

**公開デモは停止中です。** `docs/` に残っているビルドは Unity プロジェクトより古いため、`Assets/` を変更したら再ビルドしてください。以下の手順はローカル確認用です。GitHub Pages は無効のままです。

1. Unity 2022.3.41f1 に WebGL Build Support を追加します。初回インポートの前に Node.js 18 以上と libwebp 対応の FFmpeg に `PATH` を通します。
2. ビルド先と圧縮設定を分離するため、`Assets`、`Packages`、`ProjectSettings` を作業用プロジェクトにコピーします。`UNITY` はエディターの実行ファイル、`COPY` は作業用プロジェクトのディレクトリです。
3. リポジトリのルートで[コマンド](#build)を実行します。2 番目のコマンドは `docs/` 内のブラウザー用アセットを更新します。[ローカル版](http://127.0.0.1:8169/)を開き、**New story**、**Continue**、ゲーム内の **Pause → Quests** を確認します。

`docs/` のページは JPEG 背景と WebP スプライトを先読みし、分割データを結合して Unity を起動します。エンコーダーは透過画像のアルファ値を原画と照合し、ブラウザーがメモリ上で PNG に戻します。初回の通信量にはエンジン、データ、画像、メニュー曲が含まれます。ほかの楽曲は `StreamingAssets/WebTracks` から必要なときに 1 曲ずつ読み込みます。Unity の標準ページにはこの処理がありません。

進行状況は使用中のブラウザーに保存されます。キーボードとマウスを推奨します。試験的なタッチ操作を使う場合は端末を横向きにし、読み込み後に **Touch controls** を有効にします。仮想ボタンは初期キー設定が前提です。

<a id="zh"></a>

## 简体中文

**公开试玩已下架。** `docs/` 保留的构建早于当前 Unity 工程。改动 `Assets/` 后需要重新构建。下方命令只用于本地测试，GitHub Pages 保持关闭。

1. 安装 Unity 2022.3.41f1 和 WebGL Build Support。首次导入资源前，将 Node.js 18 以上版本和支持 libwebp 的 FFmpeg 加入 `PATH`。
2. 把 `Assets`、`Packages`、`ProjectSettings` 复制到临时工程，隔离构建平台和压缩设置。让 `UNITY` 指向编辑器可执行文件，`COPY` 指向临时工程目录。
3. 在仓库根目录执行[命令](#build)。第二条命令会更新 `docs/` 内的本地网页资源。打开[本地试玩页](http://127.0.0.1:8169/)，检查 **New story**、**Continue** 和游戏内的 **Pause → Quests**。

请使用 `docs/` 下的页面。它会预载 JPEG 背景和 WebP 精灵，合并拆分的数据，再启动 Unity。编码器对照原图检查透明图集的 Alpha 通道，浏览器在内存里把图集转回 PNG。首次下载量包括引擎、数据、图像和菜单主题曲。其余音乐按需从 `StreamingAssets/WebTracks` 逐首加载。Unity 默认页面缺少这些步骤。

进度保存在当前浏览器。推荐键鼠操作。若要体验实验性的触控功能，请横屏并在加载完成后启用 **Touch controls**。虚拟按钮按默认键位工作。

<a id="build"></a>

## Commands · コマンド · 命令

```sh
"$UNITY" -batchmode -quit -projectPath "$COPY" -buildTarget WebGL -executeMethod Cinderport.CinderportWebBuild.Run -logFile "$COPY/web.log"
python3 Tools/WebGL/publish.py "$COPY/Browser"
python3 -m http.server --bind 127.0.0.1 --directory docs 8169
```
