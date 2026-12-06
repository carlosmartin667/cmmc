using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;
using CMMC.Application.Security;
using CMMC.Infrastructure.Security;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SessionOptions = CMMC.Infrastructure.Security.SessionOptions;

namespace CMMC.API.Security;

internal sealed class JwtTokens(IConfiguration configuration, TimeProvider clock, Microsoft.Extensions.Options.IOptions<SessionOptions> sessions)
    : IDisposable
{
    private readonly string issuer = configuration["Security:Jwt:Issuer"] ?? "https://cmmc.local";
    private readonly string audience = configuration["Security:Jwt:Audience"] ?? "cmmc-api";
    private readonly X509Certificate2? active = FindCertificate(configuration["Security:Jwt:CertificateThumbprint"], signing: true);
    private readonly X509Certificate2? previous = FindCertificate(configuration["Security:Jwt:PreviousThumbprint"], signing: false);
    private readonly JsonWebTokenHandler handler = new();

    public bool IsReady => active is not null;

    public AccessResponse Issue(SessionGrant session)
    {
        if (active is null) throw new SecurityOperationException(503, "La firma de sesiones todavía no está configurada.");
        var now = clock.GetUtcNow();
        var expires = now.AddMinutes(sessions.Value.AccessMinutes);
        if (expires > session.ExpiresAtUtc) expires = session.ExpiresAtUtc;
        var descriptor = new SecurityTokenDescriptor
        {
            TokenType = "at+jwt",
            Issuer = issuer,
            Audience = audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            Subject = new ClaimsIdentity([
                new Claim(JwtRegisteredClaimNames.Sub, session.UserId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim("sid", session.SessionId.ToString()),
            ]),
            SigningCredentials = new SigningCredentials(SigningKey(active), SecurityAlgorithms.RsaSha256),
            IncludeKeyIdInHeader = true,
        };
        return new(handler.CreateToken(descriptor), expires, session.MustChangePassword);
    }

    public TokenValidationParameters Validation() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = issuer,
        ValidateAudience = true,
        ValidAudience = audience,
        IgnoreTrailingSlashWhenValidatingAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        RequireSignedTokens = true,
        RequireExpirationTime = true,
        ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
        ValidTypes = ["at+jwt"],
        IssuerSigningKeyResolver = (_, _, id, _) => Keys(id),
        TryAllIssuerSigningKeys = false,
        ClockSkew = TimeSpan.Zero,
        NameClaimType = JwtRegisteredClaimNames.Sub,
    };

    public void Dispose()
    {
        active?.Dispose();
        previous?.Dispose();
    }

    private IEnumerable<SecurityKey> Keys(string id)
    {
        foreach (var certificate in new[] { active, previous })
        {
            if (certificate is not null && string.Equals(id, certificate.Thumbprint, StringComparison.OrdinalIgnoreCase))
            {
                yield return SigningKey(certificate);
            }
        }
    }

    private static X509SecurityKey SigningKey(X509Certificate2 certificate) => new(certificate) { KeyId = certificate.Thumbprint };

    private static X509Certificate2? FindCertificate(string? thumbprint, bool signing)
    {
        if (string.IsNullOrWhiteSpace(thumbprint)) return null;
        using var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
        store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
        var matches = store.Certificates.Find(X509FindType.FindByThumbprint, thumbprint, validOnly: false);
        var certificate = matches.FirstOrDefault(x => x.NotBefore.ToUniversalTime() <= DateTime.UtcNow &&
            x.NotAfter.ToUniversalTime() > DateTime.UtcNow && (!signing || x.HasPrivateKey));
        using var rsa = certificate?.GetRSAPublicKey();
        if (certificate is not null && rsa?.KeySize >= 3072) return certificate;
        certificate?.Dispose();
        throw new InvalidOperationException("The configured JWT certificate is missing, expired, or incompatible.");
    }
}
