package driverservice.admin;

import driverservice.grpc.FacilityMessage;
import driverservice.grpc.IdRequest;
import driverservice.grpc.ListSpotsRequest;
import driverservice.grpc.SetUserActiveRequest;
import driverservice.grpc.SpotMessage;
import driverservice.grpc.UserMessage;
import driverservice.grpc.admin.AdminFacility;
import driverservice.grpc.admin.AdminSpot;
import driverservice.grpc.admin.AdminUser;
import driverservice.repository.grpc.DataServiceClient;
import com.google.protobuf.Empty;
import io.grpc.Status;
import org.springframework.stereotype.Service;

import java.math.BigDecimal;
import java.math.RoundingMode;
import java.util.List;
import java.util.Optional;
import java.util.Set;

/**
 * Admin use cases (10 users, 11 prices, 12 spots) of the Parking application server.
 * Called by the Admin backend service over gRPC (see AdminGrpcService). Checks the business
 * rules and stores the data through the Data service, like every other use case of this server.
 * Errors are gRPC status codes; the Admin backend turns them into HTTP codes for the website.
 */
@Service
public class AdminParkingService {

    private static final Set<String> SPOT_STATUSES = Set.of("AVAILABLE", "RESERVED", "OCCUPIED", "OUT_OF_SERVICE");

    private final DataServiceClient data;

    public AdminParkingService(DataServiceClient data) {
        this.data = data;
    }

    // ------------------------------------------------------------ users

    public List<AdminUser> listUsers() {
        return data.users().listUsers(Empty.getDefaultInstance()).getUsersList().stream()
                .map(AdminParkingService::toAdmin)
                .toList();
    }

    public AdminUser setUserActive(String id, boolean active) {
        requireText(id, "User id is required");
        UserMessage user = data.users().setUserActive(
                SetUserActiveRequest.newBuilder().setId(id).setIsActive(active).build());
        return toAdmin(user);
    }

    // ------------------------------------------------------------ facilities and prices

    public List<AdminFacility> listFacilities() {
        return data.facilities().listFacilities(Empty.getDefaultInstance()).getFacilitiesList().stream()
                .map(AdminParkingService::toAdmin)
                .toList();
    }

    public AdminFacility createFacility(AdminFacility facility) {
        requireText(facility.getName(), "Name is required");
        requireText(facility.getAddress(), "Address is required");
        String rate = money(facility.getHourlyRate());
        if (findFacilityByName(facility.getName()).isPresent()) {
            throw Status.ALREADY_EXISTS
                    .withDescription("Facility '" + facility.getName().trim() + "' already exists")
                    .asRuntimeException();
        }
        FacilityMessage created = data.facilities().createFacility(FacilityMessage.newBuilder()
                .setName(facility.getName().trim())
                .setAddress(facility.getAddress().trim())
                .setLatitude(facility.getLatitude())
                .setLongitude(facility.getLongitude())
                .setHourlyRate(rate)
                .build());
        return toAdmin(created);
    }

    /** Renames a facility and/or changes its hourly price. */
    public AdminFacility updateFacility(AdminFacility facility) {
        requireText(facility.getId(), "Facility id is required");
        requireText(facility.getName(), "Facility name is required");
        String rate = money(facility.getHourlyRate());
        FacilityMessage current = data.facilities().getFacilityById(IdRequest.newBuilder().setId(facility.getId()).build());
        Optional<FacilityMessage> sameName = findFacilityByName(facility.getName());
        if (sameName.isPresent() && !sameName.get().getId().equals(current.getId())) {
            throw Status.ALREADY_EXISTS
                    .withDescription("Facility '" + facility.getName().trim() + "' already exists")
                    .asRuntimeException();
        }
        FacilityMessage.Builder updated = current.toBuilder()
                .setName(facility.getName().trim())
                .setHourlyRate(rate);
        if (!facility.getAddress().isBlank()) {
            updated.setAddress(facility.getAddress().trim());
        }
        return toAdmin(data.facilities().updateFacility(updated.build()));
    }

    public AdminFacility setFacilityPrice(String facilityName, String hourlyRate) {
        requireText(facilityName, "Facility name is required");
        String rate = money(hourlyRate);
        FacilityMessage facility = getFacilityByName(facilityName);
        return toAdmin(data.facilities().updateFacility(facility.toBuilder().setHourlyRate(rate).build()));
    }

    // ------------------------------------------------------------ spots

    public List<AdminSpot> listSpots() {
        return data.spots().listSpots(ListSpotsRequest.getDefaultInstance()).getSpotsList().stream()
                .map(AdminParkingService::toAdmin)
                .toList();
    }

    public AdminSpot createSpot(AdminSpot spot) {
        return toAdmin(data.spots().createSpot(toSpotMessage(spot).build()));
    }

    public AdminSpot updateSpot(AdminSpot spot) {
        requireText(spot.getId(), "Spot id is required");
        return toAdmin(data.spots().updateSpot(toSpotMessage(spot).setId(spot.getId()).build()));
    }

    /** A spot that has reservations cannot be deleted (FAILED_PRECONDITION from the Data service). */
    public void deleteSpot(String id) {
        requireText(id, "Spot id is required");
        data.spots().deleteSpot(IdRequest.newBuilder().setId(id).build());
    }

    private SpotMessage.Builder toSpotMessage(AdminSpot spot) {
        requireText(spot.getSpotNumber(), "Spot number is required");
        String status = spot.getStatus().isBlank() ? "AVAILABLE" : spot.getStatus().trim().toUpperCase();
        if (!SPOT_STATUSES.contains(status)) {
            throw Status.INVALID_ARGUMENT.withDescription("Unknown spot status '" + spot.getStatus() + "'")
                    .asRuntimeException();
        }
        FacilityMessage facility = getFacilityByName(spot.getFacilityName());
        return SpotMessage.newBuilder()
                .setFacilityId(facility.getId())
                .setSpotNumber(spot.getSpotNumber().trim())
                .setCurrentStatus(status)
                .setIsAccessible(spot.getIsAccessible());
    }

    // ------------------------------------------------------------ helpers

    private Optional<FacilityMessage> findFacilityByName(String name) {
        String wanted = name == null ? "" : name.trim();
        return data.facilities().listFacilities(Empty.getDefaultInstance()).getFacilitiesList().stream()
                .filter(f -> f.getName().trim().equalsIgnoreCase(wanted))
                .findFirst();
    }

    private FacilityMessage getFacilityByName(String name) {
        requireText(name, "Facility name is required");
        return findFacilityByName(name).orElseThrow(() -> Status.NOT_FOUND
                .withDescription("Facility '" + name.trim() + "' does not exist. Create the facility first.")
                .asRuntimeException());
    }

    /** Checks a price: a number, not negative, stored with 2 decimals. */
    private static String money(String value) {
        try {
            BigDecimal amount = new BigDecimal(value.trim());
            if (amount.signum() < 0) {
                throw Status.INVALID_ARGUMENT.withDescription("Price cannot be negative").asRuntimeException();
            }
            return amount.setScale(2, RoundingMode.HALF_UP).toPlainString();
        } catch (NumberFormatException e) {
            throw Status.INVALID_ARGUMENT.withDescription("Price must be a number").asRuntimeException();
        }
    }

    private static void requireText(String value, String message) {
        if (value == null || value.isBlank()) {
            throw Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
        }
    }

    private static AdminUser toAdmin(UserMessage u) {
        return AdminUser.newBuilder()
                .setId(u.getId())
                .setEmail(u.getEmail())
                .setFirstName(u.getFirstName())
                .setLastName(u.getLastName())
                .setRole(u.getRole())
                .setIsActive(u.getIsActive())
                .build();
    }

    private static AdminFacility toAdmin(FacilityMessage f) {
        return AdminFacility.newBuilder()
                .setId(f.getId())
                .setName(f.getName())
                .setAddress(f.getAddress())
                .setLatitude(f.getLatitude())
                .setLongitude(f.getLongitude())
                .setHourlyRate(f.getHourlyRate())
                .build();
    }

    private static AdminSpot toAdmin(SpotMessage s) {
        return AdminSpot.newBuilder()
                .setId(s.getId())
                .setFacilityName(s.getFacilityName())
                .setSpotNumber(s.getSpotNumber())
                .setStatus(s.getCurrentStatus())
                .setIsAccessible(s.getIsAccessible())
                .build();
    }
}
