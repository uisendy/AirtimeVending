using AirtimeVending.Domain.Vends;

namespace AirtimeVending.Tests.Vends;

public sealed class VendTests
{
    [Fact]
    public void Vend_has_explicit_state_and_only_allows_one_terminal_transition()
    {
        Vend vend = Vend.Create("REF-1", "08031234567", "MTN", 100_000, DateTimeOffset.UtcNow);
        Assert.Equal(VendStatus.Pending, vend.Status);

        vend.MarkSucceeded(DateTimeOffset.UtcNow);
        Assert.Equal(VendStatus.Succeeded, vend.Status);
        Assert.Throws<InvalidOperationException>(() => vend.MarkFailed(DateTimeOffset.UtcNow));
    }
}
