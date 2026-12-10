package fsp.driverFrontend;

import com.fasterxml.jackson.core.type.TypeReference;
import com.fasterxml.jackson.databind.DeserializationFeature;
import com.fasterxml.jackson.databind.JavaType;
import com.fasterxml.jackson.databind.JsonNode;
import com.fasterxml.jackson.databind.ObjectMapper;
import com.fasterxml.jackson.databind.SerializationFeature;
import com.fasterxml.jackson.datatype.jsr310.JavaTimeModule;

import java.net.ConnectException;
import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import java.net.http.HttpTimeoutException;
import java.time.Duration;
import java.time.OffsetDateTime;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.UUID;

/**
 * REST client of the driver desktop app (presentation tier).
 * It talks only to the Java Parking application server (application tier),
 * which gets the data from the C# Data Service (data tier).
 */
public final class ApiClient {

    /** The Java Parking application server. */
    private static final String SERVER_URL = "http://localhost:9090";

    private static final HttpClient CLIENT = HttpClient.newBuilder()
            .connectTimeout(Duration.ofSeconds(3))
            .build();

    private static final ObjectMapper JSON = new ObjectMapper()
            .registerModule(new JavaTimeModule())
            .disable(SerializationFeature.WRITE_DATES_AS_TIMESTAMPS)
            .disable(DeserializationFeature.FAIL_ON_UNKNOWN_PROPERTIES);

    private ApiClient() {
    }

    /** Thrown when the server answers with an error; the message can be shown to the driver. */
    public static class ApiException extends RuntimeException {
        public ApiException(String message) {
            super(message);
        }
    }

    // ------------------------------------------------------------ use case 3: login and register

    public static ApiModels.DriverProfile login(String email, String password) {
        return post("/api/login", Map.of("email", email, "password", password), ApiModels.DriverProfile.class);
    }

    public static ApiModels.DriverProfile register(String firstName, String lastName, String email,
                                                   String password, String licensePlate) {
        Map<String, Object> body = new HashMap<>();
        body.put("email", email);
        body.put("password", password);
        body.put("firstName", firstName);
        body.put("lastName", lastName);
        body.put("licensePlate", licensePlate);
        body.put("countryCode", "DK");
        return post("/api/drivers/register", body, ApiModels.DriverProfile.class);
    }

    // ------------------------------------------------------------ use case 1: search parking

    public static List<ApiModels.Facility> getNearbyFacilities(double latitude, double longitude) {
        return get("/api/facilities?lat=" + latitude + "&lng=" + longitude,
                new TypeReference<List<ApiModels.Facility>>() {});
    }

    /** status is optional, e.g. "AVAILABLE"; null returns all spots of the facility. */
    public static List<ApiModels.Spot> getSpots(UUID facilityId, String status) {
        String query = status == null ? "" : "?status=" + status;
        return get("/api/facilities/" + facilityId + "/spots" + query,
                new TypeReference<List<ApiModels.Spot>>() {});
    }

    // ------------------------------------------------------------ use cases 2 and 6: reserve and cancel

    public static ApiModels.Reservation reserve(UUID driverId, UUID spotId, UUID vehicleId,
                                                OffsetDateTime startTime, int hours) {
        Map<String, Object> body = new HashMap<>();
        body.put("driverId", driverId);
        body.put("spotId", spotId);
        body.put("vehicleId", vehicleId);
        body.put("startTime", startTime);
        body.put("durationHours", hours);
        return post("/api/reservations", body, ApiModels.Reservation.class);
    }

    public static List<ApiModels.Reservation> getReservations(UUID driverId) {
        return get("/api/drivers/" + driverId + "/reservations",
                new TypeReference<List<ApiModels.Reservation>>() {});
    }

    public static ApiModels.Reservation cancelReservation(UUID reservationId) {
        return send(HttpRequest.newBuilder(uri("/api/reservations/" + reservationId + "/cancel"))
                .PUT(HttpRequest.BodyPublishers.noBody()), JSON.constructType(ApiModels.Reservation.class));
    }

    // ------------------------------------------------------------ use case 4: pay

    public static ApiModels.Payment pay(UUID reservationId, String paymentMethod, String cardNumber) {
        Map<String, Object> body = new HashMap<>();
        body.put("reservationId", reservationId);
        body.put("paymentMethod", paymentMethod);
        body.put("cardNumber", cardNumber);
        return post("/api/payments", body, ApiModels.Payment.class);
    }

    // ------------------------------------------------------------ use case 5: notifications

    public static List<ApiModels.Notification> getNotifications(UUID driverId) {
        return get("/api/drivers/" + driverId + "/notifications",
                new TypeReference<List<ApiModels.Notification>>() {});
    }

    // ------------------------------------------------------------ HTTP helpers

    private static <T> T get(String path, TypeReference<T> type) {
        return send(HttpRequest.newBuilder(uri(path)).GET(), JSON.getTypeFactory().constructType(type));
    }

    private static <T> T post(String path, Object body, Class<T> type) {
        return send(HttpRequest.newBuilder(uri(path))
                .header("Content-Type", "application/json")
                .POST(HttpRequest.BodyPublishers.ofString(toJson(body))), JSON.constructType(type));
    }

    private static <T> T send(HttpRequest.Builder builder, JavaType type) {
        try {
            HttpResponse<String> response = CLIENT.send(
                    builder.timeout(Duration.ofSeconds(10)).build(),
                    HttpResponse.BodyHandlers.ofString());

            if (response.statusCode() >= 200 && response.statusCode() < 300) {
                return JSON.readValue(response.body(), type);
            }
            throw new ApiException(errorMessage(response));
        } catch (ApiException e) {
            throw e;
        } catch (ConnectException | HttpTimeoutException e) {
            throw new ApiException("Cannot reach the parking server. Please make sure it is running.");
        } catch (InterruptedException e) {
            Thread.currentThread().interrupt();
            throw new ApiException("The request was interrupted.");
        } catch (Exception e) {
            throw new ApiException("Unexpected error: " + e.getMessage());
        }
    }

    /** Spring Boot sends errors as JSON with a "message" field. */
    private static String errorMessage(HttpResponse<String> response) {
        try {
            JsonNode node = JSON.readTree(response.body());
            if (node != null && node.hasNonNull("message") && !node.get("message").asText().isBlank()) {
                return node.get("message").asText();
            }
        } catch (Exception ignored) {
            // not JSON - fall through
        }
        return "Server error (HTTP " + response.statusCode() + ")";
    }

    private static URI uri(String path) {
        return URI.create(SERVER_URL + path);
    }

    private static String toJson(Object body) {
        try {
            return JSON.writeValueAsString(body);
        } catch (Exception e) {
            throw new ApiException("Could not prepare the request: " + e.getMessage());
        }
    }
}
