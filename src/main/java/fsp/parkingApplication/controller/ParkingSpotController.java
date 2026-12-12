package fsp.parkingApplication.controller;

import fsp.parkingApplication.dto.IllegalParkingReportDTO;
import fsp.parkingApplication.service.ParkingService;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

@RestController
@RequestMapping("/api/parking-spots")
public class ParkingSpotController {

    private final ParkingService parkingService;

    public ParkingSpotController(ParkingService parkingService) {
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