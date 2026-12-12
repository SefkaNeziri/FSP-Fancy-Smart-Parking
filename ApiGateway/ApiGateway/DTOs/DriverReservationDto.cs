namespace ApiGateway.DTOs;

public class DriverReservationDto
{
    public Guid Id { get; set; }
    public Guid SpotId { get; set; }
    public string Status { get; set; } = "";
}