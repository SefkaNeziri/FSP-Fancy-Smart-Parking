package fsp.parkingApplication.service;

import fsp.parkingApplication.dto.IllegalParkingReportDTO;

public interface ParkingService {

    // Check whether a parking spot exists
    boolean parkingSpotExists(String parkingSpot);

    // Staff get expected license plate for a parking spot
    String getLicensePlate(String parkingSpot);

    // Staff report illegal parking
    void reportParking(IllegalParkingReportDTO report);
}
