/// <summary>Parses slash-command names and preserves the original space-split argument array.</summary>
public static class ChatCommandParser
{
    public static ParsedChatCommand Parse(string input)
    {
        string commandText = input.Remove(0, 1);
        string[] arguments = commandText.Split(" ");
        ChatCommandKind kind;

        switch (arguments[0].ToLower())
        {
            case "test": kind = ChatCommandKind.Test; break;
            case "sun": kind = ChatCommandKind.Sun; break;
            case "summon": kind = ChatCommandKind.Summon; break;
            case "time": kind = ChatCommandKind.Time; break;
            case "cd": kind = ChatCommandKind.Cooldown; break;
            case "weather": kind = ChatCommandKind.Weather; break;
            case "fill": kind = ChatCommandKind.Fill; break;
            case "msg": kind = ChatCommandKind.Message; break;
            case "kick": kind = ChatCommandKind.Kick; break;
            case "kill": kind = ChatCommandKind.Kill; break;
            case "gamerule": kind = ChatCommandKind.GameRule; break;
            case "win": kind = ChatCommandKind.Win; break;
            case "card": kind = ChatCommandKind.Card; break;
            case "open": kind = ChatCommandKind.Open; break;
            case "money": kind = ChatCommandKind.Money; break;
            case "unlock": kind = ChatCommandKind.Unlock; break;
            case "create": kind = ChatCommandKind.Create; break;
            default: kind = ChatCommandKind.Unknown; break;
        }

        return new ParsedChatCommand(kind, arguments);
    }
}

public enum ChatCommandKind
{
    Unknown,
    Test,
    Sun,
    Summon,
    Time,
    Cooldown,
    Weather,
    Fill,
    Message,
    Kick,
    Kill,
    GameRule,
    Win,
    Card,
    Open,
    Money,
    Unlock,
    Create
}

public struct ParsedChatCommand
{
    public ChatCommandKind Kind { get; }
    public string[] Arguments { get; }

    public ParsedChatCommand(ChatCommandKind kind, string[] arguments)
    {
        Kind = kind;
        Arguments = arguments;
    }
}
