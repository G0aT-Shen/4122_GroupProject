using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Whisper.Editor
{
    /// <summary>Build the shipped scene with an explicit result file, for local and clean-checkout validation.</summary>
    public static class CandidateBuild
    {
        [Serializable] private sealed class Result
        {
            public string result, unityVersion, executable, startedUtc, endedUtc, error;
            public long bytes;
            public int errors, warnings;
            public double seconds;
        }

        public static void Windows(string directory)
        {
            directory = Path.GetFullPath(directory);
            Directory.CreateDirectory(directory);
            var result = new Result { startedUtc = DateTime.UtcNow.ToString("O"),
                unityVersion = Application.unityVersion, executable = Path.Combine(directory, "Whisper.exe") };
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity" },
                    locationPathName = result.executable, target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None
                });
                result.result = report.summary.result.ToString();
                result.bytes = (long)report.summary.totalSize;
                result.seconds = report.summary.totalTime.TotalSeconds;
                result.errors = (int)report.summary.totalErrors;
                result.warnings = (int)report.summary.totalWarnings;
                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException("Candidate build failed: " + result.result);
            }
            catch (Exception error)
            {
                result.result = "Failed"; result.error = error.ToString(); throw;
            }
            finally
            {
                result.endedUtc = DateTime.UtcNow.ToString("O");
                // Build processors can leave their temporary Resources root after removing its contents.
                // Remove only an empty root so an orphan folder .meta does not fail the source-layout gate.
                var resources = Path.Combine(Application.dataPath, "Resources");
                if (Directory.Exists(resources) && Directory.GetFileSystemEntries(resources).Length == 0)
                    AssetDatabase.DeleteAsset("Assets/Resources");
                File.WriteAllText(Path.Combine(directory, "build-result.json"), JsonUtility.ToJson(result, true));
            }
        }

        public static void BatchWindows()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-whisperBuildOutput");
            if (index < 0 || index + 1 >= args.Length) throw new ArgumentException("-whisperBuildOutput is required");
            Windows(args[index + 1]);
        }
    }
}
