package driverservice.repository.grpc;

import driverservice.model.IllegalParkingReport;
import driverservice.repository.IllegalParkingReportRepository;
import org.springframework.stereotype.Repository;

import static driverservice.repository.grpc.GrpcCalls.call;

@Repository
public class GrpcIllegalParkingReportRepository implements IllegalParkingReportRepository {

    private final DataServiceClient dataService;

    public GrpcIllegalParkingReportRepository(DataServiceClient dataService) {
        this.dataService = dataService;
    }

    @Override
    public IllegalParkingReport save(IllegalParkingReport report) {
        return GrpcMapper.toModel(call(() -> dataService.illegalParking().createReport(GrpcMapper.toMessage(report))));
    }
}
