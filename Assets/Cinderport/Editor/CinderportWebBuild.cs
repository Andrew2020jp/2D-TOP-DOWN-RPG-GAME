using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Cinderport
{
#if UNITY_WEBGL
    // WebGL stores many non-block-aligned sprites as raw RGBA. Rounding RGB to
    // 5 bits improves compression without changing any alpha or atlas coordinates.
    internal sealed class WebArtImporter : AssetPostprocessor
    {
        static byte Channel(byte v) => (byte)(((v * 31 + 127) / 255 * 255 + 15) / 31);

        void OnPostprocessTexture(Texture2D texture)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL ||
                !(assetPath.StartsWith("Assets/Cinderport/Art/") || assetPath.StartsWith("Assets/Resources/Companions/")) ||
                texture.width * texture.height < 65536) return;
            var pixels = texture.GetPixels32();
            for (int i=0; i<pixels.Length; i++)
            {
                var c = pixels[i];
                pixels[i] = new Color32(Channel(c.r),Channel(c.g),Channel(c.b),c.a);
            }
            texture.SetPixels32(pixels);
        }
    }

#endif
    public static class CinderportWebBuild
    {
        // Run in an isolated batch project so desktop settings stay untouched.
        public static void Run()
        {
            if (!Application.isBatchMode || EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                throw new InvalidOperationException("Use -batchmode -buildTarget WebGL.");
            const string music = "Assets/WebMusic";
            Directory.CreateDirectory(music);
            foreach (var file in Directory.GetFiles("Assets/StreamingAssets/Cinderport/Music", "*.ogg"))
                File.Copy(file, Path.Combine(music, Path.GetFileName(file)), true);
            AssetDatabase.Refresh();
            // Keep each song outside the startup data. The WebGL importer converts Ogg to AAC.
            var songs = Directory.GetFiles(music, "*.ogg").Select(file => new AssetBundleBuild {
                assetBundleName = Path.GetFileNameWithoutExtension(file).ToLowerInvariant() + ".bundle",
                assetNames = new[] { file.Replace('\\','/') }
            }).ToArray();
            Directory.CreateDirectory("WebTracks");
            if (!BuildPipeline.BuildAssetBundles("WebTracks", songs,
                BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.WebGL))
                throw new InvalidOperationException("Failed to build WebGL music.");
            // Only background art is downsampled. Keep sprite contours and atlases intact.
            foreach (var file in Directory.GetFiles("Assets/Cinderport/Art", "*.png", SearchOption.AllDirectories))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                if (!(name.StartsWith("Ground-") || name.StartsWith("Floor") || name.StartsWith("Sanctum")
                    || name.StartsWith("Arena_") || name.StartsWith("Route_") || name == "CinderportGround"
                    || name == "TitleHarbor")) continue;
                var importer = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\','/'));
                var settings = importer.GetPlatformTextureSettings("WebGL");
                settings.overridden = true;
                settings.maxTextureSize = 1024;
                settings.format = TextureImporterFormat.DXT5;
                settings.compressionQuality = 75;
                importer.SetPlatformTextureSettings(settings);
                importer.SaveAndReimport();
            }
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "APPLICATION:Minimal";
            PlayerSettings.WebGL.initialMemorySize = 128;
            var options = new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Browser",
                target = BuildTarget.WebGL
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("WebGL build failed. Check the Unity log.");
            Debug.Log("WebGL built " + options.scenes.Length + " scenes.");
        }
    }
}
