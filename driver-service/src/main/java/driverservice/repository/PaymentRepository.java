package driverservice.repository;

import driverservice.model.Payment;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

public interface PaymentRepository {

    Optional<Payment> findById(UUID id);

    List<Payment> findByReservationId(UUID reservationId);

    /**
     * Saves the payment. A COMPLETED payment also marks the reservation CONFIRMED
     * in the same transaction (409 CONFLICT if it was already paid).
     */
    Payment save(Payment payment);
}
