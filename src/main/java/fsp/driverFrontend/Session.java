package fsp.driverFrontend;

import java.util.UUID;

/**
 * The driver who is logged in to the desktop app (replaces the old DemoData session).
 * The real data (reservations, payments, notifications) is always loaded from the server.
 */
public final class Session {

    private static ApiModels.DriverProfile profile;

    private Session() {
    }

    public static void start(ApiModels.DriverProfile driverProfile) {
        profile = driverProfile;
    }

    public static void logout() {
        profile = null;
    }

    public static UUID driverId() {
        return profile.driver().id();
    }

    public static String displayName() {
        if (profile == null) {
            return "";
        }
        ApiModels.Driver driver = profile.driver();
        String name = ((driver.firstName() == null ? "" : driver.firstName()) + " "
                + (driver.lastName() == null ? "" : driver.lastName())).trim();
        return name.isEmpty() ? driver.email() : name;
    }

    /** The default car of the driver (used for new reservations), or null if he has none. */
    public static UUID defaultVehicleId() {
        if (profile == null || profile.vehicles() == null || profile.vehicles().isEmpty()) {
            return null;
        }
        return profile.vehicles().stream()
                .filter(v -> Boolean.TRUE.equals(v.isDefault()))
                .findFirst()
                .orElse(profile.vehicles().get(0))
                .id();
    }
}
