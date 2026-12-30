using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Globalization;

/// <summary>
/// Strict command-line contract for the two-process Windows Player LAN smoke.
/// It is deliberately separate from normal game configuration and persistence.
/// </summary>
public sealed class LanNetworkSmokeOptions
{
    public const string CommandLineFlag = "--pavo-lan-smoke";

    public string Role { get; private set; }
    public int Port { get; private set; }
    public int TimeoutSeconds { get; private set; }
    public string SaveDirectory { get; private set; }
    public string IsolationDirectory { get; private set; }
    public string SessionNonce { get; private set; }
    public string HostAddress { get; private set; }

    public bool IsHost => string.Equals(Role, "host", StringComparison.Ordinal);
    public bool IsClient => string.Equals(Role, "client", StringComparison.Ordinal);
    public string PlayerName => (IsHost ? "PavoHost-" : "PavoClient-") + SessionNonce;
    public string PeerPlayerName => (IsHost ? "PavoClient-" : "PavoHost-") + SessionNonce;

    public static LanNetworkSmokeOptions Current { get; private set; }
    public static bool IsEnabled => Current != null;
    public static bool WasRequested { get; private set; }
    public static string StartupError { get; private set; }

    public static bool TryBeginBootstrap(
        string[] arguments,
        out LanNetworkSmokeOptions options,
        out string error)
    {
        WasRequested = IsRequested(arguments);
        Current = null;
        StartupError = null;
        options = null;
        error = null;
        if (!WasRequested)
            return false;

        if (!TryParse(arguments, out options, out error))
        {
            StartupError = error ?? "LAN smoke command-line configuration is invalid.";
            UnityEngine.Debug.LogError("[PAVO_LAN_SMOKE] OPTIONS_INVALID " + StartupError);
            return false;
        }

        return true;
    }

    internal static void PublishValidated(LanNetworkSmokeOptions options)
    {
        if (!WasRequested || options == null)
            throw new InvalidOperationException("Only a validated, explicitly requested LAN smoke configuration can be published.");
        Current = options;
        StartupError = null;
        UnityEngine.Debug.Log("[PAVO_LAN_SMOKE] OPTIONS_READY role=" + options.Role +
            " port=" + options.Port + " nonce=" + options.SessionNonce);
    }

    internal static void SetStartupError(string error)
    {
        Current = null;
        StartupError = string.IsNullOrWhiteSpace(error)
            ? "LAN smoke bootstrap validation failed."
            : error;
    }

    public static bool IsRequested(string[] arguments)
    {
        return arguments != null && arguments.Any(argument =>
            string.Equals(argument, CommandLineFlag, StringComparison.Ordinal));
    }

    public static bool TryParse(
        string[] arguments,
        out LanNetworkSmokeOptions options,
        out string error)
    {
        options = null;
        error = null;
        if (!IsRequested(arguments))
            return false;

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        bool foundFlag = false;
        for (int index = 0; index < arguments.Length; index++)
        {
            string argument = arguments[index];
            if (!foundFlag)
            {
                if (!string.Equals(argument, CommandLineFlag, StringComparison.Ordinal))
                    continue;
                foundFlag = true;
                continue;
            }

            if (string.IsNullOrWhiteSpace(argument) || !argument.StartsWith("--", StringComparison.Ordinal))
                return Fail("Unexpected positional argument after " + CommandLineFlag + ": " + argument, out error);

            if (values.ContainsKey(argument))
                return Fail("Duplicate LAN smoke option: " + argument, out error);

            if (index + 1 >= arguments.Length ||
                string.IsNullOrWhiteSpace(arguments[index + 1]) ||
                arguments[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                return Fail("Missing value for LAN smoke option: " + argument, out error);
            }

            values.Add(argument, arguments[++index]);
        }

        string[] required =
        {
            "--role", "--port", "--timeout-seconds", "--save-dir",
            "--isolation-dir", "--session-nonce"
        };
        foreach (string key in required)
        {
            if (!values.ContainsKey(key))
                return Fail("Required LAN smoke option is missing: " + key, out error);
        }

        string role = values["--role"].Trim().ToLowerInvariant();
        if (role != "host" && role != "client")
            return Fail("LAN smoke role must be 'host' or 'client'.", out error);

        if (!int.TryParse(values["--port"], NumberStyles.None, CultureInfo.InvariantCulture,
                out int port) || port < 1 || port > 65535)
            return Fail("LAN smoke port must be between 1 and 65535.", out error);

        if (!int.TryParse(values["--timeout-seconds"], NumberStyles.None, CultureInfo.InvariantCulture,
                out int timeout) || timeout < 35 || timeout > 300)
            return Fail("LAN smoke timeout must be between 35 and 300 seconds.", out error);

        string nonce = values["--session-nonce"].Trim();
        if (nonce.Length < 8 || nonce.Length > 24 || nonce.Any(character =>
                !(character >= 'a' && character <= 'z') &&
                !(character >= 'A' && character <= 'Z') &&
                !(character >= '0' && character <= '9') &&
                character != '-' && character != '_'))
        {
            return Fail("LAN smoke session nonce must be 8-24 ASCII letters, digits, '-' or '_'.", out error);
        }

        if (!TryNormalizeDirectory(values["--save-dir"], out string saveDirectory, out error))
            return false;
        if (!TryNormalizeDirectory(values["--isolation-dir"], out string isolationDirectory, out error))
            return false;
        if (PathsOverlap(saveDirectory, isolationDirectory))
            return Fail("LAN smoke save and security directories must be separate and non-nested.", out error);

        string hostAddress = values.TryGetValue("--host-address", out string suppliedAddress)
            ? suppliedAddress.Trim()
            : "127.0.0.1";
        if (!IPAddress.TryParse(hostAddress, out IPAddress parsedAddress) ||
            parsedAddress.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork ||
            !IPAddress.IsLoopback(parsedAddress))
        {
            return Fail("LAN smoke host address must be an IPv4 loopback address.", out error);
        }

        string[] allowed = required.Concat(new[] { "--host-address" }).ToArray();
        string unknown = values.Keys.FirstOrDefault(key => !allowed.Contains(key, StringComparer.Ordinal));
        if (unknown != null)
            return Fail("Unknown LAN smoke option: " + unknown, out error);

        options = new LanNetworkSmokeOptions
        {
            Role = role,
            Port = port,
            TimeoutSeconds = timeout,
            SaveDirectory = saveDirectory,
            IsolationDirectory = isolationDirectory,
            SessionNonce = nonce,
            HostAddress = parsedAddress.ToString()
        };
        return true;
    }

    internal static void SetCurrent(LanNetworkSmokeOptions options)
    {
        Current = options;
    }

    private static bool TryNormalizeDirectory(string value, out string normalized, out string error)
    {
        normalized = null;
        error = null;
        if (string.IsNullOrWhiteSpace(value) || !Path.IsPathRooted(value))
            return Fail("LAN smoke directories must be non-empty absolute paths.", out error);

        try
        {
            normalized = Path.GetFullPath(value);
            string root = Path.GetPathRoot(normalized);
            if (string.IsNullOrWhiteSpace(root) ||
                string.Equals(normalized.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    StringComparison.OrdinalIgnoreCase))
            {
                return Fail("LAN smoke directories cannot be filesystem roots.", out error);
            }

            if (File.Exists(normalized))
                return Fail("LAN smoke directory path points to a file: " + normalized, out error);

            DirectoryInfo current = new DirectoryInfo(normalized);
            while (current != null)
            {
                if (current.Exists && (current.Attributes & FileAttributes.ReparsePoint) != 0)
                    return Fail("LAN smoke directories cannot pass through a symbolic link or junction: " + current.FullName, out error);
                current = current.Parent;
            }

            return true;
        }
        catch (Exception exception)
        {
            return Fail("Invalid LAN smoke directory: " + exception.Message, out error);
        }
    }

    private static bool PathsOverlap(string first, string second)
    {
        string normalizedFirst = first.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string normalizedSecond = second.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return string.Equals(first, second, StringComparison.OrdinalIgnoreCase) ||
               normalizedFirst.StartsWith(normalizedSecond, StringComparison.OrdinalIgnoreCase) ||
               normalizedSecond.StartsWith(normalizedFirst, StringComparison.OrdinalIgnoreCase);
    }

    private static bool Fail(string message, out string error)
    {
        error = message;
        return false;
    }

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCurrent()
    {
        Current = null;
        WasRequested = false;
        StartupError = null;
    }
}
