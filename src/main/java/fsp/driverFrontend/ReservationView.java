package fsp.driverFrontend;

import java.time.Duration;
import java.time.ZoneId;
import java.time.format.DateTimeFormatter;
import java.util.HashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.UUID;
import java.util.stream.Collectors;

/** A reservation as shown in the lists (with facility name and spot number instead of ids). */
public record ReservationView(ApiModels.Reservation reservation, String spotLabel) {

    private static final DateTimeFormatter FORMAT = DateTimeFormatter.ofPattern("dd.MM.yyyy HH:mm");

    /** Loads the reservations of the logged-in driver from the server. */
    public static List<ReservationView> loadForCurrentDriver() {
        Map<UUID, String> labels = spotLabels();
        return ApiClient.getReservations(Session.driverId()).stream()
                .map(r -> new ReservationView(r, labels.getOrDefault(r.spotId(), "Unknown spot")))
                .collect(Collectors.toList());
    }

    /** spot id -> "City Center - Spot A1" */
    private static Map<UUID, String> spotLabels() {
        Map<UUID, String> labels = new HashMap<>();
        for (ApiModels.Facility facility : ApiClient.getNearbyFacilities(55.86, 9.85)) {
            for (ApiModels.Spot spot : ApiClient.getSpots(facility.id(), null)) {
                labels.put(spot.id(), facility.name() + " - Spot " + spot.spotNumber());
            }
        }
        return labels;
    }

    public long hours() {
        return Duration.between(reservation.startTime(), reservation.endTime()).toHours();
    }

    @Override
    public String toString() {
        return String.format(Locale.US, "%s | %s | %dh | %.2f DKK | %s",
                spotLabel,
                reservation.startTime().atZoneSameInstant(ZoneId.systemDefault()).format(FORMAT),
                hours(),
                reservation.totalPrice(),
                reservation.status());
    }
}
