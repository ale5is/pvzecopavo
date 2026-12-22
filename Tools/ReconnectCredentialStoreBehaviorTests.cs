using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

/// <summary>Dependency-free behavior tests compiled with the production store by PowerShell Add-Type.</summary>
public static class ReconnectCredentialStoreBehaviorTests
{
    private static int assertionCount;

    private static void Assert(bool condition, string message)
    {
        assertionCount++;
        if (!condition)
            throw new InvalidOperationException("ReconnectCredentialStore: " + message);
    }

    private static byte[] Bytes(byte seed)
    {
        byte[] bytes = new byte[32];
        for (int index = 0; index < bytes.Length; index++)
            bytes[index] = (byte)(seed + index);
        return bytes;
    }

    private static Func<byte[]> Sequence(params byte[][] values)
    {
        int index = 0;
        return delegate
        {
            if (index >= values.Length)
                throw new InvalidOperationException("Deterministic token sequence exhausted.");
            return (byte[])values[index++].Clone();
        };
    }

    public static void Run()
    {
        assertionCount = 0;
        TestIssuedTokenIsUrlSafeAndOnlyItsHashIsStored();
        TestRotationRejectsReplayAndAcceptsOnlyTheReplacement();
        TestExpiryIsExclusiveAtTheExactBoundary();
        TestRotationUsesOneClockSnapshot();
        TestFailedRandomGenerationPreservesThePreviousCredential();
        TestProtocolAndEmptyTokenAreRejected();
        TestDefaultRandomSourceAndClearLifecycle();
        TestNonFiniteClockFailsClosed();
        TestDisconnectExpiryRemovesCredentialWhenClockIsInvalid();
        TestMissingCredentialDoesNotStartReconnectWindow();
        Console.WriteLine("ReconnectCredentialStore behavior PASS: 10 scenarios, " + assertionCount + " assertions.");
    }

    public static int Main(string[] args)
    {
        Run();
        return 0;
    }

    private static void TestIssuedTokenIsUrlSafeAndOnlyItsHashIsStored()
    {
        float now = 10f;
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return now; }, 1, Sequence(Bytes(1)));
        string token = store.IssueConnected("Alice");

        Assert(token.Length == 43, "32 random bytes must encode to a 43-character unpadded token.");
        Assert(token.IndexOf('+') < 0 && token.IndexOf('/') < 0 && token.IndexOf('=') < 0,
            "Token must use URL-safe Base64 characters without padding.");
        Assert(store.HasValidToken("Alice", 1, token), "Fresh connected token must validate.");

        FieldInfo credentialsField = typeof(ReconnectCredentialStore).GetField(
            "credentials", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert(credentialsField != null, "Credential dictionary must remain private to the store.");
        IDictionary credentials = (IDictionary)credentialsField.GetValue(store);
        Assert(credentials.Contains("Alice"), "Issued credential must be stored by player name.");
        object credential = credentials["Alice"];
        FieldInfo hashField = credential.GetType().GetField("TokenHash", BindingFlags.Instance | BindingFlags.Public);
        FieldInfo expiryField = credential.GetType().GetField("ExpiresAt", BindingFlags.Instance | BindingFlags.Public);
        Assert(hashField != null && expiryField != null, "Stored credential must expose only hash and expiry fields.");
        string storedHash = (string)hashField.GetValue(credential);
        Assert(storedHash != token, "Plaintext reconnect token must never be stored.");
        using (SHA256 sha256 = SHA256.Create())
        {
            string expectedHash = Convert.ToBase64String(sha256.ComputeHash(Encoding.UTF8.GetBytes(token)));
            Assert(storedHash == expectedHash, "Stored token digest must be SHA-256 of the presented token.");
        }
        Assert(float.IsPositiveInfinity((float)expiryField.GetValue(credential)),
            "A connected player's token must not expire before disconnect.");
        Assert(credential.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public).Length == 2,
            "Credential record must contain no plaintext token field.");
    }

    private static void TestRotationRejectsReplayAndAcceptsOnlyTheReplacement()
    {
        float now = 0f;
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return now; }, 1, Sequence(Bytes(2), Bytes(3), Bytes(4)));
        string original = store.IssueConnected("Bob");
        store.StartExpiry("Bob");
        now = 25f;

        string rotated;
        Assert(store.TryConsume("Bob", 1, original, out rotated), "Valid token must rotate successfully.");
        Assert(!string.IsNullOrEmpty(rotated) && rotated != original, "Rotation must return a distinct replacement.");
        Assert(!store.HasValidToken("Bob", 1, original), "The previous token must fail after rotation.");
        Assert(store.HasValidToken("Bob", 1, rotated), "The replacement token must validate.");

        string replayRotation;
        Assert(!store.TryConsume("Bob", 1, original, out replayRotation), "Replaying the previous token must fail.");
        Assert(replayRotation == null, "Failed replay must not produce another token.");
    }

    private static void TestExpiryIsExclusiveAtTheExactBoundary()
    {
        float now = 0f;
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return now; }, 1, Sequence(Bytes(5)));
        string token = store.IssueConnected("Carol");
        Assert(store.StartExpiry("Carol"), "Existing credential must accept its disconnect expiry.");

        now = 299.999f;
        Assert(store.HasValidToken("Carol", 1, token), "Token must remain valid immediately before expiry.");
        now = 300f;
        Assert(!store.HasValidToken("Carol", 1, token), "Token must be invalid when now equals ExpiresAt.");

        FieldInfo credentialsField = typeof(ReconnectCredentialStore).GetField(
            "credentials", BindingFlags.Instance | BindingFlags.NonPublic);
        IDictionary credentials = (IDictionary)credentialsField.GetValue(store);
        Assert(!credentials.Contains("Carol"), "Expired credential must be removed at the boundary.");
    }

    private static void TestRotationUsesOneClockSnapshot()
    {
        float[] clockValues = { 0f, 0f, 299.999f, 300.001f };
        int clockReads = 0;
        Func<float> clock = delegate
        {
            int index = clockReads++;
            return clockValues[Math.Min(index, clockValues.Length - 1)];
        };
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            clock, 1, Sequence(Bytes(6), Bytes(7)));
        string original = store.IssueConnected("Dana");
        Assert(store.StartExpiry("Dana"), "Rotation test must successfully start the reconnect window.");

        string rotated;
        Assert(store.TryConsume("Dana", 1, original, out rotated),
            "Rotation must use the same pre-expiry snapshot for validation and replacement pruning.");
        Assert(clockReads == 3, "TryConsume must read the monotonic clock exactly once.");
        Assert(store.HasValidToken("Dana", 1, rotated), "Rotated token must survive the expiry-boundary tick.");
    }

    private static void TestFailedRandomGenerationPreservesThePreviousCredential()
    {
        float now = 0f;
        int calls = 0;
        Func<byte[]> tokenSource = delegate
        {
            calls++;
            if (calls == 1)
                return Bytes(8);
            throw new CryptographicException("Simulated RNG failure.");
        };
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return now; }, 1, tokenSource);
        string original = store.IssueConnected("Eve");
        store.StartExpiry("Eve");
        now = 1f;

        string rotated = null;
        bool threw = false;
        try
        {
            store.TryConsume("Eve", 1, original, out rotated);
        }
        catch (CryptographicException)
        {
            threw = true;
        }

        Assert(threw, "Injected token-source failure must be surfaced to the caller.");
        Assert(rotated == null, "Failed generation must not return a partial replacement.");
        Assert(store.HasValidToken("Eve", 1, original),
            "The previous credential must remain usable when replacement generation fails.");
    }

    private static void TestProtocolAndEmptyTokenAreRejected()
    {
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return 0f; }, 1, Sequence(Bytes(9)));
        string token = store.IssueConnected("Frank");
        Assert(!store.HasValidToken("Frank", 2, token), "Wrong auth protocol must be rejected.");
        Assert(!store.HasValidToken("Frank", 1, string.Empty), "Empty token must be rejected.");
        Assert(!store.HasValidToken(" ", 1, token), "Blank player identity must be rejected.");

        string rotated;
        Assert(!store.TryConsume("Frank", 2, token, out rotated), "Wrong protocol must not rotate credentials.");
        Assert(rotated == null, "Rejected protocol must not return a replacement.");
    }

    private static void TestDefaultRandomSourceAndClearLifecycle()
    {
        ReconnectCredentialStore store = new ReconnectCredentialStore(delegate { return 0f; }, 1);
        string token = store.IssueConnected("Grace");
        Assert(token.Length == 43, "Production RNG must issue a full URL-safe 256-bit token.");
        Assert(store.HasValidToken("Grace", 1, token), "Production RNG token must validate.");
        store.Clear();
        Assert(!store.HasValidToken("Grace", 1, token), "Server reset must clear all credentials.");
    }

    private static void TestNonFiniteClockFailsClosed()
    {
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return float.NaN; }, 1, Sequence(Bytes(10)));
        bool threw = false;
        try
        {
            store.IssueConnected("Heidi");
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }
        Assert(threw, "Non-finite monotonic time must fail closed before issuing a token.");
    }

    private static void TestDisconnectExpiryRemovesCredentialWhenClockIsInvalid()
    {
        float[] clockValues = { 0f, float.NaN };
        int clockReads = 0;
        Func<float> clock = delegate
        {
            int index = clockReads++;
            return clockValues[Math.Min(index, clockValues.Length - 1)];
        };
        ReconnectCredentialStore store = new ReconnectCredentialStore(clock, 1, Sequence(Bytes(11)));
        store.IssueConnected("Ivan");

        bool threw = false;
        try
        {
            store.StartExpiry("Ivan");
        }
        catch (InvalidOperationException)
        {
            threw = true;
        }
        Assert(threw, "Disconnect expiry must report a non-finite clock.");

        FieldInfo credentialsField = typeof(ReconnectCredentialStore).GetField(
            "credentials", BindingFlags.Instance | BindingFlags.NonPublic);
        IDictionary credentials = (IDictionary)credentialsField.GetValue(store);
        Assert(!credentials.Contains("Ivan"), "Invalid disconnect clock must remove the infinite-lifetime credential.");
    }

    private static void TestMissingCredentialDoesNotStartReconnectWindow()
    {
        ReconnectCredentialStore store = new ReconnectCredentialStore(delegate { return 0f; }, 1);
        Assert(!store.StartExpiry("NoCredential"), "A player without a credential must not enter the reconnect window.");
    }
}
