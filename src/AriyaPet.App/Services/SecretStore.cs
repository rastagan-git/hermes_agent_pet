using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace AriyaPet.App.Services;

/// <summary>
/// DPAPI-protected storage for the Hermes API key. The encrypted blob is
/// written to %APPDATA%\AriyaPet\api.key.dat and is scoped to the current
/// Windows user.
/// </summary>
public sealed class SecretStore
{
    private const string FileName = "api.key.dat";
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("AriyaPet.v1.api_key");

    private readonly string _path;

    public SecretStore()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AriyaPet");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, FileName);
    }

    public string? LoadApiKey()
    {
        try
        {
            if (!File.Exists(_path)) return null;
            var blob = File.ReadAllBytes(_path);
            if (blob.Length == 0) return null;
            var plain = ProtectedData.Unprotect(blob, Entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plain);
        }
        catch
        {
            return null;
        }
    }

    public void SaveApiKey(string? value)
    {
        try
        {
            if (string.IsNullOrEmpty(value))
            {
                if (File.Exists(_path)) File.Delete(_path);
                return;
            }

            var plain = Encoding.UTF8.GetBytes(value);
            var blob = ProtectedData.Protect(plain, Entropy, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(_path, blob);
        }
        catch
        {
            // best-effort persistence
        }
    }
}
