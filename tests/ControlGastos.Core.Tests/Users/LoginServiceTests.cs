using ControlGastos.Core.Users;

namespace ControlGastos.Core.Tests.Users;

public class LoginServiceTests
{
    private const string Password = "a long enough password";

    [Fact]
    public async Task Returns_the_user_when_the_password_is_right()
    {
        var repository = new FakeUserRepository();
        var user = repository.Add("maximo", "hashed:" + Password);
        var service = new LoginService(new FakePasswordHasher(), repository);

        var result = await service.AuthenticateAsync("maximo", Password, TestContext.Current.CancellationToken);

        Assert.Equal(new AuthenticatedUser(user.Id, "maximo"), result);
    }

    [Fact]
    public async Task Returns_null_when_the_password_is_wrong()
    {
        var repository = new FakeUserRepository();
        repository.Add("maximo", "hashed:" + Password);
        var service = new LoginService(new FakePasswordHasher(), repository);

        var result = await service.AuthenticateAsync("maximo", "a wrong but long password", TestContext.Current.CancellationToken);

        Assert.Null(result);
    }

    [Fact]
    public async Task Returns_null_when_the_user_does_not_exist()
    {
        var service = new LoginService(new FakePasswordHasher(), new FakeUserRepository());

        var result = await service.AuthenticateAsync("maximo", Password, TestContext.Current.CancellationToken);

        Assert.Null(result);
    }

    [Theory]
    [InlineData("maximo garcia")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Returns_null_for_an_invalid_username_without_looking_it_up(string username)
    {
        var repository = new FakeUserRepository();
        var service = new LoginService(new FakePasswordHasher(), repository);

        var result = await service.AuthenticateAsync(username, Password, TestContext.Current.CancellationToken);

        Assert.Null(result);
        Assert.Empty(repository.LookedUpUsernames);
    }

    [Fact]
    public async Task Saves_a_new_hash_when_the_stored_one_is_outdated()
    {
        var repository = new FakeUserRepository();
        var user = repository.Add("maximo", "outdated:" + Password);
        var service = new LoginService(new FakePasswordHasher(), repository);

        var result = await service.AuthenticateAsync("maximo", Password, TestContext.Current.CancellationToken);

        Assert.Equal(new AuthenticatedUser(user.Id, "maximo"), result);
        Assert.Equal("hashed:" + Password, repository.Users["maximo"].PasswordHash);
    }

    [Fact]
    public async Task Does_not_save_anything_when_the_hash_is_current()
    {
        var repository = new FakeUserRepository();
        repository.Add("maximo", "hashed:" + Password);
        var service = new LoginService(new FakePasswordHasher(), repository);

        await service.AuthenticateAsync("maximo", Password, TestContext.Current.CancellationToken);

        Assert.Equal(0, repository.HashChanges);
    }

    [Fact]
    public async Task Looks_up_the_normalized_username()
    {
        var repository = new FakeUserRepository();
        var user = repository.Add("maximo", "hashed:" + Password);
        var service = new LoginService(new FakePasswordHasher(), repository);

        var result = await service.AuthenticateAsync("  Maximo  ", Password, TestContext.Current.CancellationToken);

        Assert.Equal(["maximo"], repository.LookedUpUsernames);
        Assert.Equal(new AuthenticatedUser(user.Id, "maximo"), result);
    }

    // "hashed:" marks a hash made with the current settings and "outdated:" one made with older settings.
    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => "hashed:" + password;

        public PasswordCheck Verify(string passwordHash, string password)
        {
            if (passwordHash == "hashed:" + password)
            {
                return PasswordCheck.Valid;
            }

            return passwordHash == "outdated:" + password ? PasswordCheck.ValidButOutdated : PasswordCheck.Failed;
        }
    }

    // Keeps users in memory, keyed by username, like the unique column in the database.
    private sealed class FakeUserRepository : IUserRepository
    {
        public Dictionary<string, UserCredentials> Users { get; } = [];

        public List<string> LookedUpUsernames { get; } = [];

        public int HashChanges { get; private set; }

        public UserCredentials Add(string username, string passwordHash)
        {
            var user = new UserCredentials(Guid.NewGuid(), username, passwordHash);
            Users.Add(username, user);
            return user;
        }

        public Task<UserCredentials?> FindByUsernameAsync(string username, CancellationToken cancellationToken)
        {
            LookedUpUsernames.Add(username);
            return Task.FromResult(Users.GetValueOrDefault(username));
        }

        public Task<bool> ChangePasswordHashAsync(
            string username, string passwordHash, CancellationToken cancellationToken)
        {
            if (!Users.TryGetValue(username, out var user))
            {
                return Task.FromResult(false);
            }

            HashChanges++;
            Users[username] = user with { PasswordHash = passwordHash };
            return Task.FromResult(true);
        }

        public Task AddAsync(string username, string passwordHash, CancellationToken cancellationToken) =>
            throw new NotSupportedException("Login never creates users.");
    }
}
