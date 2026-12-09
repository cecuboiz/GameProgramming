using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Editor tool: Unity menu  Tools > CoinDodge > Make Windows Game (.exe + zip).
// Builds the game as a Windows program into Builds/UncleVova and packs it into
// Builds/UncleVova-Windows.zip, so it can be played on any Windows PC without Unity.
public static class GameExport
{
    [MenuItem("Tools/CoinDodge/Make Windows Game (.exe + zip)")]
    static void MakeWindowsGame()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("Make Windows Game", "No scenes yet. Run Tools > CoinDodge > Build Everything first.", "OK");
            return;
        }

        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds"));
        string folder = Path.Combine(root, "UncleVova");
        string zip = Path.Combine(root, "UncleVova-Windows.zip");
        if (Directory.Exists(folder)) Directory.Delete(folder, true);

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = Path.Combine(folder, PlayerSettings.productName + ".exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Make Windows Game", "The build failed. See the Console window for the reason.", "OK");
            return;
        }

        // Debug files only developers need: leave them out of the zip.
        // Unity names them "..._BurstDebugInformation_DoNotShip" and
        // "..._BackUpThisFolder_ButDontShipItWithYourGame".
        foreach (string pattern in new[] { "*DoNotShip*", "*DontShip*" })
            foreach (string dir in Directory.GetDirectories(folder, pattern))
                Directory.Delete(dir, true);

        if (File.Exists(zip)) File.Delete(zip);
        ZipFile.CreateFromDirectory(folder, zip, System.IO.Compression.CompressionLevel.Optimal, includeBaseDirectory: true);

        long mb = new FileInfo(zip).Length / (1024 * 1024);
        EditorUtility.RevealInFinder(zip);
        EditorUtility.DisplayDialog("Make Windows Game",
            "Done! (" + mb + " MB)\n\n" + zip +
            "\n\nCopy this zip to another Windows PC, unzip it and double-click \"" + PlayerSettings.productName + ".exe\".", "OK");
    }
}
