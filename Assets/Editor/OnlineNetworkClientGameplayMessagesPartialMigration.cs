using System;
using System.Reflection;
using UnityEngine;

public static class OnlineNetworkClientGameplayMessagesPartialMigration
{
    private static readonly string[] PrivateMethods =
    {
        "ProcessGame", "ProcessSpawn", "ProcessWorld", "CreatePuddle",
        "SynGrid", "ProcessCommand", "ReversePvP"
    };

    public static void ValidateCurrentProject()
    {
        const string declaration = "public partial class OnlineNetworkClient : MonoBehaviour";
        string directory = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "Scripts/03_Multiplayer/OnlineNetcode"));
        string main = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.cs"));
        string partial = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.GameplayMessages.cs"));
        string dispatchSource = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.MessageDispatch.cs"));
        string transportSource = System.IO.File.ReadAllText(System.IO.Path.Combine(directory, "OnlineNetworkClient.Transport.cs"));
        Require(main.Contains(declaration) && partial.Contains(declaration) && dispatchSource.Contains(declaration) && transportSource.Contains(declaration), "Gameplay handlers, dispatch and transport must remain on the original OnlineNetworkClient MonoBehaviour.");
        Require(main.Contains("public void ReceiveMessage(") && transportSource.Contains("RegisterNamedMessageHandler("),
            "The original receive callback and separate named-message registration must remain on OnlineNetworkClient.");

        MethodInfo[] methods = typeof(OnlineNetworkClient).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        int count = 0;
        foreach (MethodInfo method in methods)
        {
            if (method.Name == "SynItem")
            {
                count++;
                Require(method.IsPublic && !method.IsStatic, "SynItem must preserve its public instance API.");
                continue;
            }
            if (Array.IndexOf(PrivateMethods, method.Name) < 0) continue;
            count++;
            Require(method.IsPrivate && !method.IsStatic, method.Name + " must preserve its private instance signature.");
        }
        Require(count == 8, "The compiled client must retain all eight extracted gameplay/message handlers.");

        foreach (string name in PrivateMethods)
        {
            Require(partial.Contains("private void " + name + "("), name + " must be declared in the gameplay partial.");
            Require(!main.Contains("private void " + name + "("), name + " must not remain in the main source file.");
        }
        Require(partial.Contains("public void SynItem(") && !main.Contains("public void SynItem("),
            "SynItem must remain public and be declared only in the gameplay partial.");

        string dispatch = ExtractMethod(dispatchSource, "private void ProcessMessage(");
        foreach (string name in new[] { "ProcessGame", "ProcessSpawn", "ProcessWorld", "ProcessCommand" })
            Require(dispatch.Contains(name + "("), "Receive dispatch must keep routing to " + name + ".");
        Require(dispatch.Contains("catch (Exception exception)") && dispatch.Contains("Rejected malformed server message"),
            "The malformed-server-message exception boundary must remain unchanged.");
        Require(partial.Contains("seedBankNetworkContext.PlantConfirm(") && partial.Contains("seedBankNetworkContext?.SynDropCard(syn)"),
            "Gameplay receivers must retain the existing SeedBank network context operations.");
        Require(partial.Contains("JsonUtility.FromJson<LoadLVBag>(") && partial.Contains("LoadLVBagValidator.TryValidate("),
            "Incoming level payload validation must remain before reconnect credential updates.");

        Debug.Log("[OnlineNetworkClientGameplayMessagesPartialMigration] PASS: eight server-message gameplay handlers moved to a partial; receive dispatch, public SynItem API, protocol routing and the original client component remain intact.");
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        if (start < 0) throw new InvalidOperationException("Missing method: " + signature);
        int opening = source.IndexOf('{', start);
        int depth = 0;
        for (int index = opening; index < source.Length; index++)
        {
            if (source[index] == '{') depth++;
            else if (source[index] == '}' && --depth == 0) return source.Substring(start, index - start + 1);
        }
        throw new InvalidOperationException("Unclosed method: " + signature);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
