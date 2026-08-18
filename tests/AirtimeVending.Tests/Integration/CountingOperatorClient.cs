using System.Collections.Concurrent;
using AirtimeVending.Application.Operator;

namespace AirtimeVending.Tests.Integration;

public sealed class CountingOperatorClient : IOperatorClient
{
    private int _callCount;

    public int CallCount => Volatile.Read(ref _callCount);
    public OperatorResult Result { get; set; } = OperatorResult.Success("TEST-OP-1");
    public TimeSpan Delay { get; set; } = TimeSpan.Zero;
    public ConcurrentQueue<OperatorVendRequest> Requests { get; } = new();

    public async Task<OperatorResult> VendAsync(OperatorVendRequest request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _callCount);
        Requests.Enqueue(request);

        if (Delay > TimeSpan.Zero)
        {
            await Task.Delay(Delay, cancellationToken);
        }

        return Result;
    }
}
