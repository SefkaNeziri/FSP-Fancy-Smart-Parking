package driverservice.repository.grpc;

import driverservice.grpc.FacilityDataGrpc;
import driverservice.grpc.IllegalParkingDataGrpc;
import driverservice.grpc.NotificationDataGrpc;
import driverservice.grpc.PaymentDataGrpc;
import driverservice.grpc.ReservationDataGrpc;
import driverservice.grpc.SpotDataGrpc;
import driverservice.grpc.UserDataGrpc;
import driverservice.grpc.VehicleDataGrpc;
import io.grpc.ManagedChannel;
import io.grpc.ManagedChannelBuilder;
import jakarta.annotation.PreDestroy;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Component;

import java.util.concurrent.TimeUnit;

/**
 * One gRPC connection (channel) to the C# Data Service, shared by all repositories.
 * Every call gets a deadline, so a slow or stopped Data Service cannot block a request forever.
 */
@Component
public class DataServiceClient {

    private final ManagedChannel channel;
    private final long timeoutSeconds;

    public DataServiceClient(@Value("${dataservice.host}") String host,
                             @Value("${dataservice.port}") int port,
                             @Value("${dataservice.timeout-seconds:5}") long timeoutSeconds) {
        // plaintext = no TLS, the Data Service runs in the same (local) network
        this.channel = ManagedChannelBuilder.forAddress(host, port).usePlaintext().build();
        this.timeoutSeconds = timeoutSeconds;
    }

    public UserDataGrpc.UserDataBlockingStub users() {
        return UserDataGrpc.newBlockingStub(channel).withDeadlineAfter(timeoutSeconds, TimeUnit.SECONDS);
    }

    public VehicleDataGrpc.VehicleDataBlockingStub vehicles() {
        return VehicleDataGrpc.newBlockingStub(channel).withDeadlineAfter(timeoutSeconds, TimeUnit.SECONDS);
    }

    public FacilityDataGrpc.FacilityDataBlockingStub facilities() {
        return FacilityDataGrpc.newBlockingStub(channel).withDeadlineAfter(timeoutSeconds, TimeUnit.SECONDS);
    }

    public SpotDataGrpc.SpotDataBlockingStub spots() {
        return SpotDataGrpc.newBlockingStub(channel).withDeadlineAfter(timeoutSeconds, TimeUnit.SECONDS);
    }

    public ReservationDataGrpc.ReservationDataBlockingStub reservations() {
        return ReservationDataGrpc.newBlockingStub(channel).withDeadlineAfter(timeoutSeconds, TimeUnit.SECONDS);
    }

    public PaymentDataGrpc.PaymentDataBlockingStub payments() {
        return PaymentDataGrpc.newBlockingStub(channel).withDeadlineAfter(timeoutSeconds, TimeUnit.SECONDS);
    }

    public NotificationDataGrpc.NotificationDataBlockingStub notifications() {
        return NotificationDataGrpc.newBlockingStub(channel).withDeadlineAfter(timeoutSeconds, TimeUnit.SECONDS);
    }

    public IllegalParkingDataGrpc.IllegalParkingDataBlockingStub illegalParking() {
        return IllegalParkingDataGrpc.newBlockingStub(channel).withDeadlineAfter(timeoutSeconds, TimeUnit.SECONDS);
    }

    @PreDestroy
    public void close() {
        channel.shutdownNow();
    }
}
