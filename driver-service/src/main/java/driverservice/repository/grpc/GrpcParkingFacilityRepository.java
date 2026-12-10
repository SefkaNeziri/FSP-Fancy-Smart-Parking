package driverservice.repository.grpc;

import com.google.protobuf.Empty;
import driverservice.grpc.IdRequest;
import driverservice.model.ParkingFacility;
import driverservice.repository.ParkingFacilityRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

import static driverservice.repository.grpc.GrpcCalls.call;
import static driverservice.repository.grpc.GrpcCalls.find;

@Repository
public class GrpcParkingFacilityRepository implements ParkingFacilityRepository {

    private final DataServiceClient dataService;

    public GrpcParkingFacilityRepository(DataServiceClient dataService) {
        this.dataService = dataService;
    }

    @Override
    public List<ParkingFacility> findAll() {
        return call(() -> dataService.facilities().listFacilities(Empty.getDefaultInstance()))
                .getFacilitiesList().stream().map(GrpcMapper::toModel).toList();
    }

    @Override
    public Optional<ParkingFacility> findById(UUID id) {
        return find(() -> dataService.facilities().getFacilityById(IdRequest.newBuilder().setId(id.toString()).build()))
                .map(GrpcMapper::toModel);
    }
}
