/// <summary>Pure mapping from the stable server wire category byte to client dispatch routes.</summary>
public enum ClientMessageRoute : byte
{
    Connection = 0,
    Gameplay = 1,
    Spawn = 2,
    World = 3,
    Command = 4
}

/// <summary>Resolves server message categories without depending on Unity or transport state.</summary>
public static class ClientMessageRouter
{
    public static bool TryResolve(byte messageType, out ClientMessageRoute route)
    {
        switch (messageType)
        {
            case 0:
                route = ClientMessageRoute.Connection;
                return true;
            case 1:
                route = ClientMessageRoute.Gameplay;
                return true;
            case 2:
                route = ClientMessageRoute.Spawn;
                return true;
            case 3:
                route = ClientMessageRoute.World;
                return true;
            case 4:
                route = ClientMessageRoute.Command;
                return true;
            default:
                route = default(ClientMessageRoute);
                return false;
        }
    }
}
