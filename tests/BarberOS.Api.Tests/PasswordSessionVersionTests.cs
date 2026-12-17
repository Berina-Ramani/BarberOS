using BarberOS.Api.Models;

namespace BarberOS.Api.Tests;

public sealed class PasswordSessionVersionTests
{
    [Fact]
    public void PasswordChangeProducesDifferentSessionVersion()
    {
        var originalVersion = PasswordSessionVersion.For("original-password-hash");
        var updatedVersion = PasswordSessionVersion.For("updated-password-hash");

        Assert.Equal(64, originalVersion.Length);
        Assert.Equal(originalVersion, PasswordSessionVersion.For("original-password-hash"));
        Assert.NotEqual(originalVersion, updatedVersion);
    }
}
