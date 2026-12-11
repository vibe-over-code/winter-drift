using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

/// <summary>Increments the patch version and platform build number before each build.</summary>
public sealed class AutoIncrementBuildVersion : IPreprocessBuildWithReport
{
    public int callbackOrder => -1000;

    public void OnPreprocessBuild(BuildReport report)
    {
        PlayerSettings.bundleVersion = IncrementPatch(PlayerSettings.bundleVersion);

        if (report.summary.platform == BuildTarget.Android)
            PlayerSettings.Android.bundleVersionCode++;
        else if (report.summary.platform == BuildTarget.iOS)
            PlayerSettings.iOS.buildNumber = IncrementNumeric(PlayerSettings.iOS.buildNumber);

        AssetDatabase.SaveAssets();
        UnityEngine.Debug.Log($"Build version set to {PlayerSettings.bundleVersion}");
    }

    private static string IncrementPatch(string version)
    {
        string[] parts = version.Split('.');
        if (parts.Length == 0) return "0.0.1";

        int last = parts.Length - 1;
        if (!int.TryParse(parts[last], out int patch))
            return version + ".1";

        parts[last] = (patch + 1).ToString();
        return string.Join(".", parts);
    }

    private static string IncrementNumeric(string value)
    {
        return int.TryParse(value, out int number) ? (number + 1).ToString() : "1";
    }
}
