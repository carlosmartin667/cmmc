namespace CMMC.API;

internal sealed class FrontendOptions
{
    public string[] AllowedOrigins { get; init; } = [];

    public bool HasValidOrigins() => AllowedOrigins.All(origin =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && uri.GetLeftPart(UriPartial.Authority) == origin
        && string.IsNullOrEmpty(uri.UserInfo));
}
