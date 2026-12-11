package driverservice.admin;

import com.google.protobuf.Empty;
import driverservice.grpc.admin.AdminFacility;
import driverservice.grpc.admin.AdminFacilityList;
import driverservice.grpc.admin.AdminIdRequest;
import driverservice.grpc.admin.AdminSetPriceRequest;
import driverservice.grpc.admin.AdminSetUserActiveRequest;
import driverservice.grpc.admin.AdminSpot;
import driverservice.grpc.admin.AdminSpotList;
import driverservice.grpc.admin.AdminUser;
import driverservice.grpc.admin.AdminUserList;
import driverservice.grpc.admin.ParkingAdminGrpc;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.stereotype.Component;

import java.util.function.Supplier;

/**
 * gRPC server side of parking_admin.proto: the Admin backend service (C#) calls these methods.
 * Each method hands the request to AdminParkingService and sends back the answer or the error.
 */
@Component
public class AdminGrpcService extends ParkingAdminGrpc.ParkingAdminImplBase {

    private static final Logger log = LoggerFactory.getLogger(AdminGrpcService.class);

    private final AdminParkingService admin;

    public AdminGrpcService(AdminParkingService admin) {
        this.admin = admin;
    }

    @Override
    public void listUsers(Empty request, StreamObserver<AdminUserList> response) {
        answer(response, () -> AdminUserList.newBuilder().addAllUsers(admin.listUsers()).build());
    }

    @Override
    public void setUserActive(AdminSetUserActiveRequest request, StreamObserver<AdminUser> response) {
        answer(response, () -> admin.setUserActive(request.getId(), request.getIsActive()));
    }

    @Override
    public void listFacilities(Empty request, StreamObserver<AdminFacilityList> response) {
        answer(response, () -> AdminFacilityList.newBuilder().addAllFacilities(admin.listFacilities()).build());
    }

    @Override
    public void createFacility(AdminFacility request, StreamObserver<AdminFacility> response) {
        answer(response, () -> admin.createFacility(request));
    }

    @Override
    public void updateFacility(AdminFacility request, StreamObserver<AdminFacility> response) {
        answer(response, () -> admin.updateFacility(request));
    }

    @Override
    public void setFacilityPrice(AdminSetPriceRequest request, StreamObserver<AdminFacility> response) {
        answer(response, () -> admin.setFacilityPrice(request.getFacilityName(), request.getHourlyRate()));
    }

    @Override
    public void listSpots(Empty request, StreamObserver<AdminSpotList> response) {
        answer(response, () -> AdminSpotList.newBuilder().addAllSpots(admin.listSpots()).build());
    }

    @Override
    public void createSpot(AdminSpot request, StreamObserver<AdminSpot> response) {
        answer(response, () -> admin.createSpot(request));
    }

    @Override
    public void updateSpot(AdminSpot request, StreamObserver<AdminSpot> response) {
        answer(response, () -> admin.updateSpot(request));
    }

    @Override
    public void deleteSpot(AdminIdRequest request, StreamObserver<Empty> response) {
        answer(response, () -> {
            admin.deleteSpot(request.getId());
            return Empty.getDefaultInstance();
        });
    }

    private static <T> void answer(StreamObserver<T> response, Supplier<T> call) {
        try {
            response.onNext(call.get());
            response.onCompleted();
        } catch (StatusRuntimeException e) {
            Status.Code code = e.getStatus().getCode();
            if (code == Status.Code.UNAVAILABLE || code == Status.Code.DEADLINE_EXCEEDED) {
                // The Data service (one tier below) is down; tell the Admin backend which part failed.
                response.onError(Status.UNAVAILABLE
                        .withDescription("The Data service is not reachable. Please try again later.")
                        .asRuntimeException());
            } else {
                response.onError(e.getStatus().asRuntimeException());
            }
        } catch (RuntimeException e) {
            log.error("Admin gRPC call failed", e);
            response.onError(Status.INTERNAL.withDescription(e.getMessage()).asRuntimeException());
        }
    }
}
