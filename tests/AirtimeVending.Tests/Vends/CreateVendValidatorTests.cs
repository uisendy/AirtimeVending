using AirtimeVending.Features.Vends.CreateVend;
using FluentValidation.TestHelper;

namespace AirtimeVending.Tests.Vends;

public sealed class CreateVendValidatorTests
{
    private readonly CreateVendValidator _validator = new();

    [Fact]
    public async Task Valid_command_has_no_validation_errors()
    {
        CreateVendCommand command = new("VALID-001", "08031234567", "MTN", 100_000);
        TestValidationResult<CreateVendCommand> result = await _validator.TestValidateAsync(command);
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Non_positive_amount_is_rejected(long amountMinor)
    {
        CreateVendCommand command = new("VALID-001", "08031234567", "MTN", amountMinor);
        TestValidationResult<CreateVendCommand> result = await _validator.TestValidateAsync(command);
        result.ShouldHaveValidationErrorFor(x => x.AmountMinor);
    }
    [Theory]
    [InlineData("", "08031234567", "MTN")]
    [InlineData("VALID-001", "", "MTN")]
    [InlineData("VALID-001", "08031234567", "")]
    public async Task Required_text_fields_are_rejected(string clientReference, string msisdn, string network)
    {
        CreateVendCommand command = new(clientReference, msisdn, network, 100_000);
        TestValidationResult<CreateVendCommand> result = await _validator.TestValidateAsync(command);
        Assert.True(result.Errors.Count > 0);
    }

    [Fact]
    public async Task Oversized_client_reference_is_rejected()
    {
        CreateVendCommand command = new(new string('R', 101), "08031234567", "MTN", 100_000);
        TestValidationResult<CreateVendCommand> result = await _validator.TestValidateAsync(command);
        result.ShouldHaveValidationErrorFor(x => x.ClientReference);
    }

}
