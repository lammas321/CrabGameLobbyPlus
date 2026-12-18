using BepInEx.Configuration;
using LobbyPlus.Systems;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LobbyPlus;

public struct LobbyConfig
{
    internal const int ShortestCountdown = 5;
    internal const int ShortestFreezePhase = 5;
    internal const int ShortestOverPhase = 3;
    internal const int FewestMaxPlayers = 2;
    internal const int MostMaxPlayers = 250;


    private static readonly string[] _defaultMotds = [
        "Crab Gaming",
        "This lobby's name keeps changing!!!",
        "Powered by Lobby+"
    ];
    private static readonly string[] _defaultGameModesAndMaps = ["*"];
    private static readonly string[] _defaultServerMessages = [
        "W",
        "This lobby is powered by Lobby+!",
        "I like Turtles"
    ];
    private static readonly string[] _defaultServerDeathMessages = [
        "{PLAYER} died",
        "{PLAYER} fell off",
        "{PLAYER} got mucked",
        "{PLAYER} failed us",
        "{PLAYER} didn't try hard enough",
        "{PLAYER} threw",
        "{PLAYER} couldn't take the pressure",
        "{PLAYER} croaked",
        "{PLAYER} needs a gaming chair",
        "{PLAYER}'s brother was playing"
    ];
    private static readonly string[] _defaultServerKillMessages = [
        "{KILLER} killed {PLAYER}",
        "{KILLER} murdered {PLAYER}",
        "{KILLER} obliterated {PLAYER}",
        "{KILLER} destroyed {PLAYER}",
        "{KILLER} deleted {PLAYER}",
        "{KILLER} curb stomped {PLAYER}",
        "{KILLER} drop kicked {PLAYER}",
        "{KILLER} blasted {PLAYER}",
        "{KILLER} unalived {PLAYER}",
        "{KILLER} mucked {PLAYER}"
    ];
    private static readonly string[] _defaultServerWinMessages = [
        "{PLAYER} won!",
        "{PLAYER} got the W!",
        "{PLAYER} mucked everyone else! Ayo?"
    ];


    public string Name { get; internal set; }
    internal ConfigFile config;
    private Dictionary<ConfigDefinition, string> _savedValues;

    internal ConfigEntry<int> motdCycleTime;
    internal ConfigEntry<string[]> motds;
    internal ConfigEntry<int> type;
    internal ConfigEntry<bool> voiceChatEnabled;
    internal ConfigEntry<int> maxPlayers;
    internal ConfigEntry<string[]> enabledGameModes;
    internal ConfigEntry<string[]> enabledMaps;
    internal ConfigEntry<string> lobbyMap;
    internal ConfigEntry<bool> winnerItemSpam;
    internal ConfigEntry<string[]> winnerItemSpamItems;

    internal ConfigEntry<int> serverMessageCycleTime;
    internal ConfigEntry<string[]> serverMessages;
    internal ConfigEntry<string[]> serverDeathMessages;
    internal ConfigEntry<string[]> serverKillMessages;
    internal ConfigEntry<string[]> serverWinMessages;

    internal ConfigEntry<int> autoStartCountdownMinPlayers;
    internal ConfigEntry<int> autoStartCountdownTime;
    internal ConfigEntry<int> autoStartMinPlayers;

    internal ConfigEntry<int> freezePhaseTime;
    internal ConfigEntry<int> roundOverPhaseTime;
    internal ConfigEntry<int> gameOverPhaseTime;
    internal ConfigEntry<int> winScreenTime;
    internal ConfigEntry<bool> onlyOneRound;


    internal readonly bool HasUnsavedChanges
        => !HasSameValues(_savedValues, ReadValues());


    internal static LobbyConfig Read(string name)
    {
        ConfigFile config = new(LobbyConfigs.GetPath(name), true) { SaveOnConfigSet = false };
        LobbyConfig lobbyConfig = new()
        {
            Name = name,
            config = config,
            _savedValues = [],

            motdCycleTime = config.Bind("MOTD", "MOTDCycleTime", 60,
                "The cycling time between MOTDs in seconds, setting to 0 will disable cycling."),
            motds = config.Bind<string[]>("MOTD", "MOTDs", [.. _defaultMotds],
                "The motds (messages of the day) to cycle through over time."),
            type = config.Bind("Lobby Settings", "Type", 2,
                "The type of lobby. 2=Public, 1=Friends Only, 0=Code Only"),
            voiceChatEnabled = config.Bind("Lobby Settings", "VoiceChatEnabled", true,
                "If voice chat should be enabled in your lobby."),
            maxPlayers = config.Bind("Lobby Settings", "MaxPlayers", 15,
                "The max number of players that can join your lobby, must be set between 2 and 250."),
            enabledGameModes = config.Bind<string[]>("Lobby Settings", "EnabledGameModes", [.. _defaultGameModesAndMaps],
                "The names of the game modes you want to have enabled, or '*' to enable them all."),
            enabledMaps = config.Bind<string[]>("Lobby Settings", "EnabledMaps", [.. _defaultGameModesAndMaps],
                "The names of the maps you want to have enabled, or '*' to enable them all."),
            lobbyMap = config.Bind("Lobby Settings", "LobbyMap", "Dorm",
                "The name of the map you want to use as the lobby. If it is not set to Dorm, then the only way players can ready up is via the !ready command."),

            serverMessageCycleTime = config.Bind("Server Messages", "ServerMessageCycleTime", 45,
                "The cycling time between server messages in seconds, setting to 0 will disable cycling and not show any server messages."),
            serverMessages = config.Bind<string[]>("Server Messages", "ServerMessages", [.. _defaultServerMessages],
                "The server messages to cycle through over time in a random order."),
            serverDeathMessages = config.Bind<string[]>("Server Messages", "ServerDeathMessages", [.. _defaultServerDeathMessages],
                "The server death messages to show when someone dies, leave empty to not show death messages."),
            serverKillMessages = config.Bind<string[]>("Server Messages", "ServerKillMessages", [.. _defaultServerKillMessages],
                "The server kill messages to show when someone kills another player, leave empty to not show kill messages."),
            serverWinMessages = config.Bind<string[]>("Server Messages", "ServerWinMessages", [.. _defaultServerWinMessages],
                "The server win messages to show when someone wins, leave empty to not show win messages."),

            autoStartCountdownMinPlayers = config.Bind("Auto Start", "AutoStartCountdownMinPlayers", 0,
                "The minimum number of players to start the auto start countdown, set to 0 to disable."),
            autoStartCountdownTime = config.Bind("Auto Start", "AutoStartCountdownLength", 5,
                "The length of the auto start countdown in seconds, must be 5 seconds or higher."),
            autoStartMinPlayers = config.Bind("Auto Start", "AutoStartMinPlayers", 0,
                "The minimum number of players to automatically start, set to 0 to disable. The lobby will be skipped if there are enough players at the end of the previous games."),

            winnerItemSpam = config.Bind("Extra Settings", "WinnerItemSpam", true,
                "If items should be spammed when a player wins."),
            winnerItemSpamItems = config.Bind<string[]>("Extra Settings", "WinnerItemSpamItems", [.. Items.vanillaNames],
                "The names of the items you want to have spammed when a player wins, or '*' for every item. Items listed more than once drop more often."),
            freezePhaseTime = config.Bind("Extra Settings", "FreezePhaseTime", 11,
                "The length of the freeze phase in seconds, must be 5 seconds or higher."),
            roundOverPhaseTime = config.Bind("Extra Settings", "RoundOverPhaseTime", 7,
                "The length of the round over phase in seconds, must be 3 seconds or higher."),
            gameOverPhaseTime = config.Bind("Extra Settings", "GameOverPhaseTime", 7,
                "The length of the game over phase in seconds, must be 3 seconds or higher."),
            winScreenTime = config.Bind("Extra Settings", "WinScreenTime", 11,
                "The length of the win screen in seconds, set to 0 to skip."),
            onlyOneRound = config.Bind("Extra Settings", "OnlyOneRound", false,
                "When enabled, only one round will be played before sending everyone back to the lobby (or to the win screen if it isn't to be skipped and only 1 player is alive). This can be paired with AutoStartMinPlayers to play round after round of custom game modes like Infection and Manhunt.")
        };

        lobbyConfig.LimitValues();
        lobbyConfig.Save();
        return lobbyConfig;
    }


    internal readonly LobbyConfig CopyAs(string name)
    {
        LobbyConfig copy = Read(name);
        foreach (ConfigDefinition option in config.Keys)
            copy.config[option].SetSerializedValue(config[option].GetSerializedValue());

        return copy;
    }

    internal readonly bool IsSameAs(LobbyConfig other)
        => Name == other.Name && HasSameValues(ReadValues(), other.ReadValues());

    internal readonly void Save()
    {
        config.Save();
        _savedValues.Clear();
        foreach (var (option, value) in ReadValues())
            _savedValues[option] = value;
    }

    internal readonly void LimitValues()
    {
        if (motdCycleTime.Value < 0)
            motdCycleTime.Value = 0;
        if (motds.Value.Length == 0)
            motds.Value = [.. _defaultMotds];
        if (type.Value < 0 || type.Value > 2)
            type.Value = 2;
        maxPlayers.Value = Math.Clamp(maxPlayers.Value, FewestMaxPlayers, MostMaxPlayers);
        if (enabledGameModes.Value.Length == 0)
            enabledGameModes.Value = [.. _defaultGameModesAndMaps];
        if (enabledMaps.Value.Length == 0)
            enabledMaps.Value = [.. _defaultGameModesAndMaps];

        if (serverMessageCycleTime.Value < 0)
            serverMessageCycleTime.Value = 0;
        if (serverMessages.Value.Length == 0)
            serverMessages.Value = [.. _defaultServerMessages];

        if (autoStartCountdownMinPlayers.Value < 0)
            autoStartCountdownMinPlayers.Value = 0;
        if (autoStartCountdownTime.Value < ShortestCountdown)
            autoStartCountdownTime.Value = ShortestCountdown;
        if (autoStartMinPlayers.Value < 0)
            autoStartMinPlayers.Value = 0;

        winnerItemSpamItems.Value = [.. winnerItemSpamItems.Value.Select(Items.ReplaceVanillaId)];
        if (freezePhaseTime.Value < ShortestFreezePhase)
            freezePhaseTime.Value = ShortestFreezePhase;
        if (roundOverPhaseTime.Value < ShortestOverPhase)
            roundOverPhaseTime.Value = ShortestOverPhase;
        if (gameOverPhaseTime.Value < ShortestOverPhase)
            gameOverPhaseTime.Value = ShortestOverPhase;
        if (winScreenTime.Value < 0)
            winScreenTime.Value = 0;
    }


    private readonly Dictionary<ConfigDefinition, string> ReadValues()
    {
        ConfigFile file = config;
        return file.Keys.ToDictionary(option => option, option => file[option].GetSerializedValue());
    }

    private static bool HasSameValues(Dictionary<ConfigDefinition, string> values, Dictionary<ConfigDefinition, string> otherValues)
        => values.All(value => otherValues[value.Key] == value.Value);
}