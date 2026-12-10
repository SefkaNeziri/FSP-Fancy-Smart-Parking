package driverservice.repository.grpc;

import driverservice.grpc.IdRequest;
import driverservice.model.Payment;
import driverservice.repository.PaymentRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

import static driverservice.repository.grpc.GrpcCalls.call;
import static driverservice.repository.grpc.GrpcCalls.find;

@Repository
public class GrpcPaymentRepository implements PaymentRepository {

    private final DataServiceClient dataService;

    public GrpcPaymentRepository(DataServiceClient dataService) {
        this.dataService = dataService;
    }

    @Override
    public Optional<Payment> findById(UUID id) {
        return find(() -> dataService.payments().getPaymentById(IdRequest.newBuilder().setId(id.toString()).build()))
                .map(GrpcMapper::toModel);
    }

    @Override
    public List<Payment> findByReservationId(UUID reservationId) {
        return call(() -> dataService.payments().listPaymentsByReservation(
                IdRequest.newBuilder().setId(reservationId.toString()).build()))
                .getPaymentsList().stream().map(GrpcMapper::toModel).toList();
    }

    @Override
    public Payment save(Payment payment) {
        return GrpcMapper.toModel(call(() -> dataService.payments().recordPayment(GrpcMapper.toMessage(payment))));
    }
}
