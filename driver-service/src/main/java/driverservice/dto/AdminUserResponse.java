package driverservice.dto;

import java.util.UUID;

/** One user account in the admin website (use case 10). */
public record AdminUserResponse(
        UUID id,
        String firstName,
        String lastName,
        String email,
        String role,
        boolean active
) {
}
