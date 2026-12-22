using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Owns the server-side, hash-only reconnect credentials.
/// All methods are intentionally main-thread-only; OnlineNetworkServer calls
/// them from Unity/NGO callbacks and owns the store's lifetime.
/// </summary>
public sealed class ReconnectCredentialStore
{
    public const float DefaultLifetimeSeconds = 300f;

    private sealed class Credential
    {
        public string TokenHash;
        public float ExpiresAt;
    }

    private readonly Dictionary<string, Credential> credentials =
        new Dictionary<string, Credential>(StringComparer.Ordinal);
    private readonly Func<float> clock;
    private readonly Func<byte[]> tokenBytesFactory;
    private readonly int expectedProtocolVersion;
    private readonly float lifetimeSeconds;

    public ReconnectCredentialStore(
        Func<float> clock,
        int expectedProtocolVersion,
        Func<byte[]> tokenBytesFactory = null,
        float lifetimeSeconds = DefaultLifetimeSeconds)
    {
        if (clock == null)
            throw new ArgumentNullException(nameof(clock));
        if (expectedProtocolVersion <= 0)
            throw new ArgumentOutOfRangeException(nameof(expectedProtocolVersion));
        if (lifetimeSeconds <= 0f || float.IsNaN(lifetimeSeconds) || float.IsInfinity(lifetimeSeconds))
            throw new ArgumentOutOfRangeException(nameof(lifetimeSeconds));

        this.clock = clock;
        this.expectedProtocolVersion = expectedProtocolVersion;
        this.tokenBytesFactory = tokenBytesFactory ?? CreateRandomTokenBytes;
        this.lifetimeSeconds = lifetimeSeconds;
    }

    /// <summary>Issues a new connected-player token and stores only its SHA-256 digest.</summary>
    public string IssueConnected(string playerName)
    {
        ValidatePlayerName(playerName);
        return IssueConnected(playerName, ReadClock());
    }

    /// <summary>Starts the reconnect window when the transport reports a disconnect.</summary>
    public bool StartExpiry(string playerName)
    {
        if (string.IsNullOrWhiteSpace(playerName) ||
            !credentials.TryGetValue(playerName, out Credential credential) ||
            credential == null)
        {
            return false;
        }

        float now;
        try
        {
            now = ReadClock();
        }
        catch (InvalidOperationException)
        {
            // A disconnect must never leave an infinite-lifetime credential
            // behind when the expiry clock is unusable.
            credentials.Remove(playerName);
            throw;
        }

        credential.ExpiresAt = now + lifetimeSeconds;
        return true;
    }

    public bool HasValidToken(string playerName, int protocolVersion, string token)
    {
        if (!HasValidTokenArguments(playerName, protocolVersion, token))
            return false;

        return HasValidToken(playerName, token, ReadClock());
    }

    /// <summary>
    /// Validates and rotates a credential using one monotonic-time snapshot.
    /// The old hash remains installed until the replacement bytes and hash
    /// have both been created successfully.
    /// </summary>
    public bool TryConsume(
        string playerName,
        int protocolVersion,
        string token,
        out string rotatedToken)
    {
        rotatedToken = null;
        if (!HasValidTokenArguments(playerName, protocolVersion, token))
            return false;

        float now = ReadClock();
        if (!HasValidToken(playerName, token, now))
            return false;

        // Do not read the clock again here. If the credential was valid at
        // the validation snapshot, expiry pruning must not delete it before
        // a replacement can be generated.
        rotatedToken = IssueConnected(playerName, now);
        return true;
    }

    public bool Remove(string playerName)
    {
        return !string.IsNullOrWhiteSpace(playerName) && credentials.Remove(playerName);
    }

    public void Clear()
    {
        credentials.Clear();
    }

    private string IssueConnected(string playerName, float now)
    {
        PruneExpired(now);

        byte[] tokenBytes = tokenBytesFactory();
        if (tokenBytes == null || tokenBytes.Length != 32)
        {
            if (tokenBytes != null)
                Array.Clear(tokenBytes, 0, tokenBytes.Length);
            throw new CryptographicException("Reconnect token source must return exactly 32 bytes.");
        }

        try
        {
            string token = Convert.ToBase64String(tokenBytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
            string tokenHash = HashToken(token);

            Credential replacement = new Credential
            {
                TokenHash = tokenHash,
                // A connected player keeps a valid credential for the whole match.
                ExpiresAt = float.PositiveInfinity
            };

            // Dictionary replacement happens only after the complete new
            // credential has been constructed successfully.
            credentials[playerName] = replacement;
            return token;
        }
        finally
        {
            Array.Clear(tokenBytes, 0, tokenBytes.Length);
        }
    }

    private bool HasValidToken(string playerName, string token, float now)
    {
        if (!credentials.TryGetValue(playerName, out Credential credential) || credential == null)
            return false;

        if (now >= credential.ExpiresAt)
        {
            credentials.Remove(playerName);
            return false;
        }

        return FixedTimeEquals(credential.TokenHash, HashToken(token));
    }

    private bool HasValidTokenArguments(string playerName, int protocolVersion, string token)
    {
        return !string.IsNullOrWhiteSpace(playerName) &&
            protocolVersion == expectedProtocolVersion &&
            !string.IsNullOrEmpty(token);
    }

    private float ReadClock()
    {
        float now = clock();
        if (float.IsNaN(now) || float.IsInfinity(now))
            throw new InvalidOperationException("Reconnect credential clock must be finite.");
        return now;
    }

    private void PruneExpired(float now)
    {
        List<string> expired = new List<string>();
        foreach (KeyValuePair<string, Credential> pair in credentials)
        {
            if (pair.Value == null || now >= pair.Value.ExpiresAt)
                expired.Add(pair.Key);
        }

        foreach (string playerName in expired)
            credentials.Remove(playerName);
    }

    private static byte[] CreateRandomTokenBytes()
    {
        byte[] bytes = new byte[32];
        using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
            generator.GetBytes(bytes);
        return bytes;
    }

    private static string HashToken(string token)
    {
        byte[] tokenBytes = Encoding.UTF8.GetBytes(token ?? string.Empty);
        try
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] digest = sha256.ComputeHash(tokenBytes);
                try
                {
                    return Convert.ToBase64String(digest);
                }
                finally
                {
                    Array.Clear(digest, 0, digest.Length);
                }
            }
        }
        finally
        {
            Array.Clear(tokenBytes, 0, tokenBytes.Length);
        }
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        if (left == null || right == null || left.Length != right.Length)
            return false;

        int difference = 0;
        for (int index = 0; index < left.Length; index++)
            difference |= left[index] ^ right[index];
        return difference == 0;
    }

    private static void ValidatePlayerName(string playerName)
    {
        if (string.IsNullOrWhiteSpace(playerName))
            throw new ArgumentException("Player name is required.", nameof(playerName));
    }
}
