package driverservice.repository.grpc;

import driverservice.grpc.EmailRequest;
import driverservice.grpc.IdRequest;
import driverservice.grpc.RegisterDriverRequest;
import driverservice.model.User;
import driverservice.model.Vehicle;
import driverservice.repository.UserRepository;
import org.springframework.stereotype.Repository;

import java.util.Optional;
import java.util.UUID;

import static driverservice.repository.grpc.GrpcCalls.call;
import static driverservice.repository.grpc.GrpcCalls.find;

@Repository
public class GrpcUserRepository implements UserRepository {

    private final DataServiceClient dataService;

    public GrpcUserRepository(DataServiceClient dataService) {
        this.dataService = dataService;
    }

    @Override
    public Optional<User> findById(UUID id) {
        return find(() -> dataService.users().getUserById(IdRequest.newBuilder().setId(id.toString()).build()))
                .map(GrpcMapper::toModel);
    }

    @Override
    public Optional<User> findByEmail(String email) {
        return find(() -> dataService.users().getUserByEmail(EmailRequest.newBuilder().setEmail(email).build()))
                .map(GrpcMapper::toModel);
    }

    @Override
    public boolean existsByEmail(String email) {
        return call(() -> dataService.users().existsByEmail(EmailRequest.newBuilder().setEmail(email).build()))
                .getExists();
    }

    @Override
    public User registerDriver(User user, Vehicle vehicle) {
        RegisterDriverRequest request = RegisterDriverRequest.newBuilder()
                .setUser(GrpcMapper.toMessage(user))
                .setVehicle(GrpcMapper.toMessage(vehicle))
                .build();
        return GrpcMapper.toModel(call(() -> dataService.users().registerDriver(request)));
    }
}
