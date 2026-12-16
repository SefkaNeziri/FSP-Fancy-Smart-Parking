package driverservice.repository;

import driverservice.model.ParkingSpot;
import jakarta.persistence.LockModeType;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Lock;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

public interface ParkingSpotRepository extends JpaRepository<ParkingSpot, UUID> {

    List<ParkingSpot> findByFacilityId(UUID facilityId);

    List<ParkingSpot> findByFacilityIdAndCurrentStatus(UUID facilityId, String currentStatus);

    long countByFacilityId(UUID facilityId);

    long countByFacilityIdAndCurrentStatus(UUID facilityId, String currentStatus);

    // SELECT ... FOR UPDATE: locks the spot row until the transaction ends,
    // so two drivers cannot reserve the same spot at the same moment
    @Lock(LockModeType.PESSIMISTIC_WRITE)
    @Query("select s from ParkingSpot s where s.id = :id")
    Optional<ParkingSpot> findByIdForUpdate(@Param("id") UUID id);
}
