package driverservice.service;

import driverservice.dto.IllegalParkingReportDTO;

/**
 * Use cases for the parking staff app (moved here from the old staff backend,
 * so there is one Java application server as in the architecture diagram).
 */
public interface StaffParkingService {

    // Check whether a parking spot exists
    boolean parkingSpotExists(String parkingSpot);

    // Staff get expected license plate for a parking spot
    String getLicensePlate(String parkingSpot);

    // Staff report illegal parking
    void reportParking(IllegalParkingReportDTO report);
}
