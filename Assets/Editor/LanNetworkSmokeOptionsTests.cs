using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class LanNetworkSmokeOptionsTests
{
    private static string Root => Path.Combine(Path.GetTempPath(), "PavoLanSmokeOptionsTests", "session-0123456789ab");

    [Test]
    public void ParsesHostAndClientRolesWithIsolatedDirectoriesAndUniqueNames()
    {
        string[] hostArguments =
        {
            LanNetworkSmokeOptions.CommandLineFlag,
            "--role", "host",
            "--port", "7777",
            "--timeout-seconds", "45",
            "--save-dir", Path.Combine(Root, "host-save"),
            "--isolation-dir", Path.Combine(Root, "host-security"),
            "--session-nonce", "0123456789ab"
        };

        Assert.IsTrue(LanNetworkSmokeOptions.TryParse(hostArguments, out LanNetworkSmokeOptions host, out string hostError), hostError);
        Assert.IsTrue(host.IsHost);
        Assert.AreEqual(7777, host.Port);
        Assert.AreEqual(45, host.TimeoutSeconds);
        Assert.AreEqual("PavoHost-0123456789ab", host.PlayerName);
        Assert.AreEqual("PavoClient-0123456789ab", host.PeerPlayerName);
        Assert.AreEqual("127.0.0.1", host.HostAddress);

        string[] clientArguments =
        {
            LanNetworkSmokeOptions.CommandLineFlag,
            "--role", "client",
            "--port", "7777",
            "--timeout-seconds", "60",
            "--save-dir", Path.Combine(Root, "client-save"),
            "--isolation-dir", Path.Combine(Root, "client-security"),
            "--session-nonce", "0123456789ab",
            "--host-address", "127.0.0.1"
        };

        Assert.IsTrue(LanNetworkSmokeOptions.TryParse(clientArguments, out LanNetworkSmokeOptions client, out string clientError), clientError);
        Assert.IsTrue(client.IsClient);
        Assert.AreEqual("PavoClient-0123456789ab", client.PlayerName);
        Assert.AreEqual(host.PlayerName, client.PeerPlayerName);
        Assert.AreEqual(host.SaveDirectory, Path.Combine(Root, "host-save"));
        Assert.AreEqual(client.SaveDirectory, Path.Combine(Root, "client-save"));
    }

    [Test]
    public void IgnoresNormalPlayerArgumentsWhenSmokeFlagIsAbsent()
    {
        Assert.IsFalse(LanNetworkSmokeOptions.TryParse(
            new[] { "-screen-fullscreen", "0", "-logFile", "normal.log" },
            out LanNetworkSmokeOptions options,
            out string error));
        Assert.IsNull(options);
        Assert.IsNull(error);
    }

    [Test]
    public void RuntimeBootstrapParsesWithoutPublishingUntilDirectoriesAreValidatedAndFailsClosed()
    {
        string[] valid = BuildArguments("host", "7777", "45", Path.Combine(Root, "save"),
            Path.Combine(Root, "security"), "0123456789ab");
        Assert.IsTrue(LanNetworkSmokeOptions.TryBeginBootstrap(valid,
            out LanNetworkSmokeOptions parsed, out string validError), validError);
        Assert.IsTrue(LanNetworkSmokeOptions.WasRequested);
        Assert.IsNotNull(parsed);
        Assert.IsNull(LanNetworkSmokeOptions.Current,
            "Parsed paths must not become active until the Player bootstrap validates the owned temp root and certificates.");
        Assert.IsNull(LanNetworkSmokeOptions.StartupError);

        string[] malformed = { LanNetworkSmokeOptions.CommandLineFlag, "--role", "host" };
        LogAssert.Expect(LogType.Error,
            "[PAVO_LAN_SMOKE] OPTIONS_INVALID Required LAN smoke option is missing: --port");
        Assert.IsFalse(LanNetworkSmokeOptions.TryBeginBootstrap(malformed, out _, out string malformedError));
        Assert.IsTrue(LanNetworkSmokeOptions.WasRequested,
            "Malformed explicit smoke requests must not fall through to normal game startup.");
        Assert.IsNull(LanNetworkSmokeOptions.Current);
        StringAssert.Contains("Required LAN smoke option", malformedError);
        StringAssert.Contains("Required LAN smoke option", LanNetworkSmokeOptions.StartupError);

        Assert.IsFalse(LanNetworkSmokeOptions.TryBeginBootstrap(
            new[] { "-screen-fullscreen", "0" }, out _, out _));
        Assert.IsFalse(LanNetworkSmokeOptions.WasRequested);
        Assert.IsNull(LanNetworkSmokeOptions.Current);
        Assert.IsNull(LanNetworkSmokeOptions.StartupError);
    }

    [TestCase("spectator", "7777", "45", "0123456789ab", "LAN smoke role")]
    [TestCase("host", "0", "45", "0123456789ab", "port")]
    [TestCase("host", "65536", "45", "0123456789ab", "port")]
    [TestCase("host", "7777", "34", "0123456789ab", "timeout")]
    [TestCase("host", "7777", "301", "0123456789ab", "timeout")]
    [TestCase("host", "7777", "45", "short", "nonce")]
    [TestCase("host", "7777", "45", "bad nonce!", "nonce")]
    public void RejectsInvalidRolePortTimeoutAndNonce(
        string role, string port, string timeout, string nonce, string expectedError)
    {
        string[] arguments = BuildArguments(role, port, timeout, Path.Combine(Root, "save"),
            Path.Combine(Root, "security"), nonce);
        Assert.IsFalse(LanNetworkSmokeOptions.TryParse(arguments, out _, out string error));
        StringAssert.Contains(expectedError, error);
    }

    [Test]
    public void RejectsMissingDuplicateUnknownAndOverlappingDirectoryOptions()
    {
        string[] missing = { LanNetworkSmokeOptions.CommandLineFlag, "--role", "host" };
        Assert.IsFalse(LanNetworkSmokeOptions.TryParse(missing, out _, out string missingError));
        StringAssert.Contains("Required LAN smoke option", missingError);

        string[] duplicate = BuildArguments("host", "7777", "45", Path.Combine(Root, "save"),
            Path.Combine(Root, "security"), "0123456789ab");
        duplicate = Append(duplicate, "--port", "7778");
        Assert.IsFalse(LanNetworkSmokeOptions.TryParse(duplicate, out _, out string duplicateError));
        StringAssert.Contains("Duplicate", duplicateError);

        string[] unknown = Append(BuildArguments("host", "7777", "45", Path.Combine(Root, "save"),
            Path.Combine(Root, "security"), "0123456789ab"), "--secret", "value");
        Assert.IsFalse(LanNetworkSmokeOptions.TryParse(unknown, out _, out string unknownError));
        StringAssert.Contains("Unknown", unknownError);

        string[] overlapping = BuildArguments("host", "7777", "45", Path.Combine(Root, "shared"),
            Path.Combine(Root, "shared", "security"), "0123456789ab");
        Assert.IsFalse(LanNetworkSmokeOptions.TryParse(overlapping, out _, out string overlapError));
        StringAssert.Contains("separate and non-nested", overlapError);
    }

    [Test]
    public void RejectsRelativePathsAndNonLoopbackClientAddress()
    {
        string[] relative = BuildArguments("host", "7777", "45", "relative-save",
            Path.Combine(Root, "security"), "0123456789ab");
        Assert.IsFalse(LanNetworkSmokeOptions.TryParse(relative, out _, out string relativeError));
        StringAssert.Contains("absolute paths", relativeError);

        string[] remoteClient = Append(BuildArguments("client", "7777", "45", Path.Combine(Root, "save"),
            Path.Combine(Root, "security"), "0123456789ab"), "--host-address", "192.168.1.10");
        Assert.IsFalse(LanNetworkSmokeOptions.TryParse(remoteClient, out _, out string addressError));
        StringAssert.Contains("IPv4 loopback", addressError);
    }

    [Test]
    public void RejectsFilesystemRootsAndExistingFilesAsDirectories()
    {
        string[] rootPath = BuildArguments("host", "7777", "45", Path.GetPathRoot(Root),
            Path.Combine(Root, "security"), "0123456789ab");
        Assert.IsFalse(LanNetworkSmokeOptions.TryParse(rootPath, out _, out string rootError));
        StringAssert.Contains("filesystem roots", rootError);

        string filePath = Path.Combine(Root, "not-a-directory.txt");
        Directory.CreateDirectory(Root);
        File.WriteAllText(filePath, "test");
        try
        {
            string[] fileAsDirectory = BuildArguments("host", "7777", "45", filePath,
                Path.Combine(Root, "security"), "0123456789ab");
            Assert.IsFalse(LanNetworkSmokeOptions.TryParse(fileAsDirectory, out _, out string fileError));
            StringAssert.Contains("points to a file", fileError);
        }
        finally
        {
            File.Delete(filePath);
            if (Directory.Exists(Root))
                Directory.Delete(Root, true);
        }
    }

    private static string[] BuildArguments(
        string role, string port, string timeout, string saveDirectory, string isolationDirectory, string nonce)
    {
        return new[]
        {
            LanNetworkSmokeOptions.CommandLineFlag,
            "--role", role,
            "--port", port,
            "--timeout-seconds", timeout,
            "--save-dir", saveDirectory,
            "--isolation-dir", isolationDirectory,
            "--session-nonce", nonce
        };
    }

    private static string[] Append(string[] source, string key, string value)
    {
        var result = new string[source.Length + 2];
        source.CopyTo(result, 0);
        result[source.Length] = key;
        result[source.Length + 1] = value;
        return result;
    }
}
