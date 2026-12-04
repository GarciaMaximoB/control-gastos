using ControlGastos.Core.Users;

namespace ControlGastos.Core.Tests.Users;

public class UserAccountServiceTests
{
    private const string ValidPassword = "a long enough password";

    [Fact]
    public async Task Creates_the_user_when_it_does_not_exist()
    {
        var repository = new FakeUserRepository();
        var service = new UserAccountService(new FakePasswordHasher(), repository);

        var outcome = await service.SetPasswordAsync("maximo", ValidPassword, TestContext.Current.CancellationToken);

        Assert.Equal(SetPasswordOutcome.Created, outcome);
        Assert.Equal("hashed:" + ValidPassword, repository.Users["maximo"]);
    }

    [Fact]
    public async Task Changes_the_password_when_the_user_exists()
    {
        var repository = new FakeUserRepository();
        repository.Users["maximo"] = "old-hash";
        var service = new UserAccountService(new FakePasswordHasher(), repository);

        var outcome = await service.SetPasswordAsync("maximo", ValidPassword, TestContext.Current.CancellationToken);

        Assert.Equal(SetPasswordOutcome.PasswordChanged, outcome);
        Assert.Single(repository.Users);
        Assert.Equal("hashed:" + ValidPassword, repository.Users["maximo"]);
    }

    [Fact]
    public async Task Saves_the_normalized_username()
    {
        var repository = new FakeUserRepository();
        var service = new UserAccountService(new FakePasswordHasher(), repository);

        await service.SetPasswordAsync("  Maximo  ", ValidPassword, TestContext.Current.CancellationToken);

        Assert.Equal(["maximo"], repository.Users.Keys);
    }

    [Fact]
    public async Task Saves_the_hash_and_never_the_password()
    {
        var repository = new FakeUserRepository();
        var service = new UserAccountService(new FakePasswordHasher(), repository);

        await service.SetPasswordAsync("maximo", ValidPassword, TestContext.Current.CancellationToken);

        Assert.DoesNotContain(ValidPassword, repository.Users.Values);
        Assert.Contains("hashed:" + ValidPassword, repository.Users.Values);
    }

    [Theory]
    [InlineData("maximo garcia", ValidPassword)]
    [InlineData("", ValidPassword)]
    [InlineData("maximo", "too short")]
    public async Task Rejects_invalid_input_without_saving(string username, string password)
    {
        var repository = new FakeUserRepository();
        var service = new UserAccountService(new FakePasswordHasher(), repository);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.SetPasswordAsync(username, password, TestContext.Current.CancellationToken));

        Assert.Equal(0, repository.CallCount);
    }

    // A readable stand-in for the real algorithm: tests can tell a hash from the password.
    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => "hashed:" + password;

        public PasswordCheck Verify(string passwordHash, string password) =>
            passwordHash == Hash(password) ? PasswordCheck.Valid : PasswordCheck.Failed;
    }

    // Keeps users in memory, keyed by username, like the unique column in the database.
    private sealed class FakeUserRepository : IUserRepository
    {
        public Dictionary<string, string> Users { get; } = [];

        public int CallCount { get; private set; }

        public Task<bool> ChangePasswordHashAsync(
            string username, string passwordHash, CancellationToken cancellationToken)
        {
            CallCount++;
            if (!Users.ContainsKey(username))
            {
                return Task.FromResult(false);
            }

            Users[username] = passwordHash;
            return Task.FromResult(true);
        }

        public Task AddAsync(string username, string passwordHash, CancellationToken cancellationToken)
        {
            CallCount++;
            Users.Add(username, passwordHash);
            return Task.CompletedTask;
        }

        public Task<UserCredentials?> FindByUsernameAsync(string username, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(Users.TryGetValue(username, out var passwordHash)
                ? new UserCredentials(Guid.Empty, username, passwordHash)
                : null);
        }
    }
}
