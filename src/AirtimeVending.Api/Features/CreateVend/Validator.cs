using FluentValidation;

namespace AirtimeVending.Features.Vends.CreateVend;

public sealed class CreateVendValidator : AbstractValidator<CreateVendCommand>
{
    public CreateVendValidator()
    {
        RuleFor(x => x.ClientReference)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Msisdn)
            .NotEmpty()
            .MaximumLength(20);

        RuleFor(x => x.Network)
            .NotEmpty()
            .MaximumLength(20);

        RuleFor(x => x.AmountMinor)
            .GreaterThan(0);
    }
}
