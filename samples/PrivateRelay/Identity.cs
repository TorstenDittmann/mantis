using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

// Private test fixture. Only the orchestrator's pipe receives the short-lived leaf keys.
internal sealed class Identity : IDisposable
{
    public X509Certificate2 Root { get; }
    public X509Certificate2 Leaf { get; }
    public X509Certificate2? Grant { get; }

    private Identity(X509Certificate2 root, X509Certificate2 leaf, X509Certificate2? grant) =>
        (Root, Leaf, Grant) = (root, leaf, grant);

    public static void Issue()
    {
        if (!Console.IsOutputRedirected)
            throw new InvalidOperationException("Private relay issuance requires redirected output.");

        using var root = Certificates.Root("Private Relay Test CA");
        using var foreign = Certificates.Root("Foreign Test CA");
        using var serverA = Certificates.Issue(root, "relay", server: true);
        using var serverB = Certificates.Issue(root, "relay", server: true);
        using var playerA = Certificates.Issue(root, "player");
        using var playerB = Certificates.Issue(root, "player");
        using var expired = ExpiredPlayer(root);
        using var outsider = Certificates.Issue(foreign, "player");

        using var output = Console.OpenStandardOutput();
        using var json = new Utf8JsonWriter(output);
        json.WriteStartObject();
        Write("serverA", serverA, playerA);
        Write("serverB", serverB, playerB);
        Write("playerA", playerA);
        Write("playerB", playerB);
        Write("expired", expired);
        // Trust the real server so that it can reject the foreign client chain.
        Write("outsider", outsider);
        json.WriteEndObject();
        json.Flush();
        output.WriteByte((byte)'\n');

        void Write(string name, X509Certificate2 leaf, X509Certificate2? grant = null)
        {
            json.WriteStartObject(name);
            json.WriteBase64String("root", root.RawDataMemory.Span);
            byte[] pfx = leaf.ExportPkcs12(Pkcs12ExportPbeParameters.Pbes2Aes256Sha256, string.Empty);
            try { json.WriteBase64String("leaf", pfx); }
            finally { CryptographicOperations.ZeroMemory(pfx); }
            if (grant == null) json.WriteNull("grant");
            else json.WriteBase64String("grant", grant.RawDataMemory.Span);
            json.WriteEndObject();
        }
    }

    private static X509Certificate2 ExpiredPlayer(X509Certificate2 root)
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var request = new CertificateRequest("CN=player", key, HashAlgorithmName.SHA256);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature, true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            new OidCollection { new Oid("1.3.6.1.5.5.7.3.2") }, true));
        // The test CA starts two minutes in the past. Keep the whole interval inside its validity.
        var start = new DateTimeOffset(root.NotBefore.ToUniversalTime());
        using var leaf = request.Create(root, start, start.AddMinutes(1), RandomNumberGenerator.GetBytes(16));
        return leaf.CopyWithPrivateKey(key);
    }

    public static Identity Read()
    {
        string line = Console.ReadLine() ?? throw new InvalidDataException("Missing private relay identity.");
        X509Certificate2? root = null, leaf = null, grant = null;
        try
        {
            using var doc = JsonDocument.Parse(line, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var value = doc.RootElement;
            if (value.EnumerateObject().Count() != 3) throw new InvalidDataException();
            root = X509CertificateLoader.LoadCertificate(value.GetProperty("root").GetBytesFromBase64());
            var allowed = value.GetProperty("grant");
            if (allowed.ValueKind != JsonValueKind.Null)
                grant = X509CertificateLoader.LoadCertificate(allowed.GetBytesFromBase64());
            byte[] pfx = value.GetProperty("leaf").GetBytesFromBase64();
            try { leaf = X509CertificateLoader.LoadPkcs12(pfx, string.Empty, X509KeyStorageFlags.EphemeralKeySet); }
            finally { CryptographicOperations.ZeroMemory(pfx); }
            if (!leaf.HasPrivateKey) throw new InvalidDataException();
            return new Identity(root, leaf, grant);
        }
        catch
        {
            grant?.Dispose();
            leaf?.Dispose();
            root?.Dispose();
            // Parsing exceptions can include input. Keep all credential bytes out of diagnostics.
            throw new InvalidDataException("Invalid private relay identity.");
        }
    }

    public void Dispose()
    {
        Grant?.Dispose();
        Leaf.Dispose();
        Root.Dispose();
    }
}
