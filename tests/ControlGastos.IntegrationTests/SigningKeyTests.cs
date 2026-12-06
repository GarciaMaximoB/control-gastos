using System.Diagnostics;
using Npgsql;

namespace ControlGastos.IntegrationTests;

/// <summary>
/// The web app refuses to start without a usable signing key, but the create-user command,
/// which never signs tokens, still works without one.
/// </summary>
[Collection(nameof(ApiCollection))]
public sealed class SigningKeyTests(ApiFixture fixture)
{
    [Theory]
    [InlineData("", "is not configured")]
    [InlineData("not base64!", "is not valid base64")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAA==", "is 16 bytes long; it needs at least 32")]
    public async Task The_api_does_not_start_without_a_valid_signing_key(string signingKey, string expectedMessage)
    {
        await using var factory = fixture.WithSettings(new() { ["Jwt:SigningKey"] = signingKey });

        var error = Assert.Throws<InvalidOperationException>(() => ApiFixture.CreateClient(factory));

        Assert.Contains("'Jwt:SigningKey' " + expectedMessage, error.Message);
    }

    [Fact]
    public async Task The_create_user_command_works_without_a_signing_key()
    {
        var username = $"maximo-{Guid.NewGuid():N}";
        const string password = "a long enough password";
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(1));

        // A real process, because WebApplicationFactory always starts the web app and the
        // command branch only runs from the command line.
        var startInfo = new ProcessStartInfo("dotnet")
        {
            ArgumentList = { typeof(Program).Assembly.Location, "create-user", username },
            WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        // Not Development, so user secrets cannot provide a key; and no key in the environment either.
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Testing";
        startInfo.Environment.Remove("DOTNET_ENVIRONMENT");
        startInfo.Environment.Remove("Jwt__SigningKey");
        startInfo.Environment["ConnectionStrings__Default"] = fixture.ConnectionString;

        using var process = Process.Start(startInfo)!;
        try
        {
            // The command reads piped input as lines: the password and its confirmation.
            await process.StandardInput.WriteLineAsync(password);
            await process.StandardInput.WriteLineAsync(password);
            process.StandardInput.Close();

            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var errors = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);

            Assert.True(process.ExitCode == 0, $"Exit code {process.ExitCode}. Errors: {await errors}");
            Assert.Contains($"Usuario \"{username}\" creado.", await output);
            Assert.Equal(1, await CountUsersAsync(username));
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    private async Task<long> CountUsersAsync(string username)
    {
        await using var dataSource = NpgsqlDataSource.Create(fixture.ConnectionString);
        await using var command = dataSource.CreateCommand("SELECT count(*) FROM users WHERE username = $1");
        command.Parameters.Add(new NpgsqlParameter { Value = username });

        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }
}
