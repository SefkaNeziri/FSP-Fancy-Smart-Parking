package driverservice.service;

import driverservice.dto.IllegalParkingReportDTO;
import driverservice.model.IllegalParkingReport;
import driverservice.model.ParkingSpot;
import driverservice.model.Vehicle;
import driverservice.repository.IllegalParkingReportRepository;
import driverservice.repository.ParkingSpotRepository;
import driverservice.repository.ReservationRepository;
import driverservice.repository.VehicleRepository;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Service;
import org.springframework.web.server.ResponseStatusException;

/**
 * Same behaviour as the old staff backend, but the data now comes from the Data Service
 * (through the repositories) instead of SQL queries in this class.
 */
@Service
public class StaffParkingServiceImpl implements StaffParkingService {

    private final ParkingSpotRepository spotRepository;
    private final ReservationRepository reservationRepository;
    private final VehicleRepository vehicleRepository;
    private final IllegalParkingReportRepository reportRepository;

    public StaffParkingServiceImpl(ParkingSpotRepository spotRepository,
                                   ReservationRepository reservationRepository,
                                   VehicleRepository vehicleRepository,
                                   IllegalParkingReportRepository reportRepository) {
        this.spotRepository = spotRepository;
        this.reservationRepository = reservationRepository;
        this.vehicleRepository = vehicleRepository;
        this.reportRepository = reportRepository;
    }

    @Override
    public boolean parkingSpotExists(String parkingSpot) {
        return spotRepository.findBySpotNumber(parkingSpot).isPresent();
    }

    /**
     * Returns the plate of the car that has a confirmed reservation on this spot right now,
     * e.g. "(DK) AB12345", or null when nobody may park there now.
     */
    @Override
    public String getLicensePlate(String parkingSpot) {
        return spotRepository.findBySpotNumber(parkingSpot)
                .flatMap(spot -> reservationRepository.findActiveForSpot(spot.getId()))
                .filter(reservation -> reservation.getVehicleId() != null)
                .flatMap(reservation -> vehicleRepository.findById(reservation.getVehicleId()))
                .map(StaffParkingServiceImpl::fullLicensePlate)
                .orElse(null);
    }

    /** Expected format from the staff app: "(DK) AB12345". */
    @Override
    public void reportParking(IllegalParkingReportDTO report) {
        String fullLicensePlate = report.getLicensePlate() == null ? "" : report.getLicensePlate().trim();

        int closingBracket = fullLicensePlate.indexOf(")");
        if (!fullLicensePlate.startsWith("(") || closingBracket == -1) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Invalid license plate format");
        }

        String countryCode = fullLicensePlate.substring(1, closingBracket).trim().toUpperCase();
        String licensePlate = fullLicensePlate.substring(closingBracket + 1)
                .trim()
                .toUpperCase()
                .replaceAll("\\s+", "");

        if (countryCode.isEmpty() || licensePlate.isEmpty()) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Invalid license plate format");
        }

        ParkingSpot spot = spotRepository.findBySpotNumber(report.getParkingSpot() == null ? "" : report.getParkingSpot())
                .orElseThrow(() -> new ResponseStatusException(HttpStatus.NOT_FOUND, "Parking spot not found"));

        IllegalParkingReport newReport = new IllegalParkingReport();
        newReport.setSpotId(spot.getId());
        // link the report to the car if it is registered in our system
        newReport.setVehicleId(vehicleRepository.findByPlate(countryCode, licensePlate).map(Vehicle::getId).orElse(null));
        newReport.setCountryCode(countryCode);
        newReport.setLicensePlate(licensePlate);
        newReport.setNote(report.getNote());

        // saves the report and marks the spot OCCUPIED in one transaction
        reportRepository.save(newReport);
    }

    private static String fullLicensePlate(Vehicle vehicle) {
        String countryCode = vehicle.getCountryCode();
        if (countryCode == null || countryCode.isBlank()) {
            return vehicle.getLicensePlate();
        }
        return "(" + countryCode + ") " + vehicle.getLicensePlate();
    }
}
