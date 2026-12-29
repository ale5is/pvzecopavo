using System;
using System.Reflection;
using UnityEngine;

public static class ClientMessageRouterMigration
{
    public static void ValidateCurrentProject()
    {
        Type router = typeof(ClientMessageRouter);
        if (!router.IsAbstract || !router.IsSealed || typeof(MonoBehaviour).IsAssignableFrom(router))
            throw new InvalidOperationException("ClientMessageRouter must remain a pure static service.");

        MethodInfo resolve = router.GetMethod("TryResolve", BindingFlags.Public | BindingFlags.Static);
        if (resolve == null || resolve.ReturnType != typeof(bool))
            throw new InvalidOperationException("ClientMessageRouter.TryResolve must remain a public static boolean resolver.");

        for (int value = 0; value <= byte.MaxValue; value++)
        {
            bool expected = value >= 0 && value <= 4;
            bool resolved = ClientMessageRouter.TryResolve((byte)value, out ClientMessageRoute route);
            if (resolved != expected)
                throw new InvalidOperationException("Client message category acceptance changed for byte " + value + ".");
            if (expected && (int)route != value)
                throw new InvalidOperationException("Client message category route changed for byte " + value + ".");
            if (!expected && route != default(ClientMessageRoute))
                throw new InvalidOperationException("Unknown client message categories must return a default route.");
        }

        string dispatchPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(
            Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode/OnlineNetworkClient.MessageDispatch.cs"));
        string dispatch = System.IO.File.ReadAllText(dispatchPath);
        if (!dispatch.Contains("ClientMessageRouter.TryResolve(type1, out ClientMessageRoute route)") ||
            !dispatch.Contains("case ClientMessageRoute.Connection:") ||
            !dispatch.Contains("case ClientMessageRoute.Gameplay:") ||
            !dispatch.Contains("case ClientMessageRoute.Spawn:") ||
            !dispatch.Contains("case ClientMessageRoute.World:") ||
            !dispatch.Contains("case ClientMessageRoute.Command:") ||
            !dispatch.Contains("ProcessConnection(type2, content)") ||
            !dispatch.Contains("ProcessGame(type2, content)") ||
            !dispatch.Contains("ProcessSpawn(type2, content)") ||
            !dispatch.Contains("ProcessWorld(type2, content)") ||
            !dispatch.Contains("ProcessCommand(type2, content)") ||
            !dispatch.Contains("Rejected malformed server message"))
            throw new InvalidOperationException("OnlineNetworkClient must preserve all five category handlers and its malformed-message exception boundary.");

        Debug.Log("[ClientMessageRouterMigration] PASS: all 256 category bytes checked; five wire routes and fail-closed unknown categories preserved.");
    }
}
