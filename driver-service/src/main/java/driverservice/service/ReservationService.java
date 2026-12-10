package driverservice.service;

import driverservice.dto.ReservationRequest;
import driverservice.model.ParkingFacility;
import driverservice.model.ParkingSpot;
import driverservice.model.Reservation;
import driverservice.repository.ParkingSpotRepository;
import driverservice.repository.ReservationRepository;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Service;
import org.springframework.web.server.ResponseStatusException;

import java.math.BigDecimal;
import java.time.Duration;
import java.time.OffsetDateTime;
import java.util.List;
import java.util.UUID;

/**
 * Use case 2: Reserve a parking spot
 * Use case 6: Cancel a reservation
 *
 * The business rules (validation, price) are checked here. Saving the reservation and locking the
 * spot happen together in the Data Service, in one database transaction.
 */
@Service
public class ReservationService {

    private final ReservationRepository reservationRepository;
    private final ParkingSpotRepository spotRepository;
    private final ParkingService parkingService;
    private final DriverService driverService;
    private final NotificationService notificationService;

    public ReservationService(ReservationRepository reservationRepository,
                              ParkingSpotRepository spotRepository,
                              ParkingService parkingService,
                              DriverService driverService,
                              NotificationService notificationService) {
        this.reservationRepository = reservationRepository;
        this.spotRepository = spotRepository;
        this.parkingService = parkingService;
        this.driverService = driverService;
        this.notificationService = notificationService;
    }

    public Reservation create(ReservationRequest request) {
        driverService.getDriver(request.driverId()); // driver must exist
        if (request.durationHours() <= 0) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Duration must be at least 1 hour");
        }
        if (request.startTime() == null) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Start time is required");
        }

        // 1. verify the spot is still available (quick check with a clear error message)
        ParkingSpot spot = spotRepository.findById(request.spotId())
                .orElseThrow(() -> new ResponseStatusException(HttpStatus.NOT_FOUND, "Spot not found"));
        if (!"AVAILABLE".equals(spot.getCurrentStatus())) {
            throw new ResponseStatusException(HttpStatus.CONFLICT, "Spot is not available");
        }

        // 2. calculate price = hourly rate * hours
        ParkingFacility facility = parkingService.getFacilityEntity(spot.getFacilityId());
        BigDecimal price = facility.getHourlyRate().multiply(BigDecimal.valueOf(request.durationHours()));

        // 3. create the reservation
        Reservation reservation = new Reservation();
        reservation.setDriverId(request.driverId());
        reservation.setSpotId(spot.getId());
        reservation.setVehicleId(request.vehicleId());
        reservation.setStartTime(request.startTime());
        reservation.setEndTime(request.startTime().plusHours(request.durationHours()));
        reservation.setTotalPrice(price);
        reservation.setStatus("PENDING_PAYMENT");

        // 4. save it and lock the spot in ONE transaction in the Data Service.
        //    If another driver was faster, the Data Service refuses and we answer 409 CONFLICT.
        reservation = reservationRepository.createAndLockSpot(reservation);

        // 5. notify the driver (use case 5, trigger A)
        notificationService.send(request.driverId(), reservation.getId(), "Reservation successful",
                "Spot " + spot.getSpotNumber() + " at " + facility.getName() + " is reserved. Price: " + price,
                "RESERVATION_CONFIRMATION");

        return reservation;
    }

    public Reservation cancel(UUID reservationId) {
        Reservation reservation = getById(reservationId);
        if ("CANCELLED".equals(reservation.getStatus()) || "COMPLETED".equals(reservation.getStatus())) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Reservation cannot be cancelled");
        }

        // reservation -> CANCELLED, spot -> AVAILABLE, paid -> REFUNDED (one transaction in the Data Service)
        ReservationRepository.CancelResult result = reservationRepository.cancel(reservationId);

        // notify the driver
        notificationService.send(reservation.getDriverId(), reservationId, "Reservation cancelled",
                result.refunded() ? "Your reservation was cancelled and the payment will be refunded."
                                  : "Your reservation was cancelled.",
                "CANCELLATION");

        return result.reservation();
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
}
