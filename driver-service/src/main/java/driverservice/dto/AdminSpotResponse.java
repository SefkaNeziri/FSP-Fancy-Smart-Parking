package driverservice.dto;

import java.util.UUID;

/** One parking spot with the name of its facility (admin website list). */
public record AdminSpotResponse(
        UUID id,
        UUID facilityId,
        String facilityName,
        String spotNumber,
        String status,
        boolean accessible
) {
}
