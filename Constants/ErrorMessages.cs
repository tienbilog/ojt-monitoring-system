namespace OjtMonitoringSystem.Constants;

public static class ErrorMessages
{
    public const string InvalidCredentials = "Invalid email or password.";

    public const string AccountLocked =
        "Your account is locked due to too many failed attempts. Please try again in 15 minutes.";

    public const string RequiredTemplate = "{Field} is required.";

    public static string Required(string field) => RequiredTemplate.Replace("{Field}", field);

    public const string EmailAlreadyRegistered = "This email address is already registered.";
    public const string DuplicateLogDate = "A time log for this date already exists.";
    public const string StudentAlreadyHasActivePlacement = "This student already has an active placement.";
    public const string RemarksRequiredOnReject = "Remarks are required when rejecting or adjusting a time log.";
    public const string ApprovedLogLocked = "This log is already approved and can no longer be edited or adjusted.";
    public const string AccessDenied = "You do not have permission to access this page.";
    public const string UnexpectedError = "Something went wrong. Please try again later.";
    public const string StudentCapacityReached = "The maximum of 50 active students has been reached.";
    public const string CompanyCapacityReached = "The maximum of 50 companies has been reached.";
    public const string ClockInOutsidePlacement = "You cannot clock in outside your placement period.";   // E-009
public const string AlreadyClockedIn = "You are already clocked in. Please clock out first.";          // E-014
public const string NotClockedIn = "You are not clocked in.";                                       // E-015
}
