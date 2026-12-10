package driverservice.service;

import driverservice.dto.AdminFacilityRequest;
import driverservice.dto.AdminSpotRequest;
import driverservice.dto.AdminSpotResponse;
import driverservice.dto.AdminUserResponse;
import driverservice.dto.LoginRequest;
import driverservice.model.ParkingFacility;
import driverservice.model.ParkingSpot;
import driverservice.model.User;
import driverservice.repository.ParkingFacilityRepository;
import driverservice.repository.ParkingSpotRepository;
import driverservice.repository.ReservationRepository;
import driverservice.repository.UserRepository;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.server.ResponseStatusException;

import java.math.BigDecimal;
import java.time.OffsetDateTime;
import java.util.Comparator;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.UUID;
import java.util.function.Function;
import java.util.stream.Collectors;

/**
 * Use cases 10, 11 and 12 for the admin website: user accounts, prices and parking spots.
 * The admin website reaches these through the C# API Gateway.
 */
@Service
public class AdminService {

    private static final Set<String> SPOT_STATUSES = Set.of("AVAILABLE", "RESERVED", "OCCUPIED", "UNAVAILABLE");

    private final UserRepository userRepository;
    private final ParkingFacilityRepository facilityRepository;
    private final ParkingSpotRepository spotRepository;
    private final ReservationRepository reservationRepository;
    private final PasswordHasher passwordHasher;

    public AdminService(UserRepository userRepository,
                        ParkingFacilityRepository facilityRepository,
                        ParkingSpotRepository spotRepository,
                        ReservationRepository reservationRepository,
                        PasswordHasher passwordHasher) {
        this.userRepository = userRepository;
        this.facilityRepository = facilityRepository;
        this.spotRepository = spotRepository;
        this.reservationRepository = reservationRepository;
        this.passwordHasher = passwordHasher;
    }

    // ------------------------------------------------------------ admin login

    /** Only active users with the role ADMIN may log in to the admin website. */
    public AdminUserResponse login(LoginRequest request) {
        User user = userRepository.findByEmail(request.email() == null ? "" : request.email().trim())
                .orElseThrow(() -> new ResponseStatusException(HttpStatus.UNAUTHORIZED, "Wrong email or password"));
        if (!passwordHasher.matches(request.password(), user.getPasswordHash()) || !"ADMIN".equals(user.getRole())) {
            throw new ResponseStatusException(HttpStatus.UNAUTHORIZED, "Wrong email or password");
        }
        if (!user.isActive()) {
            throw new ResponseStatusException(HttpStatus.FORBIDDEN, "This account is deactivated");
        }
        return new AdminUserResponse(user.getId(), user.getFirstName(), user.getLastName(),
                user.getEmail(), user.getRole(), user.isActive());
    }

    // ------------------------------------------------------------ use case 10: user accounts

    public List<AdminUserResponse> getUsers() {
        return userRepository.findAll().stream()
                .sorted(Comparator.comparing(User::getCreatedAt, Comparator.nullsLast(Comparator.naturalOrder())))
                .map(u -> new AdminUserResponse(u.getId(), u.getFirstName(), u.getLastName(),
                        u.getEmail(), u.getRole(), u.isActive()))
                .toList();
    }

    @Transactional
    public void setUserActive(UUID userId, boolean active) {
        User user = userRepository.findById(userId)
                .orElseThrow(() -> new ResponseStatusException(HttpStatus.NOT_FOUND, "User not found"));
        user.setActive(active);
        user.setUpdatedAt(OffsetDateTime.now());
        userRepository.save(user);
    }

    // ------------------------------------------------------------ use case 11: facilities and prices

    public List<ParkingFacility> getFacilities() {
        return facilityRepository.findAll().stream()
                .sorted(Comparator.comparing(ParkingFacility::getName, String.CASE_INSENSITIVE_ORDER))
                .toList();
    }

    @Transactional
    public ParkingFacility createFacility(AdminFacilityRequest request) {
        if (isBlank(request.name()) || isBlank(request.address())
                || request.latitude() == null || request.longitude() == null) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Name, address, latitude and longitude are required");
        }
        ParkingFacility facility = new ParkingFacility();
        facility.setName(request.name().trim());
        facility.setAddress(request.address().trim());
        facility.setLatitude(request.latitude());
        facility.setLongitude(request.longitude());
        facility.setHourlyRate(validPrice(request.hourlyRate()));
        return facilityRepository.save(facility);
    }

    /** Changes the name and/or hourly price of a facility. Fields that are null stay unchanged. */
    @Transactional
    public ParkingFacility updateFacility(UUID facilityId, AdminFacilityRequest request) {
        ParkingFacility facility = facilityRepository.findById(facilityId)
                .orElseThrow(() -> new ResponseStatusException(HttpStatus.NOT_FOUND, "Facility not found"));
        if (!isBlank(request.name())) {
            facility.setName(request.name().trim());
        }
        if (!isBlank(request.address())) {
            facility.setAddress(request.address().trim());
        }
        if (request.latitude() != null) {
            facility.setLatitude(request.latitude());
        }
        if (request.longitude() != null) {
            facility.setLongitude(request.longitude());
        }
        if (request.hourlyRate() != null) {
            facility.setHourlyRate(validPrice(request.hourlyRate()));
        }
        return facilityRepository.save(facility);
    }

    // ------------------------------------------------------------ use case 12: parking spots

    public List<AdminSpotResponse> getSpots() {
        Map<UUID, ParkingFacility> facilities = facilityRepository.findAll().stream()
                .collect(Collectors.toMap(ParkingFacility::getId, Function.identity()));
        return spotRepository.findAll().stream()
                .map(s -> toResponse(s, facilities.get(s.getFacilityId())))
                .sorted(Comparator.comparing(AdminSpotResponse::facilityName, Comparator.nullsLast(String.CASE_INSENSITIVE_ORDER))
                        .thenComparing(AdminSpotResponse::spotNumber))
                .toList();
    }

    @Transactional
    public AdminSpotResponse createSpot(AdminSpotRequest request) {
        ParkingSpot spot = new ParkingSpot();
        applySpot(spot, request);
        spot = spotRepository.save(spot);
        return toResponse(spot, facilityRepository.findById(spot.getFacilityId()).orElse(null));
    }

    @Transactional
    public AdminSpotResponse updateSpot(UUID spotId, AdminSpotRequest request) {
        ParkingSpot spot = spotRepository.findById(spotId)
                .orElseThrow(() -> new ResponseStatusException(HttpStatus.NOT_FOUND, "Spot not found"));
        applySpot(spot, request);
        spot = spotRepository.save(spot);
        return toResponse(spot, facilityRepository.findById(spot.getFacilityId()).orElse(null));
    }

    /** A spot with reservations cannot be deleted (it is part of the reservation history). */
    @Transactional
    public void deleteSpot(UUID spotId) {
        if (!spotRepository.existsById(spotId)) {
            throw new ResponseStatusException(HttpStatus.NOT_FOUND, "Spot not found");
        }
        if (reservationRepository.existsBySpotId(spotId)) {
            throw new ResponseStatusException(HttpStatus.CONFLICT,
                    "The spot has reservations and cannot be deleted. Set it to UNAVAILABLE instead.");
        }
        spotRepository.deleteById(spotId);
    }

    // ------------------------------------------------------------ helpers

    private void applySpot(ParkingSpot spot, AdminSpotRequest request) {
        if (request.facilityId() == null || !facilityRepository.existsById(request.facilityId())) {
            throw new ResponseStatusException(HttpStatus.NOT_FOUND, "Facility not found");
        }
        if (isBlank(request.spotNumber())) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Spot number is required");
        }
        String status = isBlank(request.status()) ? "AVAILABLE" : request.status().trim().toUpperCase();
        if (!SPOT_STATUSES.contains(status)) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Unknown spot status: " + request.status());
        }
        spot.setFacilityId(request.facilityId());
        spot.setSpotNumber(request.spotNumber().trim().toUpperCase());
        spot.setCurrentStatus(status);
        spot.setAccessible(request.accessible());
    }

    private static AdminSpotResponse toResponse(ParkingSpot spot, ParkingFacility facility) {
        return new AdminSpotResponse(spot.getId(), spot.getFacilityId(),
                facility == null ? null : facility.getName(),
                spot.getSpotNumber(), spot.getCurrentStatus(), spot.isAccessible());
    }

    private static BigDecimal validPrice(BigDecimal price) {
        if (price == null || price.signum() < 0) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Price must be 0 or more");
        }
        return price;
    }

    private static boolean isBlank(String value) {
        return value == null || value.isBlank();
    }
}
