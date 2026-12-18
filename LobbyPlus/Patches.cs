using HarmonyLib;
using LobbyPlus.Editor;
using LobbyPlus.Systems;
using UnityEngine;
using static LobbyPlus.LobbyPlus;

namespace LobbyPlus;

internal static class Patches
{
    // Init some systems
    [HarmonyPatch(typeof(LobbyManager), nameof(LobbyManager.StartLobby))]
    [HarmonyPatch(typeof(LobbyManager), nameof(LobbyManager.StartPracticeLobby))]
    [HarmonyPostfix]
    internal static void PostLobbyManagerStartLobby()
    {
        AutoStart.timer = float.MaxValue;
        MessageOfTheDay.Start();
        ServerMessages.Start();
    }

    [HarmonyPatch(typeof(LobbyManager), nameof(LobbyManager.CloseLobby))]
    [HarmonyPostfix]
    internal static void PostLobbyManagerCloseLobby()
    {
        MessageOfTheDay.Stop();
        ServerMessages.Stop();
    }

    // Correct waiting room ready players ui
    [HarmonyPatch(typeof(StatusUI), nameof(StatusUI.Awake))]
    [HarmonyPostfix]
    internal static void PostStatusUIAwake()
    {
        StatusUI.Instance.playerCount.rectTransform.anchorMax = Vector2.one;
        StatusUI.Instance.countdown.rectTransform.anchorMax = Vector2.one;
    }


    [HarmonyPatch(typeof(LobbySettings), nameof(LobbySettings.Start))]
    [HarmonyPostfix]
    internal static void PostMenuUiCreateLobbySettingsStart(LobbySettings __instance)
    {
        LobbyGameSettings.lobbySettings = __instance;
        Instance.LoadConfig(LobbyPlus.LobbyConfig.Name);
    }
    [HarmonyPatch(typeof(Deobf_MenuUiCreateLobbyGameModesAndMaps), nameof(Deobf_MenuUiCreateLobbyGameModesAndMaps.Start))]
    [HarmonyPostfix]
    internal static void PostMenuUiCreateLobbyGameModesAndMapsStart(Deobf_MenuUiCreateLobbyGameModesAndMaps __instance)
    {
        LobbyGameSettings.lobbyGameModesAndMaps = __instance;
        LobbyCreationEditor.FollowTiles(__instance);
    }

    [HarmonyPatch(typeof(PlayerInput), nameof(PlayerInput.Update))]
    [HarmonyPostfix]
    internal static void PostPlayerInputUpdate()
    {
        InGameEditor.ReadKey();
    }


    // Update Lobby+ settings
    [HarmonyPatch(typeof(LobbyManager), nameof(LobbyManager.Awake))]
    [HarmonyPatch(typeof(LobbyManager), nameof(LobbyManager.NewLobbySettings))]
    [HarmonyPostfix]
    internal static void PostLobbyManagerInitLobbySettings(LobbyManager __instance)
    {
        if (__instance == LobbyManager.Instance)
            LobbyGameSettings.UpdateSettings();
    }
    [HarmonyPatch(typeof(GameModeManager), nameof(GameModeManager.Awake))]
    [HarmonyPostfix]
    internal static void PostGameModeManagerAwake(GameModeManager __instance)
    {
        if (__instance == GameModeManager.Instance)
            LobbyGameSettings.UpdateGameModeSettings();
    }
    [HarmonyPatch(typeof(MapManager), nameof(MapManager.Awake))]
    [HarmonyPostfix]
    internal static void PostMapManagerAwake(MapManager __instance)
    {
        if (__instance == MapManager.Instance)
            LobbyGameSettings.UpdateMapSettings();
    }


    // Death/kill messages
    [HarmonyPatch(typeof(ServerSend), nameof(ServerSend.LoadMap), [typeof(int), typeof(int)])]
    [HarmonyPostfix]
    internal static void PostServerSendLoadMap()
        => ServerMessages.lastAttackers.Clear();

    [HarmonyPatch(typeof(ServerSend), nameof(ServerSend.PunchPlayer))]
    [HarmonyPostfix]
    internal static void PostServerSendPunchPlayer(ulong param_0, ulong param_1)
    {
        if (SteamManager.Instance.IsLobbyOwner() && param_1 > 1 && param_0 != param_1)
            ServerMessages.lastAttackers[param_1] = param_0;
    }

    [HarmonyPatch(typeof(ServerSend), nameof(ServerSend.PlayerDamage))]
    [HarmonyPostfix]
    internal static void PostServerSendPlayerDamage(ulong param_0, ulong param_1)
    {
        if (SteamManager.Instance.IsLobbyOwner() && param_1 > 1 && param_0 != param_1)
            ServerMessages.lastAttackers[param_1] = param_0;
    }

    [HarmonyPatch(typeof(ServerSend), nameof(ServerSend.PlayerDied))]
    [HarmonyPrefix]
    internal static void PreServerSendPlayerDied(ulong param_0, ulong param_1)
    {
        if (!SteamManager.Instance.IsLobbyOwner() || !GameManager.Instance.activePlayers.ContainsKey(param_0) || GameManager.Instance.activePlayers[param_0].dead)
            return;

        if (param_1 > 1 && param_0 != param_1)
            ServerMessages.lastAttackers[param_0] = param_1;

        if (ServerMessages.lastAttackers.TryGetValue(param_0, out ulong killerClientId))
            ServerMessages.SendKillMessage(param_0, killerClientId);
        else
            ServerMessages.SendDeathMessage(param_0);

        ServerMessages.lastAttackers.Remove(param_0);
    }


    // Winner detection
    [HarmonyPatch(typeof(ServerSend), nameof(ServerSend.GameOver))]
    [HarmonyPostfix]
    internal static void PostServerSendGameOver(ulong param_0)
    {
        if (!SteamManager.Instance.IsLobbyOwner() || param_0 == 0)
            return;

        ServerMessages.SendWinMessage(param_0);
        WinnerItemSpam.Start(param_0);
    }


    // Autostart
    [HarmonyPatch(typeof(GameModeWaiting), nameof(GameModeWaiting.Update))]
    [HarmonyPostfix]
    internal static void PostGameModeWaitingUpdate()
    {
        if (SteamManager.Instance.IsLobbyOwner() && !LobbyManager.Instance.started)
            AutoStart.Update();
    }

    [HarmonyPatch(typeof(GameLoop), nameof(GameLoop.RestartLobby))]
    [HarmonyPrefix]
    internal static bool PreGameLoopRestartLobby()
    {
        if (SteamManager.Instance.IsLobbyOwner() && LobbyPlus.LobbyConfig.autoStartMinPlayers.Value != 0 && LobbyManager.steamIdToUID.Count >= LobbyPlus.LobbyConfig.autoStartMinPlayers.Value)
        {
            AutoStart.skippingLobby = true;
            GameLoop.Instance.StartGames();
            AutoStart.skippingLobby = false;
            return false;
        }
        return true;
    }

    [HarmonyPatch(typeof(GameLoop), nameof(GameLoop.Method_Private_Void_0))]
    [HarmonyPrefix]
    internal static bool PreGameLoopEliminatePlayersThatAreParticipatingButNotLoaded()
        => !AutoStart.skippingLobby;

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.GetPlayersAlive))]
    [HarmonyPrefix]
    internal static bool PreGameManagerGetPlayersAlive(ref int __result)
    {
        if (!AutoStart.skippingLobby)
            return true;

        __result = LobbyManager.steamIdToUID.Count;
        return false;
    }



    // Win screen time patchews
    [HarmonyPatch(typeof(ServerSend), nameof(ServerSend.SendWinner))]
    [HarmonyPrefix]
    internal static void PreServerSendSendWinner()
    {
        if (LobbyPlus.LobbyConfig.winScreenTime.Value == 0)
            GameLoop.Instance.Invoke(nameof(GameLoop.RestartLobby), 0.25f);
    }

    [HarmonyPatch(typeof(WinManager), nameof(WinManager.Start))]
    [HarmonyPostfix]
    internal static void PostWinManagerStart(WinManager __instance)
    {
        if (SteamManager.Instance.IsLobbyOwner())
        {
            __instance.CancelInvoke(nameof(WinManager.Continue));
            __instance.Invoke(nameof(WinManager.Continue), LobbyPlus.LobbyConfig.winScreenTime.Value);
        }
    }



    // Only one round patches
    [HarmonyPatch(typeof(GameLoop), nameof(GameLoop.StartGames))]
    [HarmonyPrefix]
    internal static void PreGameLoopStartGames()
    {
        AutoStart.timer = float.MaxValue;
        LobbyGameSettings.shouldPlayRound = true;
    }

    [HarmonyPatch(typeof(GameLoop), nameof(GameLoop.NextGame))]
    [HarmonyPrefix]
    internal static bool PreGameLoopNextGame()
    {
        if (LobbyGameSettings.shouldPlayRound)
            return true;

        LobbyGameSettings.shouldPlayRound = true;
        GameLoop.Instance.RestartLobby();
        return false;
    }

    [HarmonyPatch(typeof(GameLoop), nameof(GameLoop.StartGames))]
    [HarmonyPostfix]
    internal static void PostGameLoopStartGames()
    {
        if (LobbyPlus.LobbyConfig.onlyOneRound.Value)
            LobbyGameSettings.shouldPlayRound = false;
    }



    // Make obstacles actually function in the lobby
    private static bool _isWaiting = false;
    [HarmonyPatch(typeof(ServerClock), nameof(ServerClock.Update))]
    [HarmonyPrefix]
    internal static void PreServerClockUpdate()
    {
        if (LobbyManager.Instance.gameMode.type == GameModeData_GameModeType.Waiting)
        {
            LobbyManager.Instance.gameMode.type = GameModeData_GameModeType.Practice;
            _isWaiting = true;
        }
    }
    [HarmonyPatch(typeof(ServerClock), nameof(ServerClock.Update))]
    [HarmonyPostfix]
    internal static void PostServerClockUpdate()
    {
        if (_isWaiting)
        {
            LobbyManager.Instance.gameMode.type = GameModeData_GameModeType.Waiting;
            _isWaiting = false;
        }
    }

    [HarmonyPatch(typeof(BouncePlayer), nameof(BouncePlayer.OnCollisionEnter))]
    [HarmonyPrefix]
    internal static void PreBouncePlayerOnCollisionEnter()
    {
        if (LobbyManager.Instance.gameMode.type == GameModeData_GameModeType.Waiting)
        {
            LobbyManager.Instance.gameMode.type = GameModeData_GameModeType.Practice;
            _isWaiting = true;
        }
    }
    [HarmonyPatch(typeof(BouncePlayer), nameof(BouncePlayer.OnCollisionEnter))]
    [HarmonyPostfix]
    internal static void PostBouncePlayerOnCollisionEnter()
    {
        if (_isWaiting)
        {
            LobbyManager.Instance.gameMode.type = GameModeData_GameModeType.Waiting;
            _isWaiting = false;
        }
    }

    [HarmonyPatch(typeof(RotationObject), nameof(RotationObject.FixedUpdate))]
    [HarmonyPrefix]
    internal static void PreRotationObjectFixedUpdate()
    {
        if (LobbyManager.Instance.gameMode.type == GameModeData_GameModeType.Waiting)
        {
            LobbyManager.Instance.gameMode.type = GameModeData_GameModeType.Practice;
            _isWaiting = true;
        }
    }
    [HarmonyPatch(typeof(RotationObject), nameof(RotationObject.FixedUpdate))]
    [HarmonyPostfix]
    internal static void PostRotationObjectFixedUpdate()
    {
        if (_isWaiting)
        {
            LobbyManager.Instance.gameMode.type = GameModeData_GameModeType.Waiting;
            _isWaiting = false;
        }
    }



    // Spawn dead bodies in practice, and don't mute players that die in the waiting room
    private static bool _callingPlayerDied = false;
    private static bool _wasPractice = false;
    private static bool _wasWaitingRoom = false;
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.PlayerDied))]
    [HarmonyPrefix]
    internal static void PreGameManagerPlayerDied()
    {
        _callingPlayerDied = true;
        if (LobbyManager.Instance.gameMode.type == GameModeData_GameModeType.Practice)
        {
            LobbyManager.Instance.gameMode.type = GameModeData_GameModeType.Waiting;
            _wasPractice = true;
        }
    }
    [HarmonyPatch(typeof(GameLoop), nameof(GameLoop.CheckGameOver))]
    [HarmonyPrefix]
    internal static void PreGameLoopCheckGameOver()
    {
        if (_callingPlayerDied && _wasPractice)
        {
            LobbyManager.Instance.gameMode.type = GameModeData_GameModeType.Practice;
            _wasPractice = false;
        }
    }
    [HarmonyPatch(typeof(GameLoop), nameof(GameLoop.CheckGameOver))]
    [HarmonyPostfix]
    internal static void PostGameLoopCheckGameOver()
    {
        if (_callingPlayerDied && LobbyManager.Instance.gameMode.type == GameModeData_GameModeType.Waiting)
        {
            LobbyManager.Instance.gameMode.type = GameModeData_GameModeType.Practice;
            _wasWaitingRoom = true;
        }
    }
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.PlayerDied))]
    [HarmonyPostfix]
    internal static void PostGameManagerPlayerDied()
    {
        if (_callingPlayerDied && _wasWaitingRoom)
        {
            LobbyManager.Instance.gameMode.type = GameModeData_GameModeType.Waiting;
            _wasWaitingRoom = false;
        }
        _callingPlayerDied = false;
    }
}