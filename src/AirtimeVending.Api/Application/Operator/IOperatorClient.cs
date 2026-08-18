namespace AirtimeVending.Application.Operator;

public interface IOperatorClient
{
    Task<OperatorResult> VendAsync(OperatorVendRequest request, CancellationToken cancellationToken);
}
