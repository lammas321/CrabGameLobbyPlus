using SteamworksNative;
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static LobbyPlus.LobbyPlus;

namespace LobbyPlus.Systems;

internal static class LobbyGameSettings
{
    internal const int DormMapId = 6;

    private const int DisabledShadeIndex = 2;


    internal static LobbySettings lobbySettings;
    internal static Deobf_MenuUiCreateLobbyGameModesAndMaps lobbyGameModesAndMaps;

    internal static bool isShowingConfig = false;
    internal static bool shouldPlayRound = true;

    internal static void Init()
    {
        onLobbyConfigLoaded += LobbyConfigLoaded;
        MaxPlayersSlider.SettingChanged += (_, _) =>
        {
            if (lobbySettings != null)
                ShowMaxPlayers();
        };
    }

    internal static void LobbyConfigLoaded()
    {
        UpdateSettings();

        if (lobbySettings != null)
            UpdateLobbySettings();
        if (lobbyGameModesAndMaps != null)
            UpdateLobbyGameModesAndMaps();

        if (SteamManager.Instance.currentLobby.m_SteamID == 0UL || !SteamManager.Instance.IsLobbyOwner())
            return;

        ServerSend.LobbySettingsUpdate(LobbyManager.Instance.gameSettings);

        switch (LobbyManager.Instance.gameSettings.field_Public_EnumNPublicSealedvaLoFrPu4vUnique_0)
        {
            case GameSettings_LobbyType.LobbyCodeOnly:
                SteamMatchmaking.SetLobbyType(SteamManager.Instance.currentLobby, ELobbyType.k_ELobbyTypeInvisible);
                SteamMatchmaking.SetLobbyType(SteamManager.Instance.currentLobby, ELobbyType.k_ELobbyTypePrivate);
                break;
            case GameSettings_LobbyType.Friends:
                SteamMatchmaking.SetLobbyType(SteamManager.Instance.currentLobby, ELobbyType.k_ELobbyTypeFriendsOnly);
                break;
            case GameSettings_LobbyType.Public:
                SteamMatchmaking.SetLobbyType(SteamManager.Instance.currentLobby, ELobbyType.k_ELobbyTypePublic);
                break;
        }
        SteamMatchmaking.SetLobbyData(SteamManager.Instance.currentLobby, "Voice Chat", (LobbyManager.Instance.gameSettings.field_Public_Int32_3 == 1).ToString());
        SteamMatchmaking.SetLobbyMemberLimit(SteamManager.Instance.currentLobby, LobbyManager.Instance.gameSettings.field_Public_Int32_4);

        SteamMatchmaking.SetLobbyData(SteamManager.Instance.currentLobby, "Modes", GameModeManager.Instance.GetAvailableModesString());
        SteamMatchmaking.SetLobbyData(SteamManager.Instance.currentLobby, "Maps", MapManager.Instance.GetAvailableMapsString());

        if (LobbyManager.Instance.gameMode == GameModeManager.Instance.defaultMode && LobbyManager.Instance.map != MapManager.Instance.defaultMap)
            ServerSend.LoadMap(MapManager.Instance.defaultMap.id, GameModeManager.Instance.defaultMode.id);
    }

    internal static void UpdateSettings()
    {
        LobbyManager.Instance.gameSettings.field_Public_EnumNPublicSealedvaLoFrPu4vUnique_0 = (GameSettings_LobbyType)LobbyPlus.LobbyConfig.type.Value;
        LobbyManager.Instance.gameSettings.field_Public_Int32_3 = LobbyPlus.LobbyConfig.voiceChatEnabled.Value ? 1 : 0;
        LobbyManager.Instance.gameSettings.field_Public_Int32_4 = LobbyPlus.LobbyConfig.maxPlayers.Value;

        if (GameModeManager.Instance != null)
            UpdateGameModeSettings();

        if (MapManager.Instance != null)
            UpdateMapSettings();

        UpdatePhaseTimes();
    }
    internal static void UpdatePhaseTimes()
    {
        ServerConfig.field_Public_Static_Int32_5 = LobbyPlus.LobbyConfig.freezePhaseTime.Value;
        ServerConfig.field_Public_Static_Int32_7 = LobbyPlus.LobbyConfig.roundOverPhaseTime.Value;
        ServerConfig.field_Public_Static_Int32_8 = LobbyPlus.LobbyConfig.gameOverPhaseTime.Value;
    }
    internal static void UpdateLobbyMap()
    {
        MapManager.Instance.defaultMap = FindLobbyMap(LobbyPlus.LobbyConfig.lobbyMap.Value);
    }
    internal static void UpdateGameModeSettings()
    {
        GameModeManager.Instance.allPlayableGameModes.Clear();
        foreach (GameModeData gameModeData in GameModeManager.Instance.allGameModes)
            if (CanBePlayed(gameModeData) && IsEnabled(gameModeData.modeName, LobbyPlus.LobbyConfig.enabledGameModes.Value))
                GameModeManager.Instance.allPlayableGameModes.Add(gameModeData);
    }
    internal static void UpdateMapSettings()
    {
        MapManager.Instance.playableMaps.Clear();
        foreach (Map map in MapManager.Instance.maps)
            if (IsEnabled(map.mapName, LobbyPlus.LobbyConfig.enabledMaps.Value))
                MapManager.Instance.playableMaps.Add(map);

        UpdateLobbyMap();
    }

    internal static bool CanBePlayed(GameModeData gameMode)
        => !gameMode.skipAsString && gameMode.isPlayable;

    internal static bool IsEnabled(string name, string[] enabledNames)
        => enabledNames[0] == "*" || enabledNames.Any(enabledName => IsSameName(enabledName, name));

    internal static string[] ListEnabled(string[] names, Func<int, bool> isEnabled)
    {
        string[] enabledNames = [.. names.Where((_, index) => isEnabled(index))];
        if (enabledNames.Length == names.Length)
            return ["*"];

        return enabledNames;
    }

    internal static Map FindLobbyMap(string name)
        => MapManager.Instance.maps.LastOrDefault(map => IsSameName(map.mapName, name)) ?? MapManager.Instance.maps[DormMapId];

    internal static bool IsSameName(string name, string otherName)
        => Simplify(name) == Simplify(otherName);

    private static string Simplify(string name)
        => name.Replace(" ", "").ToLower();

    internal static void UpdateLobbySettings()
    {
        Instance.Config.Reload();
        ShowMaxPlayers();

        isShowingConfig = true;
        ShowServerName();
        lobbySettings.lobbyType.SetSettings(Enum.GetNames(typeof(GameSettings_LobbyType)), LobbyPlus.LobbyConfig.type.Value);
        lobbySettings.proximityChat.SetSetting(LobbyPlus.LobbyConfig.voiceChatEnabled.Value);
        isShowingConfig = false;
    }
    internal static void ShowMaxPlayers()
    {
        ServerConfig.field_Public_Static_Int32_0 = MaxPlayersSlider.Value;

        isShowingConfig = true;
        lobbySettings.maxPlayers.slider.maxValue = ServerConfig.field_Public_Static_Int32_0;
        lobbySettings.maxPlayers.SetSettings(LobbyPlus.LobbyConfig.maxPlayers.Value);
        isShowingConfig = false;
    }
    internal static void ShowServerName()
    {
        lobbySettings.serverNameField.text = LobbyPlus.LobbyConfig.motds.Value[0];
        lobbySettings.UpdateServerName();
    }
    internal static void UpdateLobbyGameModesAndMaps()
    {
        Transform modes = lobbyGameModesAndMaps.modeContainer;
        for (int i = 0; i < modes.childCount; i++)
            UpdateModeTile(modes.GetChild(i));

        Transform maps = lobbyGameModesAndMaps.mapContainer;
        for (int i = 0; i < maps.childCount; i++)
            UpdateMapTile(maps.GetChild(i));
    }

    private static void UpdateModeTile(Transform tile)
    {
        if (!int.TryParse(tile.name, out int modeId))
            return;

        GameModeData mode = GameModeManager.Instance.allGameModes[modeId];
        tile.GetComponent<Toggle>().SetIsOnWithoutNotify(GameModeManager.Instance.allPlayableGameModes.Contains(mode));
    }

    private static void UpdateMapTile(Transform tile)
    {
        if (!int.TryParse(tile.name, out int mapId))
            return;

        GameObject disabledShade = tile.GetChild(DisabledShadeIndex).gameObject;
        disabledShade.SetActive(!MapManager.Instance.playableMaps.Contains(MapManager.Instance.maps[mapId]));
    }
}