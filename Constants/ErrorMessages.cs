namespace OjtMonitoringSystem.Constants;

/// <summary>
/// Single source of truth for user-facing error messages (FSD Section 9.2).
/// Never hard-code these strings elsewhere: reference them from here so every
/// screen shows identical wording. Do not change the text without updating the FSD.
/// </summary>
public static class ErrorMessages
{
    // ---- Authentication (MS-001) ----

    /// <summary>E-001: Wrong email or password. Never say which one is wrong.</summary>
    public const string InvalidCredentials = "Invalid email or password.";

    /// <summary>E-002: 5 failed login attempts (locked for 15 minutes).</summary>
    public const string AccountLocked =
        "Your account is locked due to too many failed attempts. Please try again in 15 minutes.";

    // ---- General validation ----

    /// <summary>E-003: Required field empty. Use <see cref="Required"/> to fill in the field name.</summary>
    public const string RequiredTemplate = "{Field} is required.";

    /// <summary>E-003: Builds "{Field} is required." for a given field name.</summary>
    public static string Required(string field) => RequiredTemplate.Replace("{Field}", field);

    // ---- Accounts (MS-002) ----

    /// <summary>E-004: Duplicate email on account creation or edit.</summary>
    public const string EmailAlreadyRegistered = "This email address is already registered.";

    // ---- Time logs (MS-005) ----

    /// <summary>E-005: Time out is earlier than or equal to time in.</summary>
    public const string TimeOutNotAfterTimeIn = "Time out must be later than time in.";

    /// <summary>E-006: Log date is in the future.</summary>
    public const string FutureLogDate = "You cannot file a time log for a future date.";

    /// <summary>E-007: A log already exists for that date and placement.</summary>
    public const string DuplicateLogDate = "A time log for this date already exists.";

    /// <summary>E-011: Net hours above 12.</summary>
    public const string DailyHoursExceeded = "Daily hours cannot exceed 12.";

    /// <summary>E-012: Log date is outside the placement start and end dates.</summary>
    public const string LogDateOutsidePlacement = "The log date is outside your placement period.";

    // ---- Placements (MS-003) ----

    /// <summary>E-008: The student already has an Active placement.</summary>
    public const string StudentAlreadyHasActivePlacement = "This student already has an active placement.";

    // ---- Review (MS-006) ----

    /// <summary>E-009: Supervisor rejected a log without remarks.</summary>
    public const string RemarksRequiredOnReject = "Remarks are required when rejecting or adjusting a time log.";

    /// <summary>E-010: Attempt to edit an Approved log.</summary>
    public const string ApprovedLogLocked = "This log is already approved and can no longer be edited or adjusted.";

    // ---- Authorization and system ----

    /// <summary>E-013: Shown on the Access Denied page.</summary>
    public const string AccessDenied = "You do not have permission to access this page.";

    /// <summary>E-014: Unexpected server error.</summary>
    public const string UnexpectedError = "Something went wrong. Please try again later.";

    // ---- Capacity (FSD 9.1) ----

    /// <summary>E-015: 50 active students reached. Keep in sync with the student limit constant.</summary>
    public const string StudentCapacityReached = "The maximum of 50 active students has been reached.";

    /// <summary>E-016: 50 companies reached. Keep in sync with the company limit constant.</summary>
    public const string CompanyCapacityReached = "The maximum of 50 companies has been reached.";

    public const string ClockInOutsidePlacement = "You cannot clock in outside your placement period.";   // E-009
public const string AlreadyClockedIn = "You are already clocked in. Please clock out first.";          // E-014
public const string NotClockedIn = "You are not clocked in.";                                       // E-015
}
