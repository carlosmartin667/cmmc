using CMMC.API;
using CMMC.API.Security;
using CMMC.Infrastructure.PostgreSql;
using CMMC.Infrastructure.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Npgsql;
using Xunit;

namespace CMMC.Tests;

public sealed class DeploymentTests
{
    [Theory]
    [InlineData(true, null, true)]
    [InlineData(false, null, false)]
    [InlineData(false, "dev", true)]
    [InlineData(true, "homo", false)]
    [InlineData(false, "main", false)]
    [InlineData(true, "otra", false)]
    public void DocumentationIsScopedToDevelopment(bool local, string? branch, bool enabled) =>
        Assert.Equal(enabled, CloudHosting.DocumentationEnabled(local, branch));

    [Theory]
    [InlineData("https://app.example", "1", true, true)]
    [InlineData("https://app.example:443", "1", true, false)]
    [InlineData("https://api.example", "1", true, true)]
    [InlineData("https://app.example:4000", "1", true, false)]
    [InlineData("https://app.example/otra", "1", true, false)]
    [InlineData("https://app.example.evil.test", "1", true, false)]
    [InlineData("https://app.example", "0", true, false)]
    [InlineData("https://app.example", "1", false, false)]
    [InlineData("http://app.example", "1", true, false)]
    [InlineData("null", "1", true, false)]
    public void CookieOperationsRequireTlsCsrfAndExactOrigin(string origin, string csrf, bool https, bool expected)
    {
        var context = new DefaultHttpContext();
        context.Request.IsHttps = https;
        context.Request.Host = new HostString("api.example");
        context.Request.Headers.Origin = origin;
        context.Request.Headers["X-CMMC-CSRF"] = csrf;
        var options = Options.Create(new FrontendOptions { AllowedOrigins = ["https://app.example"] });

        Assert.Equal(expected, RequestSecurity.CookieOperationAllowed(context, options));
    }

    [Fact]
    public void RefreshCookieIsLimitedToAuthentication()
    {
        var cookie = RequestSecurity.CookieOptions();
        Assert.True(cookie.HttpOnly && cookie.Secure);
        Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
        Assert.Equal("/api/auth", cookie.Path);
        Assert.Null(cookie.Domain);
        Assert.Null(cookie.Expires);
        Assert.StartsWith("__Secure-", RequestSecurity.RefreshCookie);
    }

    [Fact]
    public void RejectsSessionsOutsideTheAllowedWindow()
    {
        Assert.True(new SessionOptions().IsValid());
        Assert.False(new SessionOptions { AccessMinutes = 16 }.IsValid());
        Assert.False(new SessionOptions { IdleMinutes = 0 }.IsValid());
        Assert.False(new SessionOptions { AbsoluteHours = 25 }.IsValid());
        Assert.False(new SessionOptions { RememberDays = 8 }.IsValid());
    }

    [Theory]
    [InlineData("dev", "cmmcDB_DEV")]
    [InlineData("homo", "cmmcDB_HOMO")]
    [InlineData("main", "cmmcDB")]
    public void RejectsCrossEnvironmentOrUnverifiedConnections(string branch, string database)
    {
        var settings = new ConfigurationManager { ["Deployment:Branch"] = branch };
        Assert.Throws<InvalidOperationException>(() => DatabaseConfiguration.UsePostgres(settings));
        settings["Database:Provider"] = "PostgreSql";
        Assert.True(DatabaseConfiguration.UsePostgres(settings));
        var connection = new NpgsqlConnectionStringBuilder
        {
            Host = "ep-test-pooler.example.neon.tech",
            Database = database,
            Username = "cmmc_api",
            Password = Guid.NewGuid().ToString(),
            SslMode = SslMode.VerifyFull,
        };
        const string key = "ConnectionStrings:CmmcDatabase";
        settings[key] = connection.ConnectionString;
        var runtime = new NpgsqlConnectionStringBuilder(DatabaseConfiguration.RuntimeConnection(settings));
        Assert.Equal(5, runtime.MaxPoolSize);
        Assert.Equal(0, runtime.MinPoolSize);
        foreach (var change in new Action<NpgsqlConnectionStringBuilder>[]
        {
            candidate => candidate.Database = "otra",
            candidate => candidate.Host = "ep-test.example.neon.tech",
            candidate => candidate.Host = "ep-test-pooler.example.neon.tech.invalid",
            candidate => candidate.SslMode = SslMode.Require,
            candidate => candidate.Username = "owner",
            candidate => candidate.Password = null,
        })
        {
            var invalid = new NpgsqlConnectionStringBuilder(connection.ConnectionString);
            change(invalid);
            settings[key] = invalid.ConnectionString;
            Assert.Throws<InvalidOperationException>(() => DatabaseConfiguration.RuntimeConnection(settings));
        }
    }
}
