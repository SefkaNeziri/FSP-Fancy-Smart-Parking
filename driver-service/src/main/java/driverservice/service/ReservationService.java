package driverservice.service;

import driverservice.dto.ReservationRequest;
import driverservice.model.ParkingFacility;
import driverservice.model.ParkingSpot;
import driverservice.model.Payment;
import driverservice.model.Reservation;
import driverservice.model.Vehicle;
import driverservice.repository.ParkingSpotRepository;
import driverservice.repository.PaymentRepository;
import driverservice.repository.ReservationRepository;
import driverservice.repository.VehicleRepository;
import org.springframework.http.HttpStatus;
import org.springframework.scheduling.annotation.Scheduled;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.web.server.ResponseStatusException;

import java.math.BigDecimal;
import java.time.Duration;
import java.time.OffsetDateTime;
import java.util.List;
import java.util.UUID;

/**
 * Use case 2: Reserve a parking spot
 * Use case 6: Cancel a reservation
 */
@Service
public class ReservationService {

    /** Unpaid reservations are cancelled after this many minutes. */
    private static final long PAYMENT_TIMEOUT_MINUTES = 15;

    private final ReservationRepository reservationRepository;
    private final ParkingSpotRepository spotRepository;
    private final PaymentRepository paymentRepository;
    private final ParkingService parkingService;
    private final DriverService driverService;
    private final NotificationService notificationService;
    private final VehicleRepository vehicleRepository;

    public ReservationService(ReservationRepository reservationRepository,
                              ParkingSpotRepository spotRepository,
                              PaymentRepository paymentRepository,
                              ParkingService parkingService,
                              DriverService driverService,
                              NotificationService notificationService,
                              VehicleRepository vehicleRepository) {
        this.reservationRepository = reservationRepository;
        this.spotRepository = spotRepository;
        this.paymentRepository = paymentRepository;
        this.parkingService = parkingService;
        this.driverService = driverService;
        this.notificationService = notificationService;
        this.vehicleRepository = vehicleRepository;
    }

    /**
     * @Transactional = everything happens in one DB transaction:
     * either the reservation is created AND the spot is locked, or nothing happens.
     */
    @Transactional
    public Reservation create(ReservationRequest request) {
        driverService.getDriver(request.driverId()); // driver must exist
        if (request.durationHours() <= 0) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Duration must be at least 1 hour");
        }
        if (request.startTime() == null) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Start time is required");
        }
        // the vehicle must exist and belong to this driver
        if (request.vehicleId() == null) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Vehicle is required");
        }
        Vehicle vehicle = vehicleRepository.findById(request.vehicleId())
                .orElseThrow(() -> new ResponseStatusException(HttpStatus.NOT_FOUND, "Vehicle not found"));
        if (!request.driverId().equals(vehicle.getDriverId())) {
            throw new ResponseStatusException(HttpStatus.FORBIDDEN, "Vehicle does not belong to this driver");
        }

        // 1. lock the spot row (other requests for this spot wait here until we commit)
        ParkingSpot spot = spotRepository.findByIdForUpdate(request.spotId())
                .orElseThrow(() -> new ResponseStatusException(HttpStatus.NOT_FOUND, "Spot not found"));
        if (!"AVAILABLE".equals(spot.getCurrentStatus())) {
            throw new ResponseStatusException(HttpStatus.CONFLICT, "Spot is not available");
        }

        // 1b. prevent double booking: no other reservation may overlap this time period
        OffsetDateTime start = request.startTime();
        OffsetDateTime end = start.plusHours(request.durationHours());
        if (reservationRepository.existsBySpotIdAndStatusInAndStartTimeLessThanAndEndTimeGreaterThan(
                spot.getId(), List.of("PENDING_PAYMENT", "CONFIRMED", "ACTIVE"), end, start)) {
            throw new ResponseStatusException(HttpStatus.CONFLICT, "Spot is already booked for this time");
        }

        // 2. calculate price = hourly rate * hours
        ParkingFacility facility = parkingService.getFacilityEntity(spot.getFacilityId());
        BigDecimal price = facility.getHourlyRate().multiply(BigDecimal.valueOf(request.durationHours()));

        // 3. create the reservation
        Reservation reservation = new Reservation();
        reservation.setDriverId(request.driverId());
        reservation.setSpotId(spot.getId());
        reservation.setVehicleId(request.vehicleId());
        reservation.setStartTime(start);
        reservation.setEndTime(end);
        reservation.setTotalPrice(price);
        reservation.setStatus("PENDING_PAYMENT");
        reservation = reservationRepository.save(reservation);

        // 4. lock the spot -> nobody else can book it
        spot.setCurrentStatus("RESERVED");
        spotRepository.save(spot);

        // 5. notify the driver (use case 5, trigger A)
        notificationService.send(request.driverId(), reservation.getId(), "Reservation successful",
                "Spot " + spot.getSpotNumber() + " at " + facility.getName() + " is reserved. Price: " + price,
                "RESERVATION_CONFIRMATION");

        return reservation;
    }

    @Transactional
    public Reservation cancel(UUID reservationId) {
        Reservation reservation = getById(reservationId);
        if ("CANCELLED".equals(reservation.getStatus()) || "COMPLETED".equals(reservation.getStatus())) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Reservation cannot be cancelled");
        }

        // 1. reservation -> CANCELLED
        reservation.setStatus("CANCELLED");
        reservationRepository.save(reservation);

        // 2. spot -> AVAILABLE again
        spotRepository.findById(reservation.getSpotId()).ifPresent(spot -> {
            spot.setCurrentStatus("AVAILABLE");
            spotRepository.save(spot);
        });

        // 3. if it was paid -> refund
        boolean refunded = false;
        for (Payment p : paymentRepository.findByReservationId(reservationId)) {
            if ("COMPLETED".equals(p.getPaymentStatus())) {
                p.setPaymentStatus("REFUNDED");
                paymentRepository.save(p);
                refunded = true;
            }
        }

        // 4. notify the driver
        notificationService.send(reservation.getDriverId(), reservationId, "Reservation cancelled",
                refunded ? "Your reservation was cancelled and the payment will be refunded."
                         : "Your reservation was cancelled.",
                "CANCELLATION");

        return reservation;
    }

    public Reservation getById(UUID reservationId) {
        return reservationRepository.findById(reservationId)
                .orElseThrow(() -> new ResponseStatusException(HttpStatus.NOT_FOUND, "Reservation not found"));
    }

    public List<Reservation> getForDriver(UUID driverId) {
        return reservationRepository.findByDriverId(driverId);
    }

    /** Use case 5, trigger B: how many minutes are left on the reservation */
    public long minutesLeft(UUID reservationId) {
        Reservation reservation = getById(reservationId);
        long minutes = Duration.between(OffsetDateTime.now(), reservation.getEndTime()).toMinutes();
        return Math.max(minutes, 0);
    }

    public void save(Reservation reservation) {
        reservationRepository.save(reservation);
    }

    /**
     * Runs every minute and moves reservations through their life cycle:
     * - CONFIRMED and start time reached          -> ACTIVE
     * - CONFIRMED/ACTIVE and end time passed      -> COMPLETED, spot AVAILABLE again
     * - PENDING_PAYMENT not paid within 15 minutes -> CANCELLED, spot AVAILABLE again
     */
    @Scheduled(fixedRate = 60000)
    @Transactional
    public void updateReservationStatuses() {
        OffsetDateTime now = OffsetDateTime.now();

        for (Reservation r : reservationRepository.findByStatusIn(List.of("CONFIRMED", "ACTIVE"))) {
            if (!r.getEndTime().isAfter(now)) {
                r.setStatus("COMPLETED");
                reservationRepository.save(r);
                releaseSpot(r.getSpotId());
            } else if ("CONFIRMED".equals(r.getStatus()) && !r.getStartTime().isAfter(now)) {
                r.setStatus("ACTIVE");
                reservationRepository.save(r);
            }
        }

        OffsetDateTime paymentDeadline = now.minusMinutes(PAYMENT_TIMEOUT_MINUTES);
        for (Reservation r : reservationRepository.findByStatusIn(List.of("PENDING_PAYMENT"))) {
            if (r.getCreatedAt() != null && r.getCreatedAt().isBefore(paymentDeadline)) {
                r.setStatus("CANCELLED");
                reservationRepository.save(r);
                releaseSpot(r.getSpotId());
                notificationService.send(r.getDriverId(), r.getId(), "Reservation expired",
                        "Your reservation was cancelled because it was not paid within "
                                + PAYMENT_TIMEOUT_MINUTES + " minutes.",
                        "CANCELLATION");
            }
        }
    }

    /** Spot goes back to AVAILABLE, but only if it is still RESERVED (staff may have marked it OCCUPIED). */
    private void releaseSpot(UUID spotId) {
        spotRepository.findById(spotId).ifPresent(spot -> {
            if ("RESERVED".equals(spot.getCurrentStatus())) {
                spot.setCurrentStatus("AVAILABLE");
                spotRepository.save(spot);
            }
        });
    }
}
