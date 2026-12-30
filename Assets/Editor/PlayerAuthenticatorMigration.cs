using System;
using System.Collections.Generic;
using System.Reflection;
using SocketSave;
using UnityEngine;

public static class PlayerAuthenticatorMigration
{
    public static void ValidateCurrentProject()
    {
        string serverPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkServer.cs"));
        string ingressPath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(serverPath), "OnlineNetworkServer.Ingress.cs");
        string ingress = System.IO.File.ReadAllText(ingressPath);
        string servicePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(serverPath), "PlayerAuthenticator.cs");
        string serviceSource = System.IO.File.ReadAllText(servicePath);

        FieldInfo field = typeof(OnlineNetworkServer).GetField("playerAuthenticator", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(field != null && field.FieldType == typeof(PlayerAuthenticator),
            "OnlineNetworkServer must own one PlayerAuthenticator service.");
        MethodInfo policy = typeof(PlayerAuthenticator).GetMethod("TryValidate", BindingFlags.Instance | BindingFlags.Public);
        Require(policy != null && policy.ReturnType == typeof(bool), "PlayerAuthenticator.TryValidate must remain compiled and public.");
        MethodInfo adapter = typeof(OnlineNetworkServer).GetMethod("ValidatePlayer", BindingFlags.Instance | BindingFlags.NonPublic);
        Require(adapter != null && adapter.ReturnType == typeof(bool), "OnlineNetworkServer must retain its private ValidatePlayer adapter.");
        Require(ingress.Contains("playerAuthenticator.TryValidate(") && ingress.Contains("HasValidReconnectToken") &&
                ingress.Contains("SendFailConnectMsg(failureMessage, clientId)"),
            "The server adapter must delegate policy and keep failure delivery on the original server component.");
        Require(!serviceSource.Contains("UnityEngine") && !serviceSource.Contains("MonoBehaviour") &&
                !serviceSource.Contains("GameManager.Instance") && !serviceSource.Contains("LVManager"),
            "PlayerAuthenticator must remain a pure policy service without Unity singleton dependencies.");

        PlayerAuthenticator authenticator = new PlayerAuthenticator();
        string error;
        Require(!Run(authenticator, null, false, null, "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), null, null, null, null, out error) &&
                error == "Informaci\u00f3n del jugador no v\u00e1lida.",
            "Null player info must be rejected before GameManager availability is checked.");
        PlayerInfo valid = CreateInfo("Guest");
        Require(!Run(authenticator, valid, false, null, "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), null, null, null, null, out error) &&
                error == "GameManager no est\u00e1 disponible.", "Missing GameManager must reject the join.");

        Require(!Run(authenticator, CreateInfo("Guest", "other"), true, "0.7", "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), null, null, null, null, out error) &&
                error.Contains("Diferente a la versi\u00f3n"), "Game version mismatch must reject the join.");
        Require(!Run(authenticator, CreateInfo("Guest", "0.7", OnlineAuthProtocol.CurrentVersion + 1), true, "0.7", "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), null, null, null, null, out error) &&
                error == "Protocolo de autenticaci\u00f3n no compatible con este servidor.", "Future auth protocol versions must be rejected.");
        Require(!Run(authenticator, CreateInfo("bad\nname"), true, "0.7", "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), null, null, null, null, out error) &&
                error == "El nombre del jugador no es v\u00e1lido.", "Control characters in player names must be rejected.");
        Require(!Run(authenticator, CreateInfo(""), true, "0.7", "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), null, null, null, null, out error),
            "Blank player names must be rejected.");

        PlayerInfo duplicate = CreateInfo("Guest");
        Require(!Run(authenticator, valid, true, "0.7", "", duplicate, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), null, null, null, null, out error),
            "Host identity collision must be rejected.");
        Require(!Run(authenticator, valid, true, "0.7", "", null, new List<PlayerInfo> { duplicate }, new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), null, null, null, null, out error),
            "Existing player identity collision must be rejected.");
        Require(!Run(authenticator, valid, true, "0.7", "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo> { { 99, duplicate } }, new List<PlayerInfo>(), null, null, null, null, out error),
            "Another client using the same identity must be rejected.");
        Require(Run(authenticator, valid, true, "0.7", "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo> { { 7, duplicate } }, new List<PlayerInfo>(), () => false, () => true, () => false, null, out error),
            "The current client's own identity entry must not be treated as a collision.");

        List<PlayerInfo> reconnects = new List<PlayerInfo> { CreateInfo("Guest") };
        Require(Run(authenticator, valid, true, "0.7", "wrong", null, new List<PlayerInfo> { CreateInfo("A"), CreateInfo("B"), CreateInfo("C") },
                new Dictionary<ulong, PlayerInfo>(), reconnects, () => true, () => false, () => true, player => true, out error),
            "A valid reconnect token must pass before fresh-join password/capacity/game/save checks.");
        Require(!Run(authenticator, valid, true, "0.7", "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), reconnects, null, null, null, player => false, out error) &&
                error == "Token de reconexi\u00f3n inv\u00e1lido o vencido. Vuelve a unirte a la partida.",
            "A reconnect without a valid token must fail closed.");

        PlayerInfo passwordInfo = CreateInfo("Guest");
        passwordInfo.Password = " pass ";
        Require(Run(authenticator, passwordInfo, true, "0.7", " pass ", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), () => false, () => true, () => false, null, out error),
            "Trimmed matching passwords must remain accepted.");
        passwordInfo.Password = "password";
        Require(!Run(authenticator, passwordInfo, true, "0.7", "Password", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), null, null, null, null, out error) &&
                error == "Contrase\u00f1a incorrecta; no se pudo unir.", "Password comparison must remain ordinal and case-sensitive.");
        Require(!Run(authenticator, valid, true, "0.7", "", null, new List<PlayerInfo> { CreateInfo("A"), CreateInfo("B"), CreateInfo("C") }, new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), null, null, null, null, out error) &&
                error == "Server lleno; error al unirse.", "Fresh joins must preserve the three-player capacity guard.");
        Require(!Run(authenticator, valid, true, "0.7", "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), () => true, () => true, () => false, null, out error) &&
                error == "La partida ya ha comenzado; no se pudo unir.", "Fresh joins must be rejected after the game begins.");
        Require(!Run(authenticator, valid, true, "0.7", "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), () => false, () => false, () => false, null, out error) &&
                error == "No se pudo cargar la informaci\u00f3n del jugador.", "Fresh joins require a loaded local player save.");
        valid.CmdEnable = true;
        Require(!Run(authenticator, valid, true, "0.7", "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(), () => false, () => true, () => false, null, out error) &&
                error == "Has habilitado los comandos, pero el servidor no; no puedes unirte", "Command permission mismatch must preserve its original rejection.");
        valid.CmdEnable = false;

        List<string> evaluationOrder = new List<string>();
        Require(Run(authenticator, valid, true, "0.7", "", null, new List<PlayerInfo>(), new Dictionary<ulong, PlayerInfo>(), new List<PlayerInfo>(),
                () => { evaluationOrder.Add("game"); return false; },
                () => { evaluationOrder.Add("save"); return true; },
                () => { evaluationOrder.Add("commands"); return false; }, null, out error),
            "A valid fresh join should pass.");
        Require(evaluationOrder.Count == 3 && evaluationOrder[0] == "game" && evaluationOrder[1] == "save" && evaluationOrder[2] == "commands",
            "External game/save/command state must be evaluated lazily in the original validation order.");

        Debug.Log("[PlayerAuthenticatorMigration] PASS: compiled service preserves protocol, identity, reconnect, password, capacity, game-state, save and command checks.");
    }

    private static bool Run(
        PlayerAuthenticator authenticator, PlayerInfo info, bool gameManagerAvailable, string serverVersionCode, string hostPassword,
        PlayerInfo hostPlayer, IList<PlayerInfo> players, IDictionary<ulong, PlayerInfo> clients, IList<PlayerInfo> reconnects,
        Func<bool> inGame, Func<bool> saveAvailable, Func<bool> commandsEnabled, Func<PlayerInfo, bool> tokenValid, out string error)
    {
        return authenticator.TryValidate(info, 7, gameManagerAvailable, serverVersionCode, hostPassword, hostPlayer, players, clients, reconnects,
            inGame, saveAvailable, commandsEnabled, tokenValid, out error);
    }

    private static PlayerInfo CreateInfo(string name, string version = "0.7", int authVersion = OnlineAuthProtocol.CurrentVersion)
    {
        return new PlayerInfo { Name = name, VersionCode = version, AuthProtocolVersion = authVersion, CmdEnable = false };
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
