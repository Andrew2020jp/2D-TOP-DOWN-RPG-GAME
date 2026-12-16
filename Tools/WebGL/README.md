# Cinderport in a browser

Use Unity 2022.3.41f1 with WebGL Build Support. On Linux put ffmpeg on PATH before the first asset import. Build in a scratch copy of Assets, Packages and ProjectSettings to isolate the target and compression settings.

```sh
"$UNITY" -batchmode -quit -projectPath "$COPY" -buildTarget WebGL -executeMethod Cinderport.CinderportWebBuild.Run -logFile "$COPY/web.log"
python3 Tools/WebGL/publish.py "$COPY/Browser"
python3 -m http.server --directory docs 8169
```

Run the last two commands from the repository root. Use the page in docs for testing. It preloads the PNGs for HarborArt.jslib, joins the split data file and loads Unity. The default Unity index page lacks those steps. Test Quests, New story and Continue before pushing the refreshed docs folder to cinderport. GitHub Pages serves that folder. Edits under Assets require a new build.

Progress lives in the current browser. For experimental touch input, rotate to landscape and enable Touch controls after loading. The virtual buttons assume default bindings. A desktop with keyboard and mouse is recommended.
