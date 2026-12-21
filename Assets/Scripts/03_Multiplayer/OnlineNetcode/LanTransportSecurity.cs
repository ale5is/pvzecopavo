using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

/// <summary>
/// Applies authenticated DTLS settings to direct LAN sessions. The host's
/// private key is never distributed; clients pin the host's public PEM cert.
/// Relay sessions use Relay's own DTLS credentials and the same UTP encryption
/// switch, without loading LAN certificate material.
/// </summary>
public static class LanTransportSecurity
{
    public const string ServerCommonName = "pavo-lan-host";
    public const string SecurityDirectoryName = "lan-security";
    public const string ServerCertificateFileName = "lan-server-cert.pem";
    public const string ServerPrivateKeyFileName = "lan-server-key.pem";

    public static string SecurityDirectoryPath =>
        Path.Combine(Application.persistentDataPath, SecurityDirectoryName);

    public static bool TryConfigureDirectHost(UnityTransport transport, out string error)
    {
        return TryConfigureDirectHost(transport, SecurityDirectoryPath, out error);
    }

    public static bool TryConfigureDirectHost(
        UnityTransport transport,
        string securityDirectory,
        out string error)
    {
        error = null;
        if (transport == null)
            return Fail("UnityTransport no está disponible.", out error);

        if (string.IsNullOrWhiteSpace(securityDirectory))
            return Fail("El directorio de seguridad LAN está vacío.", out error);

        string certificatePath = Path.Combine(securityDirectory, ServerCertificateFileName);
        string privateKeyPath = Path.Combine(securityDirectory, ServerPrivateKeyFileName);
        if (!TryReadPem(certificatePath, "-----BEGIN CERTIFICATE-----", "-----END CERTIFICATE-----", out string certificate, out error))
            return false;
        if (!TryReadPem(privateKeyPath, "-----BEGIN PRIVATE KEY-----", "-----END PRIVATE KEY-----", out string privateKey, out error))
            return false;

        try
        {
            transport.SetServerSecrets(certificate, privateKey);
            transport.UseEncryption = true;
            return true;
        }
        catch (System.Exception exception)
        {
            return Fail("Unity Transport rechazó el certificado/clave del host LAN: " + exception.Message, out error);
        }
    }

    public static bool TryConfigureDirectClient(UnityTransport transport, out string error)
    {
        return TryConfigureDirectClient(transport, SecurityDirectoryPath, out error);
    }

    public static bool TryConfigureDirectClient(
        UnityTransport transport,
        string securityDirectory,
        out string error)
    {
        error = null;
        if (transport == null)
            return Fail("UnityTransport no está disponible.", out error);

        if (string.IsNullOrWhiteSpace(securityDirectory))
            return Fail("El directorio de seguridad LAN está vacío.", out error);

        string certificatePath = Path.Combine(securityDirectory, ServerCertificateFileName);
        if (!TryReadPem(certificatePath, "-----BEGIN CERTIFICATE-----", "-----END CERTIFICATE-----", out string certificate, out error))
            return false;

        try
        {
            transport.SetClientSecrets(ServerCommonName, certificate);
            transport.UseEncryption = true;
            return true;
        }
        catch (System.Exception exception)
        {
            return Fail("Unity Transport rechazó el certificado de confianza LAN: " + exception.Message, out error);
        }
    }

    public static void ConfigureRelay(UnityTransport transport)
    {
        if (transport != null)
            transport.UseEncryption = true;
    }

    public static bool TryValidateConfiguredTransport(
        NetworkManager manager,
        UnityTransport transport,
        out string error)
    {
        error = null;
        if (manager == null)
            return Fail("NetworkManager no está disponible.", out error);
        if (transport == null)
            return Fail("UnityTransport no está disponible.", out error);
        if (!ReferenceEquals(manager.NetworkConfig.NetworkTransport, transport))
            return Fail("NetworkManager no utiliza la misma instancia UnityTransport configurada para DTLS.", out error);
        if (!transport.UseEncryption)
            return Fail("UnityTransport no mantiene DTLS habilitado.", out error);
        return true;
    }

    private static bool TryReadPem(
        string path,
        string beginMarker,
        string endMarker,
        out string contents,
        out string error)
    {
        contents = null;
        error = null;
        try
        {
            if (!Directory.Exists(Path.GetDirectoryName(path)) ||
                (File.GetAttributes(Path.GetDirectoryName(path)) & FileAttributes.ReparsePoint) != 0)
                return Fail("El directorio de seguridad LAN no existe o es un reparse point.", out error);

            if (!File.Exists(path))
                return Fail(
                    "Falta el archivo de seguridad LAN '" + path +
                    "'. Genera el certificado del host con Tools/New-LanCertificate.ps1; copia solo " +
                    ServerCertificateFileName + " a los clientes.",
                    out error);

            FileAttributes attributes = File.GetAttributes(path);
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                return Fail("El archivo PEM LAN no puede ser un symlink/junction: " + path, out error);

            if (new FileInfo(path).Length > 65536)
                return Fail("El archivo PEM LAN excede el tamaño máximo de 64 KiB: " + path, out error);

            contents = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(contents) ||
                !contents.Contains(beginMarker) ||
                !contents.Contains(endMarker))
            {
                contents = null;
                return Fail("El archivo PEM LAN no tiene un bloque válido: " + path, out error);
            }

            return true;
        }
        catch (System.Exception exception)
        {
            contents = null;
            return Fail("No se pudo leer el archivo PEM LAN '" + path + "': " + exception.Message, out error);
        }
    }

    private static bool Fail(string message, out string error)
    {
        error = message;
        return false;
    }
}
