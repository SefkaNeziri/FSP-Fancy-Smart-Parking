namespace DataService.Data;

// One record per database table. Enum columns (status, type) are kept as their text value.

public sealed record User(
    Guid Id,
    string Email,
    string PasswordHash,
    string? FirstName,
    string? LastName,
    string? PhoneNumber,
    string Role,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record Vehicle(
    Guid Id,
    Guid DriverId,
    string LicensePlate,
    string? CountryCode,
    string? Brand,
    string? Model,
    bool IsDefault,
    DateTime CreatedAt);

public sealed record Facility(
    Guid Id,
    string Name,
    string Address,
    double Latitude,
    double Longitude,
    decimal HourlyRate,
    DateTime CreatedAt);

public sealed record Spot(
    Guid Id,
    Guid FacilityId,
    string SpotNumber,
    string CurrentStatus,
    bool IsAccessible,
    string? FacilityName);

public sealed record Reservation(
    Guid Id,
    Guid DriverId,
    Guid SpotId,
    Guid? VehicleId,
    DateTime StartTime,
    DateTime EndTime,
    decimal TotalPrice,
    string Status,
    DateTime CreatedAt);

public sealed record Payment(
    Guid Id,
    Guid ReservationId,
    decimal Amount,
    string PaymentMethod,
    string PaymentStatus,
    string? TransactionId,
    DateTime? PaidAt,
    DateTime CreatedAt);

public sealed record Notification(
    Guid Id,
    Guid DriverId,
    Guid? ReservationId,
    string Title,
    string Message,
    string Type,
    bool IsRead,
    DateTime CreatedAt);

public sealed record IllegalParkingReport(
    Guid Id,
    Guid SpotId,
    Guid? VehicleId,
    string CountryCode,
    string LicensePlate,
    string? Note,
    DateTime CreatedAt);
