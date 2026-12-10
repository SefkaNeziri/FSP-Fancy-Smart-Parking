package driverservice.repository.grpc;

import driverservice.grpc.CancelReservationReply;
import driverservice.grpc.IdRequest;
import driverservice.grpc.ListReservationsRequest;
import driverservice.model.Reservation;
import driverservice.repository.ReservationRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

import static driverservice.repository.grpc.GrpcCalls.call;
import static driverservice.repository.grpc.GrpcCalls.find;

@Repository
public class GrpcReservationRepository implements ReservationRepository {

    private final DataServiceClient dataService;

    public GrpcReservationRepository(DataServiceClient dataService) {
        this.dataService = dataService;
    }

    @Override
    public Optional<Reservation> findById(UUID id) {
        return find(() -> dataService.reservations().getReservationById(idRequest(id))).map(GrpcMapper::toModel);
    }

    @Override
    public List<Reservation> findByDriverId(UUID driverId) {
        return list(driverId, List.of());
    }

    @Override
    public List<Reservation> findByDriverIdAndStatusIn(UUID driverId, List<String> statuses) {
        return list(driverId, statuses);
    }

    @Override
    public List<Reservation> findByStatusIn(List<String> statuses) {
        return list(null, statuses);
    }

    @Override
    public Optional<Reservation> findActiveForSpot(UUID spotId) {
        return find(() -> dataService.reservations().findActiveReservationForSpot(idRequest(spotId)))
                .map(GrpcMapper::toModel);
    }

    @Override
    public Reservation createAndLockSpot(Reservation reservation) {
        return GrpcMapper.toModel(call(() ->
                dataService.reservations().createReservation(GrpcMapper.toMessage(reservation))));
    }

    @Override
    public CancelResult cancel(UUID reservationId) {
        CancelReservationReply reply = call(() -> dataService.reservations().cancelReservation(idRequest(reservationId)));
        return new CancelResult(GrpcMapper.toModel(reply.getReservation()), reply.getRefunded());
    }

    private List<Reservation> list(UUID driverId, List<String> statuses) {
        ListReservationsRequest request = ListReservationsRequest.newBuilder()
                .setDriverId(GrpcMapper.id(driverId))
                .addAllStatuses(statuses)
                .build();
        return call(() -> dataService.reservations().listReservations(request))
                .getReservationsList().stream().map(GrpcMapper::toModel).toList();
    }

    private static IdRequest idRequest(UUID id) {
        return IdRequest.newBuilder().setId(id.toString()).build();
    }
}
