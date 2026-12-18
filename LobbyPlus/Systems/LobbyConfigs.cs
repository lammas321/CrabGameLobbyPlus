using BepInEx;
using System;
using System.IO;
using System.Linq;

namespace LobbyPlus.Systems;

internal static class LobbyConfigs
{
    private const string NewConfigName = "New config";


    private static readonly string _folder = Path.Combine(Paths.ConfigPath, MyPluginInfo.PLUGIN_GUID);


    internal static string[] FindAll()
        => [.. Directory.GetFiles(_folder, "*.cfg").Select(Path.GetFileNameWithoutExtension).Append(LobbyPlus.LobbyConfig.Name).Distinct(StringComparer.OrdinalIgnoreCase)];

    internal static string Find(string name)
        => Array.Find(FindAll(), config => config.Equals(name, StringComparison.OrdinalIgnoreCase));

    internal static string GetPath(string name)
        => Path.Combine(_folder, $"{name}.cfg");


    internal static string Create()
        => LobbyConfig.Read(FindFreeName(NewConfigName)).Name;

    internal static string Copy(LobbyConfig config)
    {
        LobbyConfig copy = config.CopyAs(FindFreeName($"{config.Name} copy"));
        copy.Save();
        return copy.Name;
    }

    internal static void Delete(string name)
    {
        File.Delete(GetPath(name));
        if (IsDefault(name))
            LobbyPlus.DefaultConfig.Value = FindOther(name);
    }

    internal static string FindOther(string name)
        => Array.Find(FindAll(), config => !config.Equals(name, StringComparison.OrdinalIgnoreCase));

    internal static void Rename(string name, string newName)
    {
        File.Move(GetPath(name), GetPath(newName));
        if (IsDefault(name))
            LobbyPlus.DefaultConfig.Value = newName;

        if (LobbyPlus.LobbyConfig.Name == name)
            LobbyPlus.LobbyConfig = LobbyPlus.LobbyConfig.CopyAs(newName);
    }

    internal static string FindProblemWithName(string newName, string currentName)
    {
        if (newName.Length == 0)
            return "Configs need a name.";

        if (newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || newName.EndsWith('.'))
            return "That name has characters that files can't have in their names.";

        bool onlyChangesCase = newName.Equals(currentName, StringComparison.OrdinalIgnoreCase);
        if (!onlyChangesCase && Find(newName) != null)
            return $"There's already a config named {newName}.";

        return null;
    }


    private static bool IsDefault(string name)
        => name.Equals(LobbyPlus.DefaultConfig.Value, StringComparison.OrdinalIgnoreCase);

    private static string FindFreeName(string wantedName)
    {
        string name = wantedName;
        for (int number = 2; Find(name) != null; number++)
            name = $"{wantedName} {number}";

        return name;
    }
}