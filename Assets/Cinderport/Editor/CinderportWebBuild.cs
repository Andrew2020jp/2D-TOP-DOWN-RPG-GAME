using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Cinderport
{
    public static class CinderportWebBuild
    {
        // Run in an isolated batch project so desktop settings stay untouched.
        public static void Run()
        {
            if (!Application.isBatchMode || EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                throw new InvalidOperationException("Use -batchmode -buildTarget WebGL.");
            const string music = "Assets/Resources/WebMusic";
            Directory.CreateDirectory(music);
            foreach (var file in Directory.GetFiles("Assets/StreamingAssets/Cinderport/Music", "*.ogg"))
                File.Copy(file, Path.Combine(music, Path.GetFileName(file)), true);
            AssetDatabase.Refresh();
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
