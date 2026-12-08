using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Game.EditorTools
{
    // Steam needs steam_appid.txt next to the executable when the game isn't launched through Steam.
    // In the editor it's read from the project root, so without this the build fails SteamAPI_Init().
    public static class CopySteamAppId
    {
        [PostProcessBuild]
        public static void OnPostprocessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.StandaloneWindows && target != BuildTarget.StandaloneWindows64 &&
                target != BuildTarget.StandaloneLinux64 && target != BuildTarget.StandaloneOSX)
                return;

            string source = Path.Combine(Directory.GetCurrentDirectory(), "steam_appid.txt");
            if (!File.Exists(source))
            {
                Debug.LogWarning("[CopySteamAppId] steam_appid.txt not found in project root; build may fail to init Steam.");
                return;
            }

            // pathToBuiltProject is the .exe path on Windows/Linux, or the .app bundle on macOS
            string buildDir = Path.GetDirectoryName(pathToBuiltProject);
            string dest = Path.Combine(buildDir, "steam_appid.txt");
            File.Copy(source, dest, true);
            Debug.Log($"[CopySteamAppId] Copied steam_appid.txt to {dest}");
        }
    }
}
