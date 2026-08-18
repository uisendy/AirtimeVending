namespace AirtimeVending.Application.Results;

public enum ErrorType
{
    None = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    BusinessRule = 4,
    ExternalFailure = 5,
    Unauthorized = 6,
    Unexpected = 7,
}
