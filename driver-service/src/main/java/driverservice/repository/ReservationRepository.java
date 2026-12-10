package driverservice.repository;

import driverservice.model.Reservation;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

public interface ReservationRepository {

    Optional<Reservation> findById(UUID id);

    List<Reservation> findByDriverId(UUID driverId);

    // e.g. statuses = [PENDING_PAYMENT, CONFIRMED, ACTIVE] -> "active" reservations
    List<Reservation> findByDriverIdAndStatusIn(UUID driverId, List<String> statuses);

    List<Reservation> findByStatusIn(List<String> statuses);

    /** The confirmed reservation that covers the current time on this spot (used by the staff app). */
    Optional<Reservation> findActiveForSpot(UUID spotId);

    /**
     * Locks the spot (AVAILABLE -> RESERVED) and saves the reservation in one transaction.
     * Throws 409 CONFLICT if somebody else reserved the spot first (no double booking).
     */
    Reservation createAndLockSpot(Reservation reservation);

    /** Cancels the reservation, frees the spot and refunds completed payments in one transaction. */
    CancelResult cancel(UUID reservationId);

    record CancelResult(Reservation reservation, boolean refunded) {
    }
}
