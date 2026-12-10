using System.Globalization;
using DataService.Data;
using Fsp.Data.Grpc;
using Google.Protobuf.WellKnownTypes;

namespace DataService.Mapping;

/// <summary>
/// Converts between database records and gRPC messages.
/// Proto strings can never be null, so null values are sent as "" and read back as null.
/// </summary>
public static class ProtoMapper
{
    // ------------------------------------------------------------ value helpers

    public static Guid RequiredId(string value, string field) =>
        Guid.TryParse(value, out Guid id) ? id : throw new ArgumentException($"'{field}' must be a valid UUID");

    public static Guid? OptionalId(string value) =>
        string.IsNullOrWhiteSpace(value) ? null : RequiredId(value, "id");

    public static decimal Money(string value, string field) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount)
            ? amount
            : throw new ArgumentException($"'{field}' must be a decimal number");

    public static string Money(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    public static string Text(string? value) => value ?? "";

    public static string? NullIfEmpty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;

    public static string Id(Guid? value) => value?.ToString() ?? "";

    public static Timestamp Time(DateTime value) =>
        Timestamp.FromDateTime(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public static DateTime Time(Timestamp? value, string field) =>
        value?.ToDateTime() ?? throw new ArgumentException($"'{field}' is required");

    // ------------------------------------------------------------ users

    public static UserMessage ToMessage(User u) => new()
    {
        Id = u.Id.ToString(),
        Email = u.Email,
        PasswordHash = u.PasswordHash,
        FirstName = Text(u.FirstName),
        LastName = Text(u.LastName),
        PhoneNumber = Text(u.PhoneNumber),
        Role = u.Role,
        IsActive = u.IsActive,
        CreatedAt = Time(u.CreatedAt),
        UpdatedAt = Time(u.UpdatedAt)
    };

    public static User ToEntity(UserMessage m) => new(
        Guid.Empty, m.Email, m.PasswordHash,
        NullIfEmpty(m.FirstName), NullIfEmpty(m.LastName), NullIfEmpty(m.PhoneNumber),
        m.Role, true, DateTime.UtcNow, DateTime.UtcNow);

    // ------------------------------------------------------------ vehicles

    public static VehicleMessage ToMessage(Vehicle v) => new()
    {
        Id = v.Id.ToString(),
        DriverId = v.DriverId.ToString(),
        LicensePlate = v.LicensePlate,
        CountryCode = Text(v.CountryCode),
        Brand = Text(v.Brand),
        Model = Text(v.Model),
        IsDefault = v.IsDefault,
        CreatedAt = Time(v.CreatedAt)
    };

    public static Vehicle ToEntity(VehicleMessage m) => new(
        Guid.Empty,
        string.IsNullOrEmpty(m.DriverId) ? Guid.Empty : RequiredId(m.DriverId, "driver_id"),
        m.LicensePlate,
        NullIfEmpty(m.CountryCode), NullIfEmpty(m.Brand), NullIfEmpty(m.Model),
        m.IsDefault, DateTime.UtcNow);

    // ------------------------------------------------------------ facilities

    public static FacilityMessage ToMessage(Facility f) => new()
    {
        Id = f.Id.ToString(),
        Name = f.Name,
        Address = f.Address,
        Latitude = f.Latitude,
        Longitude = f.Longitude,
        HourlyRate = Money(f.HourlyRate),
        CreatedAt = Time(f.CreatedAt)
    };

    public static Facility ToEntity(FacilityMessage m) => new(
        OptionalId(m.Id) ?? Guid.Empty, m.Name, m.Address, m.Latitude, m.Longitude,
        Money(m.HourlyRate, "hourly_rate"), DateTime.UtcNow);

    // ------------------------------------------------------------ spots

    public static SpotMessage ToMessage(Spot s) => new()
    {
        Id = s.Id.ToString(),
        FacilityId = s.FacilityId.ToString(),
        SpotNumber = s.SpotNumber,
        CurrentStatus = s.CurrentStatus,
        IsAccessible = s.IsAccessible,
        FacilityName = Text(s.FacilityName)
    };

    public static Spot ToEntity(SpotMessage m) => new(
        OptionalId(m.Id) ?? Guid.Empty,
        RequiredId(m.FacilityId, "facility_id"),
        m.SpotNumber,
        string.IsNullOrWhiteSpace(m.CurrentStatus) ? "AVAILABLE" : m.CurrentStatus,
        m.IsAccessible,
        null);

    // ------------------------------------------------------------ reservations

    public static ReservationMessage ToMessage(Reservation r) => new()
    {
        Id = r.Id.ToString(),
        DriverId = r.DriverId.ToString(),
        SpotId = r.SpotId.ToString(),
        VehicleId = Id(r.VehicleId),
        StartTime = Time(r.StartTime),
        EndTime = Time(r.EndTime),
        TotalPrice = Money(r.TotalPrice),
        Status = r.Status,
        CreatedAt = Time(r.CreatedAt)
    };

    public static Reservation ToEntity(ReservationMessage m) => new(
        Guid.Empty,
        RequiredId(m.DriverId, "driver_id"),
        RequiredId(m.SpotId, "spot_id"),
        OptionalId(m.VehicleId),
        Time(m.StartTime, "start_time"),
        Time(m.EndTime, "end_time"),
        Money(m.TotalPrice, "total_price"),
        m.Status,
        DateTime.UtcNow);

    // ------------------------------------------------------------ payments

    public static PaymentMessage ToMessage(Payment p)
    {
        var message = new PaymentMessage
        {
            Id = p.Id.ToString(),
            ReservationId = p.ReservationId.ToString(),
            Amount = Money(p.Amount),
            PaymentMethod = p.PaymentMethod,
            PaymentStatus = p.PaymentStatus,
            TransactionId = Text(p.TransactionId),
            CreatedAt = Time(p.CreatedAt)
        };
        if (p.PaidAt is not null)
        {
            message.PaidAt = Time(p.PaidAt.Value);
        }
        return message;
    }

    public static Payment ToEntity(PaymentMessage m) => new(
        Guid.Empty,
        RequiredId(m.ReservationId, "reservation_id"),
        Money(m.Amount, "amount"),
        m.PaymentMethod,
        string.IsNullOrWhiteSpace(m.PaymentStatus) ? "PENDING" : m.PaymentStatus,
        NullIfEmpty(m.TransactionId),
        m.PaidAt?.ToDateTime(),
        DateTime.UtcNow);

    // ------------------------------------------------------------ notifications

    public static NotificationMessage ToMessage(Notification n) => new()
    {
        Id = n.Id.ToString(),
        DriverId = n.DriverId.ToString(),
        ReservationId = Id(n.ReservationId),
        Title = n.Title,
        Message = n.Message,
        Type = n.Type,
        IsRead = n.IsRead,
        CreatedAt = Time(n.CreatedAt)
    };

    public static Notification ToEntity(NotificationMessage m) => new(
        Guid.Empty,
        RequiredId(m.DriverId, "driver_id"),
        OptionalId(m.ReservationId),
        m.Title,
        m.Message,
        m.Type,
        false,
        DateTime.UtcNow);

    // ------------------------------------------------------------ illegal parking reports

    public static IllegalParkingReportMessage ToMessage(IllegalParkingReport r) => new()
    {
        Id = r.Id.ToString(),
        SpotId = r.SpotId.ToString(),
        VehicleId = Id(r.VehicleId),
        CountryCode = r.CountryCode,
        LicensePlate = r.LicensePlate,
        Note = Text(r.Note),
        CreatedAt = Time(r.CreatedAt)
    };

    public static IllegalParkingReport ToEntity(IllegalParkingReportMessage m) => new(
        Guid.Empty,
        RequiredId(m.SpotId, "spot_id"),
        OptionalId(m.VehicleId),
        m.CountryCode,
        m.LicensePlate,
        NullIfEmpty(m.Note),
        DateTime.UtcNow);
}
