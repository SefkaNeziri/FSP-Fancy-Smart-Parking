package driverservice.dto;

/** Body of PATCH /api/admin/users/{id}/status */
public record UserStatusRequest(boolean active) {
}
