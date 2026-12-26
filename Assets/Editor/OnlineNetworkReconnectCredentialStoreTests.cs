using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;

[TestFixture]
public class OnlineNetworkReconnectCredentialStoreTests
{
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

    [Test]
    public void IssueStoresOnlyTheSha256DigestAndReturnsUrlSafeToken()
    {
        float now = 10f;
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return now; }, 1, Sequence(Bytes(1)));
        string token = store.IssueConnected("Alice");

        Assert.AreEqual(43, token.Length);
        StringAssert.DoesNotContain("+", token);
        StringAssert.DoesNotContain("/", token);
        StringAssert.DoesNotContain("=", token);
        Assert.IsTrue(store.HasValidToken("Alice", 1, token));

        FieldInfo credentialsField = typeof(ReconnectCredentialStore).GetField(
            "credentials", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(credentialsField);
        IDictionary credentials = (IDictionary)credentialsField.GetValue(store);
        Assert.IsTrue(credentials.Contains("Alice"));
        object credential = credentials["Alice"];
        FieldInfo hashField = credential.GetType().GetField("TokenHash", BindingFlags.Instance | BindingFlags.Public);
        FieldInfo expiryField = credential.GetType().GetField("ExpiresAt", BindingFlags.Instance | BindingFlags.Public);
        Assert.IsNotNull(hashField);
        Assert.IsNotNull(expiryField);
        string storedHash = (string)hashField.GetValue(credential);
        Assert.AreNotEqual(token, storedHash);
        using (SHA256 sha256 = SHA256.Create())
            Assert.AreEqual(Convert.ToBase64String(sha256.ComputeHash(Encoding.UTF8.GetBytes(token))), storedHash);
        Assert.IsTrue(float.IsPositiveInfinity((float)expiryField.GetValue(credential)));
        Assert.AreEqual(2, credential.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public).Length);
    }

    [Test]
    public void RotationInvalidatesThePresentedTokenAndRejectsReplay()
    {
        float now = 0f;
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return now; }, 1, Sequence(Bytes(2), Bytes(3)));
        string original = store.IssueConnected("Bob");
        store.StartExpiry("Bob");
        now = 25f;

        string rotated;
        Assert.IsTrue(store.TryConsume("Bob", 1, original, out rotated));
        Assert.IsNotNull(rotated);
        Assert.AreNotEqual(original, rotated);
        Assert.IsFalse(store.HasValidToken("Bob", 1, original));
        Assert.IsTrue(store.HasValidToken("Bob", 1, rotated));
        string replayResult;
        Assert.IsFalse(store.TryConsume("Bob", 1, original, out replayResult));
        Assert.IsNull(replayResult);
    }

    [Test]
    public void ExpiryIsExclusiveAtTheExactBoundaryAndRemovesTheCredential()
    {
        float now = 0f;
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return now; }, 1, Sequence(Bytes(4)));
        string token = store.IssueConnected("Carol");
        Assert.IsTrue(store.StartExpiry("Carol"));

        now = 299.999f;
        Assert.IsTrue(store.HasValidToken("Carol", 1, token));
        now = 300f;
        Assert.IsFalse(store.HasValidToken("Carol", 1, token));
        FieldInfo credentialsField = typeof(ReconnectCredentialStore).GetField(
            "credentials", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsFalse(((IDictionary)credentialsField.GetValue(store)).Contains("Carol"));
    }

    [Test]
    public void TryConsumeUsesOneClockSnapshotAcrossValidationAndRotation()
    {
        float[] clockValues = { 0f, 0f, 299.999f, 300.001f };
        int clockReads = 0;
        Func<float> clock = delegate
        {
            int index = clockReads++;
            return clockValues[Math.Min(index, clockValues.Length - 1)];
        };
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            clock, 1, Sequence(Bytes(5), Bytes(6)));
        string original = store.IssueConnected("Dana");
        Assert.IsTrue(store.StartExpiry("Dana"));

        string rotated;
        Assert.IsTrue(store.TryConsume("Dana", 1, original, out rotated));
        Assert.AreEqual(3, clockReads);
        Assert.IsNotNull(rotated);
    }

    [Test]
    public void FailedReplacementGenerationPreservesThePreviousCredential()
    {
        float now = 0f;
        int calls = 0;
        Func<byte[]> tokenSource = delegate
        {
            calls++;
            if (calls == 1)
                return Bytes(7);
            throw new CryptographicException("Simulated RNG failure.");
        };
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return now; }, 1, tokenSource);
        string original = store.IssueConnected("Eve");
        store.StartExpiry("Eve");
        now = 1f;

        string rotated = null;
        Assert.Throws<CryptographicException>(
            delegate { store.TryConsume("Eve", 1, original, out rotated); });
        Assert.IsNull(rotated);
        Assert.IsTrue(store.HasValidToken("Eve", 1, original));
    }

    [Test]
    public void WrongProtocolAndEmptyTokensAreRejectedWithoutRotation()
    {
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return 0f; }, 1, Sequence(Bytes(8)));
        string token = store.IssueConnected("Frank");
        Assert.IsFalse(store.HasValidToken("Frank", 2, token));
        Assert.IsFalse(store.HasValidToken("Frank", 1, string.Empty));
        Assert.IsFalse(store.HasValidToken(" ", 1, token));
        string rotated;
        Assert.IsFalse(store.TryConsume("Frank", 2, token, out rotated));
        Assert.IsNull(rotated);
    }

    [Test]
    public void ServerResetClearsAllReconnectCredentials()
    {
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return 0f; }, 1, Sequence(Bytes(9)));
        string token = store.IssueConnected("Grace");
        Assert.IsTrue(store.HasValidToken("Grace", 1, token));
        store.Clear();
        Assert.IsFalse(store.HasValidToken("Grace", 1, token));
    }

    [Test]
    public void NonFiniteClockFailsClosedBeforeIssuingCredentials()
    {
        ReconnectCredentialStore store = new ReconnectCredentialStore(
            delegate { return float.NaN; }, 1, Sequence(Bytes(10)));
        Assert.Throws<InvalidOperationException>(delegate { store.IssueConnected("Heidi"); });
    }

    [Test]
    public void DisconnectExpiryRemovesCredentialWhenClockIsNonFinite()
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

        Assert.Throws<InvalidOperationException>(delegate { store.StartExpiry("Ivan"); });
        FieldInfo credentialsField = typeof(ReconnectCredentialStore).GetField(
            "credentials", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsFalse(((IDictionary)credentialsField.GetValue(store)).Contains("Ivan"));
    }

    [Test]
    public void MissingCredentialCannotEnterReconnectWindow()
    {
        ReconnectCredentialStore store = new ReconnectCredentialStore(delegate { return 0f; }, 1);
        Assert.IsFalse(store.StartExpiry("NoCredential"));
    }
}
