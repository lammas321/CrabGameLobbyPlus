using BepInEx;
using BepInEx.Configuration;
using BepInEx.IL2CPP;
using HarmonyLib;
using LobbyPlus.Editor;
using LobbyPlus.Systems;
using System.Globalization;
using UnityEngine;

/* TODO

Fix players not spawning in the next round if they die and send their death packet after the host has gone to the next game? (autostart)



More lobby creation options in the ui

Pick times to remind/update the auto start timer in chat
More auto start options? (Should the countdown stop when the player count falls below the threshhold?)

Afk command
Auto ready command

Properly sync readied players
Prevent dying as a 'bad' player in games modes like tag and h&s when the last 'good' player dies, leading to nobody winning
*/

namespace LobbyPlus;

[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("lammas123.CrabDevKit", ">=1.5.0")]
[BepInDependency("lammas123.ChatCommands")]
public sealed class LobbyPlus : BasePlugin
{
    private const int LowestMaxPlayersSlider = 40;
    private const int HighestMaxPlayersSlider = 250;


    internal static LobbyPlus Instance { get; private set; }

    public delegate void LobbyConfigLoaded();
    public static LobbyConfigLoaded onLobbyConfigLoaded;

    public static LobbyConfig LobbyConfig { get; internal set; }
    public static ConfigEntry<int> MaxPlayersSlider { get; internal set; }

    internal static ConfigEntry<string> DefaultConfig { get; private set; }
    internal static ConfigEntry<KeyCode> MenuKey { get; private set; }


    public override void Load()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

        Instance = this;

        ConfigLists.Register();
        DefaultConfig = Config.Bind("Lobby+", "DefaultLobbyConfig", "Default",
            "The name of the lobby config to load by default.");
        LoadConfig(DefaultConfig.Value);

        MaxPlayersSlider = Config.Bind("Lobby+", "MaxPlayersSlider", LowestMaxPlayersSlider,
            new ConfigDescription("The highest the max players slider can go to.", new AcceptableValueRange<int>(LowestMaxPlayersSlider, HighestMaxPlayersSlider)));

        MenuKey = Config.Bind("Lobby+", "MenuKey", KeyCode.None,
            "The key that opens the Lobby+ menu while hosting, None for no key.");

        MessageOfTheDay.Init();
        LobbyGameSettings.Init();
        LobbyCreationEditor.Init();
        InGameEditor.Init();
        ServerMessages.Init();

        ChatCommands.Api.RegisterCommand(new ReadyCommand());
        ChatCommands.Api.RegisterCommand(new UnreadyCommand());
        ChatCommands.Api.RegisterCommand(new LoadLobbyCommand());
        ChatCommands.Api.RegisterCommand(new ReloadLobbyCommand());

        Harmony harmony = new(MyPluginInfo.PLUGIN_NAME);
        harmony.PatchAll(typeof(Patches));

        Log.LogInfo($"Initialized [{MyPluginInfo.PLUGIN_NAME} {BuildInfo.VERSION}]");
    }

    internal void LoadConfig(string name)
    {
        UseConfig(LobbyConfig.Read(name));
    }

    internal void UseConfig(LobbyConfig config)
    {
        LobbyConfig = config;
        onLobbyConfigLoaded?.Invoke();
    }
}