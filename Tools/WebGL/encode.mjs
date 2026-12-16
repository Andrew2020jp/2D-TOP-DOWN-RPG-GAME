// Packaging only. Keep the desktop PNGs and verify the WebGL alpha channel byte-for-byte.
import { execFileSync } from "node:child_process";
import { readFileSync, readdirSync, mkdirSync } from "node:fs";
import { join, parse } from "node:path";

const [source, dest] = process.argv.slice(2);
mkdirSync(dest, {recursive:true});
function ffmpeg(...args) {
  return execFileSync("ffmpeg", ["-loglevel","error","-nostdin","-threads","1", ...args],
    {maxBuffer:32*1024*1024});
}
function alpha(path) {
  return ffmpeg("-i",path,"-vf","format=rgba,alphaextract","-f","rawvideo","-pix_fmt","gray","-");
}
for (const file of readdirSync(source).filter(x=>x.endsWith(".png"))) {
  const input = join(source,file);
  const opaque = readFileSync(input)[25] === 2; // PNG truecolor without alpha
  const output = join(dest,parse(file).name + (opaque ? ".jpg" : ".webp"));
  if (opaque) {
    ffmpeg("-i",input,"-pix_fmt","yuvj420p","-q:v","5","-threads","1","-y",output);
  } else {
    ffmpeg("-i",input,"-c:v","libwebp","-quality","90","-pix_fmt","bgra","-y",output);
    if (!alpha(input).equals(alpha(output))) throw new Error("Changed transparency: " + file);
  }
}
