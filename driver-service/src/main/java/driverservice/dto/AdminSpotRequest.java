package driverservice.dto;

import java.util.UUID;

/** Data for creating or changing a parking spot (use case 12). status: AVAILABLE / RESERVED / OCCUPIED / UNAVAILABLE */
public record AdminSpotRequest(
        UUID facilityId,
        String spotNumber,
        String status,
        boolean accessible
) {
}
