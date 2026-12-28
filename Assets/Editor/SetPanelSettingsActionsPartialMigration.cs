using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class SetPanelSettingsActionsPartialMigration
{
    private static readonly string[] MethodSignatures =
    {
        @"private\s+void\s+PlayButtonSound\s*\(\s*\)",
        @"private\s+void\s+SetActive\s*\(\s*GameObject\s+obj\s*,\s*bool\s+value\s*\)",
        @"private\s+void\s+SetActive\s*\(\s*Image\s+image\s*,\s*bool\s+value\s*\)",
        @"private\s+void\s+SetCheck\s*\(\s*Image\s+image\s*,\s*bool\s+value\s*\)",
        @"public\s+void\s+VolumeChange\s*\(\s*\)"
    };

    public static void ValidateCurrentProject()
    {
        string uiPath = Path.Combine(Application.dataPath, "Scripts/05_UI");
        string mainSource = File.ReadAllText(Path.Combine(uiPath, "SetPanel.cs"));
        string partialSource = File.ReadAllText(Path.Combine(uiPath, "SetPanel.SettingsActions.cs"));

        Require(mainSource.Contains("public partial class SetPanel : MonoBehaviour") &&
            partialSource.Contains("public partial class SetPanel") &&
            typeof(SetPanel).IsSubclassOf(typeof(MonoBehaviour)),
            "Settings-actions extraction must preserve the original SetPanel MonoBehaviour identity.");

        for (int i = 0; i < MethodSignatures.Length; i++)
        {
            string pattern = @"(?m)^\s*" + MethodSignatures[i] + @"\s*(?=\r?$)";
            Require(!Regex.IsMatch(mainSource, pattern),
                "SetPanel.cs still declares settings helper " + i + ".");
            Require(Regex.Matches(partialSource, pattern).Count == 1,
                "SetPanel.SettingsActions.cs must declare settings helper " + i + " exactly once.");
        }

        MethodInfo[] compiled = typeof(SetPanel).GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        Require(Count(compiled, "PlayButtonSound") == 1 &&
            Count(compiled, "SetActive") == 2 &&
            Count(compiled, "SetCheck") == 1 &&
            Count(compiled, "VolumeChange") == 1,
            "Compiled SetPanel must retain one sound helper, two SetActive overloads, one SetCheck and one VolumeChange callback.");

        Require(partialSource.Contains("AudioManager.Instance.PlayEFAudio(") &&
            partialSource.Contains("obj.SetActive(value)") &&
            partialSource.Contains("image.gameObject.SetActive(value)") &&
            partialSource.Contains("NormalSprite.Instance.CheckBoxYes") &&
            partialSource.Contains("AudioManager.Instance.SetVolume(") &&
            partialSource.Contains("SoundSlider.value") &&
            partialSource.Contains("MusicSlider.value"),
            "Settings helper null guards, checkbox sprite choice, button sound and volume ordering must remain intact.");

        Require(mainSource.Contains("public void SaveInit(SettingSave save)") &&
            mainSource.Contains("private void Awake()") &&
            mainSource.Contains("private void Start()"),
            "Settings persistence and the original SetPanel lifecycle entrypoints must remain on the primary source file.");

        Debug.Log("[SetPanelSettingsActionsPartialMigration] PASS: five settings/audio helpers moved to a partial; two SetActive overloads, public VolumeChange callback, persistence and lifecycle remain intact.");
    }

    private static int Count(MethodInfo[] methods, string name)
    {
        int count = 0;
        for (int i = 0; i < methods.Length; i++)
            if (methods[i].Name == name)
                count++;
        return count;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
