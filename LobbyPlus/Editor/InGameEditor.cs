using BepInEx.Configuration;
using CrabDevKit.Utilities;
using LobbyPlus.Systems;
using System;
using System.Collections.Generic;
using System.Linq;
using static LobbyPlus.LobbyPlus;

namespace LobbyPlus.Editor;

/// <summary>Edits a copy, so the running lobby only changes when the host applies or saves.</summary>
internal sealed class InGameEditor : LobbyConfigEditor
{
    private static InGameEditor _instance;


    private readonly CrabWindow _window = CrabUi.CreateWindow();
    private LobbyConfig _draft;


    protected override LobbyConfig Config
        => _draft;

    protected override bool CanDelete
        => base.CanDelete && _draft.Name != LobbyPlus.LobbyConfig.Name;

    private static bool IsHosting
        => SteamManager.Instance.IsLobbyOwner() && LobbyManager.Instance.gameMode.type != GameModeData_GameModeType.Practice;


    internal static void Init()
    {
        onLobbyConfigLoaded += () => _instance?.StartOver();
        CrabUi.PauseMenuCreated += menu =>
        {
            if (IsHosting)
                menu.AddButton("Lobby+", Place.After("Settings")).Pressed += Open;
        };
        CrabUi.SettingsCreated += settings =>
        {
            CrabKeybind key = settings.GetCategory("Controls").AddKeybind("Lobby+ menu", MenuKey.Value);
            key.Setting.Description = "Only works while hosting.";
            key.Changed += value => MenuKey.Value = value;
        };
    }

    internal static void ReadKey()
    {
        if (CrabUi.IsCapturingInput || !PlayerInput.CheckInputDown((int)MenuKey.Value) || !IsHosting)
            return;

        if (_instance != null && _instance._window.IsOpen)
            _instance._window.Close();
        else
            Open();
    }

    private static void Open()
    {
        _instance ??= new();
        _instance._window.Open();
    }


    private InGameEditor()
    {
        CrabCategory lobby = _window.CreateCategory("Lobby");
        AddConfigDropdown(lobby);
        AddManaging(lobby);
        lobby.AddHeading("Lobby");
        AddLobbySettings(lobby);
        AddLobbyMap(lobby);

        CrabCategory tiles = _window.CreateCategory("Maps & Modes");
        AddModesAndMaps(tiles);

        AddMessages(_window.CreateCategory("Messages"));

        CrabCategory rounds = _window.CreateCategory("Rounds");
        rounds.AddHeading("Auto start");
        AddAutoStart(rounds);
        rounds.AddHeading("Rounds");
        AddRounds(rounds);
        AddWinnerItems(rounds);

        CrabButton save = _window.AddFooterButton("Save and apply");
        save.Pressed += Save;
        OnRefresh(() => save.Button.interactable = _draft.HasUnsavedChanges);

        CrabButton apply = _window.AddFooterButton("Apply");
        apply.Pressed += Apply;
        OnRefresh(() => apply.Button.interactable = !_draft.IsSameAs(LobbyPlus.LobbyConfig));

        _draft = LobbyPlus.LobbyConfig.CopyAs(LobbyPlus.LobbyConfig.Name);
        _window.Opened += Refresh;
    }


    protected override void Open(string name)
    {
        if (name == LobbyPlus.LobbyConfig.Name)
        {
            StartOver();
            return;
        }

        _draft = LobbyConfig.Read(name);
        Refresh();
    }

    protected override void Reload()
    {
        _draft = LobbyConfig.Read(_draft.Name);
        Refresh();
    }

    protected override void Rename(string newName)
    {
        base.Rename(newName);
        _draft = _draft.CopyAs(newName);
    }


    private void StartOver()
    {
        _draft = LobbyPlus.LobbyConfig.CopyAs(LobbyPlus.LobbyConfig.Name);
        if (_window.IsOpen)
            Refresh();
    }

    private void Apply()
    {
        if (!_draft.IsSameAs(LobbyPlus.LobbyConfig))
            Instance.UseConfig(_draft);
    }

    private void Save()
    {
        _draft.Save();
        Apply();
        Refresh();
    }


    private void AddLobbySettings(CrabCategory category)
    {
        CrabScroll type = category.AddScroll("Lobby type", ["Code only", "Friends", "Public"], 0);
        type.Changed += value => Edit(config => config.type.Value = value);
        OnRefresh(() => type.Value = _draft.type.Value);

        AddToggle(category, "Voice chat", null, config => config.voiceChatEnabled);
        AddPlayersSlider(category, "Max players", null, config => config.maxPlayers, LobbyConfig.FewestMaxPlayers);
    }

    private void AddModesAndMaps(CrabCategory category)
    {
        string[] modes = [.. GameModeManager.Instance.allGameModes.Where(LobbyGameSettings.CanBePlayed).Select(mode => mode.modeName)];
        FollowEnabled(category.AddCheckboxes(modes, []), modes, config => config.enabledGameModes);

        string[] maps = [.. MapManager.Instance.maps.Select(map => map.mapName)];
        FollowEnabled(AddMapPictures(category), maps, config => config.enabledMaps);
    }

    private void FollowEnabled(CrabGrid grid, string[] names, Func<LobbyConfig, ConfigEntry<string[]>> findOption)
    {
        grid.Changed += () => Edit(config =>
        {
            IReadOnlyCollection<int> selected = grid.Selected;
            if (selected.Count != 0)
                findOption(config).Value = LobbyGameSettings.ListEnabled(names, index => selected.Contains(index));
        });
        OnRefresh(() =>
        {
            string[] enabledNames = findOption(_draft).Value;
            grid.Selected = [.. Enumerable.Range(0, names.Length).Where(index => LobbyGameSettings.IsEnabled(names[index], enabledNames))];
        });
    }
}