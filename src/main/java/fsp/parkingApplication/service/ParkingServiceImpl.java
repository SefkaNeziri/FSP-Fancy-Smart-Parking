package fsp.parkingApplication.service;

import fsp.parkingApplication.dto.IllegalParkingReportDTO;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

@Service
public class ParkingServiceImpl implements ParkingService {

    private final JdbcTemplate jdbcTemplate;

    public ParkingServiceImpl(JdbcTemplate jdbcTemplate) {
        this.jdbcTemplate = jdbcTemplate;
    }

    @Override
    public boolean parkingSpotExists(String parkingSpot) {

        String sql = """
                SELECT COUNT(*)
                FROM parking_spots
                WHERE spot_number = ?
                """;

        Integer count = jdbcTemplate.queryForObject(
                sql,
                Integer.class,
                parkingSpot
        );

        return count != null && count > 0;
    }

    @Override
    public String getLicensePlate(String parkingSpot) {

        String sql = """
                SELECT
                    CASE
                        WHEN v.country_code IS NULL OR TRIM(v.country_code) = ''
                        THEN v.license_plate
                        ELSE '(' || v.country_code || ') ' || v.license_plate
                    END AS full_license_plate
                FROM parking_spots ps
                JOIN reservations r ON r.spot_id = ps.id
                JOIN vehicles v ON v.id = r.vehicle_id
                WHERE ps.spot_number = ?
                AND r.status = 'CONFIRMED'
                AND NOW() BETWEEN r.start_time AND r.end_time
                """;

        return jdbcTemplate.query(
                sql,
                resultSet -> {
                    if (resultSet.next()) {
                        return resultSet.getString("full_license_plate");
                    }

                    return null;
                },
                parkingSpot
        );
    }

    @Override
    @Transactional
    public void reportParking(IllegalParkingReportDTO report) {

        String fullLicensePlate = report.getLicensePlate();

        int closingBracket = fullLicensePlate.indexOf(")");

        if (!fullLicensePlate.startsWith("(") || closingBracket == -1) {
            throw new IllegalArgumentException("Invalid license plate format");
        }

        String countryCode = fullLicensePlate
                .substring(1, closingBracket)
                .trim()
                .toUpperCase();

        String licensePlate = fullLicensePlate
                .substring(closingBracket + 1)
                .trim()
                .toUpperCase()
                .replaceAll("\\s+", "");

        if (countryCode.isEmpty() || licensePlate.isEmpty()) {
            throw new IllegalArgumentException("Invalid license plate format");
        }

        String insertSql = """
                INSERT INTO illegal_parking_reports (spot_id, vehicle_id, country_code, license_plate, note)
                SELECT ps.id, v.id, ?, ?, ?
                FROM parking_spots ps
                LEFT JOIN vehicles v
                    ON UPPER(v.country_code) = ?
                    AND UPPER(REPLACE(v.license_plate, ' ', '')) = ?
                WHERE ps.spot_number = ?
                """;

        int rowsInserted = jdbcTemplate.update(
                insertSql,
                countryCode,
                licensePlate,
                report.getNote(),
                countryCode,
                licensePlate,
                report.getParkingSpot()
        );

        if (rowsInserted == 0) {
            throw new IllegalArgumentException("Parking spot not found");
        }

        String updateSql = """
                UPDATE parking_spots
                SET current_status = 'OCCUPIED'
                WHERE spot_number = ?
                """;

        jdbcTemplate.update(updateSql, report.getParkingSpot());
    }
}
