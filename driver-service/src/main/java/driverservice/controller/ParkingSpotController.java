package driverservice.controller;

import driverservice.dto.IllegalParkingReportDTO;
import driverservice.service.StaffParkingService;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

/**
 * Use cases 8 and 9 for the parking staff app: check which car may park on a spot,
 * and report a car that is parked illegally.
 */
@RestController
@RequestMapping("/api/parking-spots")
public class ParkingSpotController {

    private final StaffParkingService parkingService;

    public ParkingSpotController(StaffParkingService parkingService) {
        this.parkingService = parkingService;
    }

    // Retrieve the expected license plate for a parking spot
    @GetMapping("/{parkingSpot}")
    public ResponseEntity<String> getLicensePlate(
            @PathVariable("parkingSpot") String parkingSpot) {

        if (!parkingService.parkingSpotExists(parkingSpot)) {
            return ResponseEntity.notFound().build();
        }

        return ResponseEntity.ok(
                parkingService.getLicensePlate(parkingSpot)
        );
    }

    // Submit an illegal parking report
    @PostMapping("/report")
    public void reportParking(@RequestBody IllegalParkingReportDTO report) {
        parkingService.reportParking(report);
    }
}
