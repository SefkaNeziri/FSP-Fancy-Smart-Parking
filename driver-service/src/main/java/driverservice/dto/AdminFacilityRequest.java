package driverservice.dto;

import java.math.BigDecimal;

/** Data for creating or changing a parking facility and its hourly price (use case 11). */
public record AdminFacilityRequest(
        String name,
        String address,
        Double latitude,
        Double longitude,
        BigDecimal hourlyRate
) {
}
