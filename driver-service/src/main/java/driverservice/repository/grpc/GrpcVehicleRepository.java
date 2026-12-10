package driverservice.repository.grpc;

import driverservice.grpc.IdRequest;
import driverservice.grpc.PlateRequest;
import driverservice.model.Vehicle;
import driverservice.repository.VehicleRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

import static driverservice.repository.grpc.GrpcCalls.call;
import static driverservice.repository.grpc.GrpcCalls.find;

@Repository
public class GrpcVehicleRepository implements VehicleRepository {

    private final DataServiceClient dataService;

    public GrpcVehicleRepository(DataServiceClient dataService) {
        this.dataService = dataService;
    }

    @Override
    public Optional<Vehicle> findById(UUID id) {
        return find(() -> dataService.vehicles().getVehicleById(IdRequest.newBuilder().setId(id.toString()).build()))
                .map(GrpcMapper::toModel);
    }

    @Override
    public List<Vehicle> findByDriverId(UUID driverId) {
        return call(() -> dataService.vehicles().listVehiclesByDriver(IdRequest.newBuilder().setId(driverId.toString()).build()))
                .getVehiclesList().stream().map(GrpcMapper::toModel).toList();
    }

    @Override
    public Vehicle save(Vehicle vehicle) {
        return GrpcMapper.toModel(call(() -> dataService.vehicles().createVehicle(GrpcMapper.toMessage(vehicle))));
    }

    @Override
    public Optional<Vehicle> findByPlate(String countryCode, String licensePlate) {
        PlateRequest request = PlateRequest.newBuilder()
                .setCountryCode(countryCode == null ? "" : countryCode)
                .setLicensePlate(licensePlate)
                .build();
        return find(() -> dataService.vehicles().findVehicleByPlate(request)).map(GrpcMapper::toModel);
    }
}
