using BepInEx.IL2CPP.Utils.Collections;
using SteamworksNative;
using System.Collections;
using UnityEngine;
using static LobbyPlus.LobbyPlus;

namespace LobbyPlus.Systems;

internal static class MessageOfTheDay
{
    private static RandomEndlessQueue<string> _motds;
    private static Coroutine _loop;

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
        if (LobbyPlus.LobbyConfig.motdCycleTime.Value == 0)
            SteamMatchmaking.SetLobbyData(SteamManager.Instance.currentLobby, "LobbyName", LobbyPlus.LobbyConfig.motds.Value[0]);
    }

    internal static void Start()
    {
        if (LobbyPlus.LobbyConfig.motdCycleTime.Value == 0)
            return;

        _motds = new(LobbyPlus.LobbyConfig.motds.Value);
        _loop = LobbyManager.Instance.StartCoroutine(Loop().WrapToIl2Cpp());
    }

    internal static IEnumerator Loop()
    {
        while (true)
        {
            SteamMatchmaking.SetLobbyData(SteamManager.Instance.currentLobby, "LobbyName", _motds.Dequeue());
            yield return new WaitForSeconds(LobbyPlus.LobbyConfig.motdCycleTime.Value);
        }
    }

    internal static void Stop()
    {
        if (_loop != null)
        {
            LobbyManager.Instance.StopCoroutine(_loop);
            _loop = null;
        }
        _motds = null;
    }
}