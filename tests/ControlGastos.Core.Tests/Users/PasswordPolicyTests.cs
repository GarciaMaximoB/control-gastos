using ControlGastos.Core.Users;

namespace ControlGastos.Core.Tests.Users;

public class PasswordPolicyTests
{
    [Theory]
    [InlineData(14, false)]
    [InlineData(15, true)]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void Accepts_passwords_between_15_and_128_characters(int length, bool expected)
    {
        var password = new string('a', length);

        var isValid = PasswordPolicy.IsValid(password);

        Assert.Equal(expected, isValid);
    }

    [Fact]
    public void Does_not_require_uppercase_digits_or_symbols()
    {
        Assert.True(PasswordPolicy.IsValid("todo en minusculas y con espacios"));
    }

    [Theory]
    [InlineData(14, false)]
    [InlineData(128, true)]
    public void Counts_an_emoji_as_one_character(int emojiCount, bool expected)
    {
        // Each emoji takes two UTF-16 units: 14 emoji are 28 units, 128 emoji are 256.
        var password = string.Concat(Enumerable.Repeat("\U0001F600", emojiCount));

        var isValid = PasswordPolicy.IsValid(password);

        Assert.Equal(expected, isValid);
    }
}
