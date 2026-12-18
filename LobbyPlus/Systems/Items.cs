using System;
using System.Linq;

namespace LobbyPlus.Systems;

internal static class Items
{
    private const string EveryItem = "*";


    /// <summary>In the order of their ids. Mods can rename the loaded items, so configs always use these.</summary>
    internal static readonly string[] vanillaNames = [
        "Rifle",
        "Pistol",
        "Revolver",
        "Double Barrel",
        "Bat",
        "Bomb",
        "Katana",
        "Knife",
        "Pipe",
        "Snowball",
        "Stick",
        "Milk",
        "Pizza Steve",
        "Grenade"
    ];


    /// <summary>In the order of their ids. Only includes items added by other mods once a map has loaded.</summary>
    internal static string[] FindNames()
        => [.. vanillaNames, .. FindLoadedNames().Skip(vanillaNames.Length)];

    /// <summary>Returns -1 if there's no such item.</summary>
    internal static int FindId(string name)
    {
        int vanillaId = Array.FindIndex(vanillaNames, vanillaName => LobbyGameSettings.IsSameName(vanillaName, name));
        if (vanillaId >= 0)
            return vanillaId;

        return Array.FindIndex(FindLoadedNames(), loadedName => LobbyGameSettings.IsSameName(loadedName, name));
    }

    internal static string[] ExpandEveryItem(string[] items)
    {
        string[] names = FindNames();
        return [.. items.SelectMany(item => item == EveryItem ? names : [item])];
    }

    internal static string ReplaceVanillaId(string item)
    {
        if (int.TryParse(item, out int itemId) && itemId >= 0 && itemId < vanillaNames.Length)
            return vanillaNames[itemId];

        return item;
    }


    private static string[] FindLoadedNames()
    {
        if (ItemManager.idToItem == null)
            return [];

        ItemData[] items = [.. ItemManager.idToItem.Values];
        return [.. items.Select(item => item.itemName)];
    }
}