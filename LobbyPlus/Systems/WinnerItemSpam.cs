using BepInEx.IL2CPP.Utils.Collections;
using System.Collections;
using UnityEngine;

namespace LobbyPlus.Systems;

internal static class WinnerItemSpam
{
    internal static void Start(ulong clientId)
    {
        if (LobbyPlus.LobbyConfig.winnerItemSpamItems.Value.Length != 0 && LobbyPlus.LobbyConfig.winnerItemSpam.Value)
            GameManager.Instance.StartCoroutine(DropItems(clientId).WrapToIl2Cpp());
    }

    private static IEnumerator DropItems(ulong clientId)
    {
        System.Random random = new();
        while (true)
        {
            if (!GameManager.Instance.activePlayers.ContainsKey(clientId) || GameManager.Instance.activePlayers[clientId].dead)
                yield break;

            string[] items = Items.ExpandEveryItem(LobbyPlus.LobbyConfig.winnerItemSpamItems.Value);
            if (items.Length == 0)
                yield break;

            int itemId = Items.FindId(items[random.Next(items.Length)]);
            if (itemId >= 0)
                ServerSend.DropItem(clientId, itemId, SharedObjectManager.Instance.GetNextId(), int.MaxValue);
            yield return new WaitForEndOfFrame();
        }
    }
}