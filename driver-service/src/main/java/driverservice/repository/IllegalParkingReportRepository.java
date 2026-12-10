package driverservice.repository;

import driverservice.model.IllegalParkingReport;

public interface IllegalParkingReportRepository {

    /** Saves the report and marks the spot OCCUPIED in one transaction. */
    IllegalParkingReport save(IllegalParkingReport report);
}
