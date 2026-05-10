using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace AriyaPet.App.Services;

/// <summary>
/// DPAPI-protected storage for local secrets. Encrypted blobs live under
/// %APPDATA%\AriyaPet and are scoped to the current Windows user.
/// </summary>
public sealed class SecretStore
{
    private readonly string _dir;

    public SecretStore()
    {
        _dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AriyaPet");
        Directory.CreateDirectory(_dir);
    }

    public string? LoadApiKey() => LoadSecret("api", "AriyaPet.v1.api_key");

    public void SaveApiKey(string? value) => SaveSecret("api", value, "AriyaPet.v1.api_key");

    public string? LoadSttApiKey() => LoadSecret("stt", "AriyaPet.v1.stt_api_key");

    public void SaveSttApiKey(string? value) => SaveSecret("stt", value, "AriyaPet.v1.stt_api_key");

    private string? LoadSecret(string name, string entropyText)
    {
        try
        {
            var path = PathFor(name);
            if (!File.Exists(path)) return null;
            var blob = File.ReadAllBytes(path);
            if (blob.Length == 0) return null;
            var entropy = Encoding.UTF8.GetBytes(entropyText);
            var plain = ProtectedData.Unprotect(blob, entropy, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plain);
        }
        catch
        {
            return null;
        }
    }

    private void SaveSecret(string name, string? value, string entropyText)
    {
        try
        {
            var path = PathFor(name);
            if (string.IsNullOrEmpty(value))
            {
                if (File.Exists(path)) File.Delete(path);
                return;
            }

            var entropy = Encoding.UTF8.GetBytes(entropyText);
            var plain = Encoding.UTF8.GetBytes(value);
            var blob = ProtectedData.Protect(plain, entropy, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(path, blob);
        }
        catch
        {
            // best-effort persistence
        }
    }

    private string PathFor(string name) => Path.Combine(_dir, $"{name}.key.dat");
}
