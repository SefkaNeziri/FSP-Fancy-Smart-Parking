package driverservice.repository.grpc;

import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import org.springframework.http.HttpStatus;
import org.springframework.web.server.ResponseStatusException;

import java.util.Optional;
import java.util.function.Supplier;

/**
 * Runs gRPC calls and turns gRPC errors from the Data Service into HTTP errors for our clients
 * (the services already use ResponseStatusException, so the controllers do not change).
 */
final class GrpcCalls {

    private GrpcCalls() {
    }

    static <T> T call(Supplier<T> grpcCall) {
        try {
            return grpcCall.get();
        } catch (StatusRuntimeException e) {
            throw toHttpError(e);
        }
    }

    /** For "find" methods: NOT_FOUND from the Data Service becomes Optional.empty(). */
    static <T> Optional<T> find(Supplier<T> grpcCall) {
        try {
            return Optional.of(grpcCall.get());
        } catch (StatusRuntimeException e) {
            if (e.getStatus().getCode() == Status.Code.NOT_FOUND) {
                return Optional.empty();
            }
            throw toHttpError(e);
        }
    }

    static ResponseStatusException toHttpError(StatusRuntimeException e) {
        String detail = e.getStatus().getDescription();
        return switch (e.getStatus().getCode()) {
            case NOT_FOUND -> new ResponseStatusException(HttpStatus.NOT_FOUND, detail);
            case INVALID_ARGUMENT -> new ResponseStatusException(HttpStatus.BAD_REQUEST, detail);
            case ALREADY_EXISTS, FAILED_PRECONDITION -> new ResponseStatusException(HttpStatus.CONFLICT, detail);
            case UNAVAILABLE, DEADLINE_EXCEEDED -> new ResponseStatusException(HttpStatus.SERVICE_UNAVAILABLE,
                    "The Data Service is not reachable. Please try again later.");
            default -> new ResponseStatusException(HttpStatus.INTERNAL_SERVER_ERROR, "Data Service error: " + detail);
        };
    }
}
