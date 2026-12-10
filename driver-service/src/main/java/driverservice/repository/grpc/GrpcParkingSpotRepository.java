package driverservice.repository.grpc;

import driverservice.grpc.IdRequest;
import driverservice.grpc.ListSpotsRequest;
import driverservice.grpc.SpotNumberRequest;
import driverservice.model.ParkingSpot;
import driverservice.repository.ParkingSpotRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

import static driverservice.repository.grpc.GrpcCalls.call;
import static driverservice.repository.grpc.GrpcCalls.find;

@Repository
public class GrpcParkingSpotRepository implements ParkingSpotRepository {

    private final DataServiceClient dataService;

    public GrpcParkingSpotRepository(DataServiceClient dataService) {
        this.dataService = dataService;
    }

    @Override
    public Optional<ParkingSpot> findById(UUID id) {
        return find(() -> dataService.spots().getSpotById(IdRequest.newBuilder().setId(id.toString()).build()))
                .map(GrpcMapper::toModel);
    }

    @Override
    public Optional<ParkingSpot> findBySpotNumber(String spotNumber) {
        return find(() -> dataService.spots().findSpotByNumber(SpotNumberRequest.newBuilder().setSpotNumber(spotNumber).build()))
                .map(GrpcMapper::toModel);
    }

    @Override
    public List<ParkingSpot> findByFacilityId(UUID facilityId) {
        return list(facilityId, "");
    }

    @Override
    public List<ParkingSpot> findByFacilityIdAndCurrentStatus(UUID facilityId, String currentStatus) {
        return list(facilityId, currentStatus);
    }

    @Override
    public long countByFacilityId(UUID facilityId) {
        return count(facilityId, "");
    }

    @Override
    public long countByFacilityIdAndCurrentStatus(UUID facilityId, String currentStatus) {
        return count(facilityId, currentStatus);
    }

    private List<ParkingSpot> list(UUID facilityId, String status) {
        return call(() -> dataService.spots().listSpots(filter(facilityId, status)))
                .getSpotsList().stream().map(GrpcMapper::toModel).toList();
    }

    private long count(UUID facilityId, String status) {
        return call(() -> dataService.spots().countSpots(filter(facilityId, status))).getCount();
    }

    private static ListSpotsRequest filter(UUID facilityId, String status) {
        return ListSpotsRequest.newBuilder()
                .setFacilityId(GrpcMapper.id(facilityId))
                .setStatus(status == null ? "" : status)
                .build();
    }
}
