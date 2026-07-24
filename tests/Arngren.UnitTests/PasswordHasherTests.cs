using Arngren.Identity.Api.Application;
using Xunit;

namespace Arngren.UnitTests;

public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void The_same_password_produces_a_different_hash_each_time()
    {
        var first = _hasher.Hash("Correct!Horse1");
        var second = _hasher.Hash("Correct!Horse1");

        Assert.NotEqual(first.Salt, second.Salt);
        Assert.NotEqual(first.Hash, second.Hash);
    }

    [Fact]
    public void A_correct_password_verifies()
    {
        var (hash, salt) = _hasher.Hash("Correct!Horse1");

        Assert.True(_hasher.Verify("Correct!Horse1", hash, salt));
    }

    [Fact]
    public void An_incorrect_password_does_not_verify()
    {
        var (hash, salt) = _hasher.Hash("Correct!Horse1");

        Assert.False(_hasher.Verify("correct!horse1", hash, salt));
        Assert.False(_hasher.Verify("wrong", hash, salt));
    }

    [Fact]
    public void Malformed_stored_values_are_rejected_rather_than_throwing()
    {
        Assert.False(_hasher.Verify("anything", "not-base64!!", "also-not-base64!!"));
    }
}
