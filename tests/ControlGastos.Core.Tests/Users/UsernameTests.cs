using ControlGastos.Core.Users;

namespace ControlGastos.Core.Tests.Users;

public class UsernameTests
{
    [Theory]
    [InlineData("Maximo", "maximo")]
    [InlineData("  maximo  ", "maximo")]
    [InlineData("MAXIMO.Garcia", "maximo.garcia")]
    public void Normalize_trims_and_lowercases(string input, string expected)
    {
        var normalized = Username.Normalize(input);

        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData("maximo")]
    [InlineData("m")]
    [InlineData("maximo.garcia")]
    [InlineData("maximo_garcia")]
    [InlineData("maximo-garcia")]
    [InlineData("maximo2026")]
    public void Accepts_lowercase_ascii_letters_digits_dot_underscore_and_dash(string username)
    {
        Assert.True(Username.IsValid(username));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Maximo")]
    [InlineData("maximo garcia")]
    [InlineData("máximo")]
    [InlineData("maximo@mail")]
    [InlineData("maximо")] // Cyrillic "о", looks like a Latin "o".
    public void Rejects_anything_else(string username)
    {
        Assert.False(Username.IsValid(username));
    }

    [Fact]
    public void Accepts_up_to_the_maximum_length()
    {
        Assert.True(Username.IsValid(new string('a', Username.MaxLength)));
        Assert.False(Username.IsValid(new string('a', Username.MaxLength + 1)));
    }
}
