package driverservice.admin;

import io.grpc.Server;
import io.grpc.ServerBuilder;
import jakarta.annotation.PostConstruct;
import jakarta.annotation.PreDestroy;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.stereotype.Component;

import java.io.IOException;
import java.util.concurrent.TimeUnit;

/**
 * Starts the gRPC server of the Parking application server (port admin.grpc.port, default 9095)
 * next to the REST API (port 9090). The Admin backend service connects to it.
 */
@Component
public class AdminGrpcServer {

    private static final Logger log = LoggerFactory.getLogger(AdminGrpcServer.class);

    private final AdminGrpcService service;
    private final int port;
    private Server server;

    public AdminGrpcServer(AdminGrpcService service, @Value("${admin.grpc.port:9095}") int port) {
        this.service = service;
        this.port = port;
    }

    @PostConstruct
    public void start() throws IOException {
        server = ServerBuilder.forPort(port).addService(service).build().start();
        log.info("Admin gRPC server listening on port {}", port);
    }

    @PreDestroy
    public void stop() throws InterruptedException {
        if (server != null) {
            server.shutdown().awaitTermination(5, TimeUnit.SECONDS);
        }
    }
}
