using BepInEx.Configuration;
using CrabDevKit.Utilities;
using LobbyPlus.Systems;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace LobbyPlus.Editor;

internal abstract class LobbyConfigEditor
{
    private const int LongestCycleTime = 600;
    private const int LongestCountdown = 300;
    private const int SecondsPerStep = 5;
    private const int LongestPhaseTime = 60;
    private const int HighestItemWeight = 20;
    private const int MessageLines = 4;
    private const float SecondsToConfirmDeleting = 5f;

    private static readonly Color _buttonColor = new(0.1f, 0.45f, 1f);


    private readonly List<Action> _refreshes = [];
    private bool _isRefreshing;
    private float _deletePressTime = float.NegativeInfinity;


    protected abstract LobbyConfig Config { get; }

    protected virtual bool CanDelete
        => LobbyConfigs.FindAll().Length > 1;


    protected abstract void Open(string name);

    protected abstract void Reload();

    protected virtual void Rename(string newName)
    {
        LobbyConfigs.Rename(Config.Name, newName);
    }

    protected virtual void ApplyEdit() { }


    protected void OnRefresh(Action refresh)
    {
        _refreshes.Add(refresh);
    }

    protected void Refresh()
    {
        _isRefreshing = true;
        try
        {
            foreach (Action refresh in _refreshes)
                refresh();
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    protected void Edit(Action<LobbyConfig> change)
    {
        if (_isRefreshing)
            return;

        change(Config);
        Config.LimitValues();
        ApplyEdit();
        Refresh();
    }


    protected void AddConfigDropdown(CrabCategory category, Place at = default)
    {
        CrabDropdown dropdown = category.AddDropdown("Lobby+ Config", LobbyConfigs.FindAll(), 0, hasApplyButton: true, at);
        dropdown.ApplyText = "Reload";
        dropdown.Opening += () => ShowConfigs(dropdown);
        dropdown.Changed += index => Open(dropdown.Options[index]);
        dropdown.Applied += _ => Reload();
        OnRefresh(() => ShowConfigs(dropdown));
    }

    protected void AddManaging(CrabCategory category)
    {
        CrabTextbox name = category.AddTextbox("Config name", string.Empty);
        name.Changed += newName =>
        {
            if (!_isRefreshing)
                TryRename(name, newName.Trim());
        };
        OnRefresh(() =>
        {
            name.Value = Config.Name;
            name.Setting.Description = null;
        });

        CrabSetting manage = category.CreateSetting("Manage");
        CrabButton create = manage.AddButton("New");
        create.Color = _buttonColor;
        create.Pressed += () => Open(LobbyConfigs.Create());

        CrabButton copy = manage.AddButton("Copy");
        copy.Color = _buttonColor;
        copy.Pressed += () => Open(LobbyConfigs.Copy(Config));

        CrabButton delete = manage.AddButton("Delete");
        delete.Pressed += () => ConfirmDeleting(delete);
        OnRefresh(() =>
        {
            _deletePressTime = float.NegativeInfinity;
            delete.Text = "Delete";
            delete.Button.interactable = CanDelete;
        });
    }

    protected void AddMessages(CrabCategory category)
    {
        AddMessageList(category, "MOTDs", "The lobby's names, one per line. The first is the server name.", config => config.motds);
        AddSlider(category, "MOTD cycle time", "0 keeps the first.", config => config.motdCycleTime, 0, LongestCycleTime, SecondsPerStep);
        AddMessageList(category, "Server messages", "Sent in a random order.", config => config.serverMessages);
        AddSlider(category, "Server message cycle time", "0 turns server messages off.", config => config.serverMessageCycleTime, 0, LongestCycleTime, SecondsPerStep);
        AddMessageList(category, "Death messages", "Use {PLAYER} for who died. Leave empty for none.", config => config.serverDeathMessages);
        AddMessageList(category, "Kill messages", "Use {PLAYER} for who died and {KILLER} for who killed them. Leave empty for none.", config => config.serverKillMessages);
        AddMessageList(category, "Win messages", "Use {PLAYER} for the winner. Leave empty for none.", config => config.serverWinMessages);
    }

    protected void AddAutoStart(CrabCategory category)
    {
        AddPlayersSlider(category, "Countdown players", "How many start the countdown. 0 turns it off.", config => config.autoStartCountdownMinPlayers, 0);
        AddSlider(category, "Countdown length", null, config => config.autoStartCountdownTime, LobbyConfig.ShortestCountdown, LongestCountdown, SecondsPerStep);
        AddPlayersSlider(category, "Instant start players", "How many start the game right away. 0 turns it off. Also skips the waiting room between games.", config => config.autoStartMinPlayers, 0);
    }

    protected void AddRounds(CrabCategory category)
    {
        AddSlider(category, "Freeze time", null, config => config.freezePhaseTime, LobbyConfig.ShortestFreezePhase, LongestPhaseTime);
        AddSlider(category, "Round over time", null, config => config.roundOverPhaseTime, LobbyConfig.ShortestOverPhase, LongestPhaseTime);
        AddSlider(category, "Game over time", null, config => config.gameOverPhaseTime, LobbyConfig.ShortestOverPhase, LongestPhaseTime);
        AddSlider(category, "Win screen time", "0 skips it.", config => config.winScreenTime, 0, LongestPhaseTime);
        AddToggle(category, "Only one round", "Returns to the lobby after a single round.", config => config.onlyOneRound);
    }

    protected void AddWinnerItems(CrabCategory category)
    {
        AddToggle(category, "Winner item spam", "Drops items on the winner until they leave the map.", config => config.winnerItemSpam);

        CrabButton expand = category.AddButton("Dropped items", "Show");
        expand.Color = _buttonColor;
        expand.Setting.Description = "Items with a higher number drop more often. 0 never drops.";

        CrabSlider[] weights = [.. Items.FindNames().Select((name, itemId) => AddItemWeight(category, name, itemId))];
        expand.Pressed += () =>
        {
            bool isExpanded = !weights[0].Setting.IsVisible;
            foreach (CrabSlider weight in weights)
                weight.Setting.IsVisible = isExpanded;

            if (isExpanded)
                expand.Text = "Hide";
            else
                expand.Text = "Show";
        };
    }

    protected void AddLobbyMap(CrabCategory category)
    {
        Map[] maps = MapManager.Instance.maps;
        CrabButton expand = category.AddButton("Lobby map", string.Empty);
        expand.Color = _buttonColor;
        expand.Setting.Description = "On any other map than Dorm, players can only ready up with the !ready command.";

        CrabGrid grid = AddMapPictures(category);
        grid.SelectsOne = true;
        grid.Setting.IsVisible = false;
        grid.Changed += () => Edit(config =>
        {
            config.lobbyMap.Value = maps[grid.Selected.First()].mapName;
            grid.Setting.IsVisible = false;
        });

        expand.Pressed += () => grid.Setting.IsVisible = !grid.Setting.IsVisible;
        OnRefresh(() =>
        {
            Map map = LobbyGameSettings.FindLobbyMap(Config.lobbyMap.Value);
            expand.Text = map.mapName;
            grid.Selected = [map.id];
        });
    }


    protected static CrabGrid AddMapPictures(CrabCategory category)
    {
        Map[] maps = MapManager.Instance.maps;
        return category.AddPictures([.. maps.Select(map => map.mapName.Replace("Small", "(S)"))], [.. maps.Select<Map, Texture>(map => map.mapThumbnail)], []);
    }

    protected CrabSlider AddSlider(CrabCategory category, string label, string description, Func<LobbyConfig, ConfigEntry<int>> findOption, int lowest, int highest, int step = 1, string unit = " s")
    {
        CrabSlider slider = category.AddSlider(label, lowest, lowest, highest, step: step, unit: unit);
        slider.Setting.Description = description;
        slider.Changed += value => Edit(config => findOption(config).Value = (int)value);
        OnRefresh(() => slider.Value = findOption(Config).Value);
        return slider;
    }

    /// <summary>Goes up to MaxPlayersSlider, which can change while the menu exists.</summary>
    protected void AddPlayersSlider(CrabCategory category, string label, string description, Func<LobbyConfig, ConfigEntry<int>> findOption, int minimum)
    {
        CrabSlider slider = category.AddSlider(label, minimum, minimum, LobbyPlus.MaxPlayersSlider.Value);
        slider.Setting.Description = description;
        slider.Changed += value => Edit(config => findOption(config).Value = (int)value);
        OnRefresh(() =>
        {
            slider.Slider.maxValue = LobbyPlus.MaxPlayersSlider.Value;
            slider.Value = findOption(Config).Value;
        });
    }

    protected CrabToggle AddToggle(CrabCategory category, string label, string description, Func<LobbyConfig, ConfigEntry<bool>> findOption)
    {
        CrabToggle toggle = category.AddToggle(label, false);
        toggle.Setting.Description = description;
        toggle.Changed += value => Edit(config => findOption(config).Value = value);
        OnRefresh(() => toggle.Value = findOption(Config).Value);
        return toggle;
    }

    private void AddMessageList(CrabCategory category, string label, string description, Func<LobbyConfig, ConfigEntry<string[]>> findOption)
    {
        CrabTextbox textbox = category.AddTextbox(label, string.Empty, "One per line", MessageLines);
        textbox.Setting.Description = description;
        textbox.Changed += text => Edit(config => findOption(config).Value = ConfigLists.ReadLines(text));
        OnRefresh(() => textbox.Value = ConfigLists.WriteLines(findOption(Config).Value));
    }

    private CrabSlider AddItemWeight(CrabCategory category, string name, int itemId)
    {
        CrabSlider slider = category.AddSlider(name, 0f, 0f, HighestItemWeight);
        slider.Setting.IsVisible = false;
        slider.Changed += value => Edit(config => config.winnerItemSpamItems.Value =
            [.. Items.ExpandEveryItem(config.winnerItemSpamItems.Value).Where(item => Items.FindId(item) != itemId).Concat(Enumerable.Repeat(name, (int)value)).OrderBy(Items.FindId)]);
        OnRefresh(() =>
        {
            string[] items = Items.ExpandEveryItem(Config.winnerItemSpamItems.Value);
            int count = items.Count(item => Items.FindId(item) == itemId);
            slider.Value = count;
            slider.Setting.Tooltip = DescribeOdds(count, items.Length);
        });
        return slider;
    }

    private static string DescribeOdds(int count, int total)
    {
        if (count == 0)
            return "Never drops";

        return $"{100f * count / total:0.#}% of drops";
    }


    private void ShowConfigs(CrabDropdown dropdown)
    {
        string[] configs = LobbyConfigs.FindAll();
        dropdown.SetOptions(configs, Array.FindIndex(configs, config => config.Equals(Config.Name, StringComparison.OrdinalIgnoreCase)));
    }

    private void TryRename(CrabTextbox textbox, string newName)
    {
        if (newName == Config.Name)
        {
            Refresh();
            return;
        }

        string problem = LobbyConfigs.FindProblemWithName(newName, Config.Name);
        if (problem != null)
        {
            textbox.Setting.Description = problem;
            return;
        }

        try
        {
            Rename(newName);
            Refresh();
        }
        catch (IOException exception)
        {
            textbox.Setting.Description = exception.Message;
        }
    }

    private void ConfirmDeleting(CrabButton button)
    {
        if (Time.unscaledTime - _deletePressTime > SecondsToConfirmDeleting)
        {
            _deletePressTime = Time.unscaledTime;
            button.Text = "Sure?";
            return;
        }

        string name = Config.Name;
        LobbyConfigs.Delete(name);
        Open(LobbyConfigs.FindOther(name));
    }
}