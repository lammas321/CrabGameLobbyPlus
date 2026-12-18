using CrabDevKit.Utilities;
using LobbyPlus.Systems;
using System;
using System.Linq;
using UnityEngine.UI;
using static LobbyPlus.LobbyPlus;

namespace LobbyPlus.Editor;

/// <summary>Edits the loaded config itself, along with what the game's own settings, map and mode tabs change.</summary>
internal sealed class LobbyCreationEditor : LobbyConfigEditor
{
    private static LobbyCreationEditor _current;


    private readonly CrabButton _save;


    protected override LobbyConfig Config
        => LobbyPlus.LobbyConfig;


    internal static void Init()
    {
        CrabUi.LobbySettingsCreated += lobby => _current = new(lobby);
        onLobbyConfigLoaded += RefreshCurrent;
        MaxPlayersSlider.SettingChanged += (_, _) => RefreshCurrent();
    }

    internal static void FollowTiles(Deobf_MenuUiCreateLobbyGameModesAndMaps tiles)
    {
        for (int index = 0; index < tiles.modeContainer.childCount; index++)
            tiles.modeContainer.GetChild(index).GetComponent<Toggle>().onValueChanged.AddListener(new Action<bool>(_ => _current.ReadModes()));

        for (int index = 0; index < tiles.mapContainer.childCount; index++)
            tiles.mapContainer.GetChild(index).GetComponent<Button>().onClick.AddListener(new Action(() => _current.ReadMaps()));
    }

    private static void RefreshCurrent()
    {
        if (_current != null && _current._save != null)
            _current.Refresh();
    }


    private LobbyCreationEditor(CrabMenu lobby)
    {
        AddConfigDropdown(lobby.GetCategory("Settings"), Place.First);
        FollowSettings(LobbyGameSettings.lobbySettings);

        CrabCategory category = lobby.CreateCategory("Lobby+", Place.After("Settings"));
        AddManaging(category);
        category.AddHeading("Messages");
        AddMessages(category);
        category.AddHeading("Auto start");
        AddAutoStart(category);
        category.AddHeading("Rounds");
        AddRounds(category);
        AddWinnerItems(category);
        category.AddHeading("Waiting room");
        AddLobbyMap(category);

        _save = lobby.AddFooterButton("Save config");
        _save.Pressed += () =>
        {
            Config.Save();
            Refresh();
        };
        OnRefresh(() => _save.Button.interactable = Config.HasUnsavedChanges);
        Refresh();
    }


    protected override void Open(string name)
    {
        Instance.LoadConfig(name);
    }

    protected override void Reload()
    {
        Instance.LoadConfig(Config.Name);
    }

    protected override void ApplyEdit()
    {
        LobbyGameSettings.UpdatePhaseTimes();
        LobbyGameSettings.UpdateLobbyMap();
        if (LobbyGameSettings.lobbySettings.serverNameField.text.Trim() == Config.motds.Value[0])
            return;

        LobbyGameSettings.isShowingConfig = true;
        LobbyGameSettings.ShowServerName();
        LobbyGameSettings.isShowingConfig = false;
    }


    private void FollowSettings(LobbySettings settings)
    {
        settings.serverNameField.onValueChanged.AddListener(new Action<string>(name =>
        {
            if (!string.IsNullOrWhiteSpace(name))
                Follow(config => config.motds.Value = [name.Trim(), .. config.motds.Value.Skip(1)]);
        }));
        settings.lobbyType.m_OnClick.AddListener(new Action(() => Follow(config => config.type.Value = settings.lobbyType.currentSetting)));
        settings.proximityChat.m_OnClick.AddListener(new Action(() => Follow(config => config.voiceChatEnabled.Value = settings.proximityChat.currentSetting == 1)));
        settings.maxPlayers.m_OnClick.AddListener(new Action(() => Follow(config => config.maxPlayers.Value = settings.maxPlayers.currentSetting)));
    }

    private void Follow(Action<LobbyConfig> change)
    {
        if (!LobbyGameSettings.isShowingConfig)
            Edit(change);
    }

    private void ReadModes()
    {
        GameModeData[] modes = [.. GameModeManager.Instance.allGameModes.Where(LobbyGameSettings.CanBePlayed)];
        string[] enabledModes = LobbyGameSettings.ListEnabled([.. modes.Select(mode => mode.modeName)], index => GameModeManager.Instance.allPlayableGameModes.Contains(modes[index]));
        if (enabledModes.Length != 0)
            Edit(config => config.enabledGameModes.Value = enabledModes);
    }

    private void ReadMaps()
    {
        Map[] maps = MapManager.Instance.maps;
        string[] enabledMaps = LobbyGameSettings.ListEnabled([.. maps.Select(map => map.mapName)], index => MapManager.Instance.playableMaps.Contains(maps[index]));
        if (enabledMaps.Length != 0)
            Edit(config => config.enabledMaps.Value = enabledMaps);
    }
}