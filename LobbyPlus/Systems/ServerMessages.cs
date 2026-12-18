using BepInEx.IL2CPP.Utils.Collections;
using CrabDevKit.Utilities;
using SteamworksNative;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static LobbyPlus.LobbyPlus;

namespace LobbyPlus.Systems;

internal static class ServerMessages
{
    private static RandomEndlessQueue<string> _serverMessages;
    private static Coroutine _loop;
    private static RandomEndlessQueue<string> _serverDeathMessages;
    private static RandomEndlessQueue<string> _serverKillMessages;
    private static RandomEndlessQueue<string> _serverWinMessages;

    internal static Dictionary<ulong, ulong> lastAttackers = [];

    internal static void Init()
    {
        onLobbyConfigLoaded += LobbyConfigLoaded;
    }

    internal static void LobbyConfigLoaded()
    {
        if (SteamManager.Instance.currentLobby.m_SteamID == 0UL || !SteamManager.Instance.IsLobbyOwner())
            return;

        Stop();
        Start();
    }

    internal static void Start()
    {
        if (LobbyPlus.LobbyConfig.serverMessageCycleTime.Value != 0)
        {
            _serverMessages = new(LobbyPlus.LobbyConfig.serverMessages.Value);
            _loop = LobbyManager.Instance.StartCoroutine(Loop().WrapToIl2Cpp());
        }
        _serverDeathMessages = new(LobbyPlus.LobbyConfig.serverDeathMessages.Value);
        _serverKillMessages = new(LobbyPlus.LobbyConfig.serverKillMessages.Value);
        _serverWinMessages = new(LobbyPlus.LobbyConfig.serverWinMessages.Value);
    }

    internal static IEnumerator Loop()
    {
        while (true)
        {
            yield return new WaitForSeconds(LobbyPlus.LobbyConfig.serverMessageCycleTime.Value);
            ChatUtil.SendMessage(_serverMessages.Dequeue());
        }
    }

    internal static void SendDeathMessage(ulong clientId)
    {
        if (LobbyPlus.LobbyConfig.serverDeathMessages.Value.Length != 0)
            ChatUtil.SendMessage(_serverDeathMessages.Dequeue().Replace("{PLAYER}", SteamFriends.GetFriendPersonaName(new(clientId))));
    }

    internal static void SendKillMessage(ulong clientId, ulong killerClientId)
    {
        if (LobbyPlus.LobbyConfig.serverKillMessages.Value.Length != 0)
            ChatUtil.SendMessage(_serverKillMessages.Dequeue().Replace("{KILLER}", SteamFriends.GetFriendPersonaName(new(killerClientId))).Replace("{PLAYER}", SteamFriends.GetFriendPersonaName(new(clientId))));
    }

    internal static void SendWinMessage(ulong clientId)
    {
        if (LobbyPlus.LobbyConfig.serverWinMessages.Value.Length != 0)
            ChatUtil.SendMessage(_serverWinMessages.Dequeue().Replace("{PLAYER}", SteamFriends.GetFriendPersonaName(new(clientId))));
    }

    internal static void Stop()
    {
        if (_loop != null)
        {
            LobbyManager.Instance.StopCoroutine(_loop);
            _loop = null;
        }

        _serverMessages = null;
        _serverDeathMessages = null;
        _serverKillMessages = null;
        _serverWinMessages = null;
    }
}