using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

public static class ChatInputCommandPartialsMigration
{
    private static readonly string[] GameplayMethods =
    {
        "TestCommand", "CreateCmd", "UnLockCmd", "SunCommand", "SummonCommand",
        "TimeCommand", "CDCommand", "WeatherCommand", "FillCommand", "WinCommand",
        "CardCommand", "KillCommand", "GameruleCommand", "OpenCommand", "MoneyCommand"
    };

    private static readonly string[] MultiplayerMethods = { "MsgCommand", "KickCommand" };

    public static void ValidateCurrentProject()
    {
        string folder = Path.Combine(Application.dataPath, "Scripts/03_Multiplayer");
        string mainSource = File.ReadAllText(Path.Combine(folder, "ChatInput.cs"));
        string gameplaySource = File.ReadAllText(Path.Combine(folder, "ChatInput.GameplayCommands.cs"));
        string multiplayerSource = File.ReadAllText(Path.Combine(folder, "ChatInput.MultiplayerCommands.cs"));

        Require(mainSource.Contains("public partial class ChatInput : MonoBehaviour") &&
            gameplaySource.Contains("public partial class ChatInput") &&
            multiplayerSource.Contains("public partial class ChatInput") &&
            typeof(ChatInput).IsSubclassOf(typeof(MonoBehaviour)),
            "Command extraction must preserve the original ChatInput MonoBehaviour identity.");

        ValidateMethods(mainSource, gameplaySource, GameplayMethods);
        ValidateMethods(mainSource, multiplayerSource, MultiplayerMethods);

        Require(mainSource.Contains("private void Command(string InputText)") &&
            mainSource.Contains("ChatCommandParser.Parse(InputText)") &&
            mainSource.Contains("CommandError();") &&
            mainSource.Contains("private void CommandError(") &&
            mainSource.Contains("public void SendMessageToAll(") &&
            mainSource.Contains("public void AddMessage(") &&
            mainSource.Contains("[NonSerialized] private ISeedBankCommandContext seedBankCommandContext"),
            "Chat dispatch, error boundary, message transport facade and SeedBank command context must remain on ChatInput.");

        Require(gameplaySource.Contains("seedBankCommandContext.CheckPlant(") &&
            gameplaySource.Contains("seedBankCommandContext.PlantConfirm(") &&
            gameplaySource.Contains("seedBankCommandContext.ChangeCard(") &&
            gameplaySource.Contains("OnlineNetworkServer.Instance.SendCommandBag()") &&
            gameplaySource.Contains("LVManager.Instance.OnlyBooty.CollectBooty()"),
            "Gameplay command handlers must preserve injected SeedBank operations, command replication and Booty collection.");

        Require(multiplayerSource.Contains("OnlineNetworkServer.Instance.SendPrivateChatMsg(") &&
            multiplayerSource.Contains("OnlineNetworkClient.Instance.SendPrivateChatMsg(") &&
            multiplayerSource.Contains("OnlineNetworkServer.Instance.KickPlayer(") &&
            multiplayerSource.Contains("CommandError();"),
            "Multiplayer private-message/kick handlers must preserve server/client routing, kick authorization and error-boundary calls.");

        Debug.Log("[ChatInputCommandPartialsMigration] PASS: fifteen gameplay and two multiplayer command handlers moved to partials; parser dispatch, message facade, SeedBank context and original component identity remain intact.");
    }

    private static void ValidateMethods(string mainSource, string partialSource, string[] methods)
    {
        MethodInfo[] compiled = typeof(ChatInput).GetMethods(
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        for (int i = 0; i < methods.Length; i++)
        {
            string name = methods[i];
            string pattern = @"(?m)^\s*(?:public|private|protected|internal)\s+[^\n]*\b" +
                Regex.Escape(name) + @"\s*\(";
            Require(!Regex.IsMatch(mainSource, pattern),
                "ChatInput.cs still declares moved command handler " + name + ".");
            Require(Regex.Matches(partialSource, pattern).Count == 1,
                "ChatInput command partial must declare " + name + " exactly once.");

            int count = 0;
            for (int j = 0; j < compiled.Length; j++)
                if (compiled[j].Name == name)
                    count++;
            Require(count == 1, "Compiled ChatInput must expose exactly one " + name + ".");
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
