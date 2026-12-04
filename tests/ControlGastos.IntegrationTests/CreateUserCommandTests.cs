using ControlGastos.Api.Commands;
using ControlGastos.Core.Users;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace ControlGastos.IntegrationTests;

/// <summary>
/// The create-user console command, with typed answers replaced by a queue and the screen by a StringWriter.
/// </summary>
[Collection(nameof(ApiCollection))]
public sealed class CreateUserCommandTests(ApiFixture fixture)
{
    private const string Password = "a long enough password";

    [Fact]
    public async Task Creates_the_user_and_says_so()
    {
        var username = NewUsername();
        var prompt = new FakePasswordPrompt(Password, Password);
        var output = new StringWriter();
        await using var scope = fixture.Services.CreateAsyncScope();

        var exitCode = await CreateCommand(scope, prompt, output).RunAsync(username, TestContext.Current.CancellationToken);

        Assert.Equal(0, exitCode);
        Assert.Contains($"Usuario \"{username}\" creado.", output.ToString());
        Assert.Equal(1, await CountUsersAsync(username));
    }

    [Fact]
    public async Task Says_the_password_changed_when_the_user_exists()
    {
        var username = NewUsername();
        await using var scope = fixture.Services.CreateAsyncScope();
        await CreateCommand(scope, new FakePasswordPrompt(Password, Password), new StringWriter())
            .RunAsync(username, TestContext.Current.CancellationToken);
        var output = new StringWriter();

        var exitCode = await CreateCommand(scope, new FakePasswordPrompt(Password, Password), output)
            .RunAsync(username, TestContext.Current.CancellationToken);

        Assert.Equal(0, exitCode);
        Assert.Contains($"Contraseña de \"{username}\" cambiada.", output.ToString());
        Assert.Equal(1, await CountUsersAsync(username));
    }

    [Fact]
    public async Task Fails_without_saving_when_the_confirmation_does_not_match()
    {
        var username = NewUsername();
        var prompt = new FakePasswordPrompt(Password, Password + "x");
        var output = new StringWriter();
        await using var scope = fixture.Services.CreateAsyncScope();

        var exitCode = await CreateCommand(scope, prompt, output).RunAsync(username, TestContext.Current.CancellationToken);

        Assert.Equal(1, exitCode);
        Assert.Contains("no coinciden", output.ToString());
        Assert.Equal(0, await CountUsersAsync(username));
    }

    [Fact]
    public async Task Fails_without_saving_when_the_password_is_too_short()
    {
        var username = NewUsername();
        var prompt = new FakePasswordPrompt("too short");
        var output = new StringWriter();
        await using var scope = fixture.Services.CreateAsyncScope();

        var exitCode = await CreateCommand(scope, prompt, output).RunAsync(username, TestContext.Current.CancellationToken);

        Assert.Equal(1, exitCode);
        Assert.Contains($"entre {PasswordPolicy.MinLength} y {PasswordPolicy.MaxLength} caracteres", output.ToString());
        Assert.Equal(0, await CountUsersAsync(username));
    }

    [Fact]
    public async Task Fails_without_asking_for_a_password_when_the_username_is_invalid()
    {
        var prompt = new FakePasswordPrompt();
        var output = new StringWriter();
        await using var scope = fixture.Services.CreateAsyncScope();

        var exitCode = await CreateCommand(scope, prompt, output)
            .RunAsync("maximo garcia", TestContext.Current.CancellationToken);

        Assert.Equal(1, exitCode);
        Assert.Contains("nombre de usuario", output.ToString());
        Assert.Equal(0, prompt.TimesAsked);
    }

    private static string NewUsername() => $"maximo-{Guid.NewGuid():N}";

    private static CreateUserCommand CreateCommand(
        AsyncServiceScope scope, IPasswordPrompt prompt, TextWriter output) =>
        new(scope.ServiceProvider.GetRequiredService<UserAccountService>(), prompt, output);

    private async Task<long> CountUsersAsync(string username)
    {
        await using var dataSource = NpgsqlDataSource.Create(fixture.ConnectionString);
        await using var command = dataSource.CreateCommand("SELECT count(*) FROM users WHERE username = $1");
        command.Parameters.Add(new NpgsqlParameter { Value = username });

        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }

    // Answers each prompt with the next queued password, as if the person had typed it.
    private sealed class FakePasswordPrompt(params string[] answers) : IPasswordPrompt
    {
        private readonly Queue<string> _answers = new(answers);

        public int TimesAsked { get; private set; }

        public string ReadPassword(string prompt)
        {
            TimesAsked++;
            return _answers.Dequeue();
        }
    }
}
