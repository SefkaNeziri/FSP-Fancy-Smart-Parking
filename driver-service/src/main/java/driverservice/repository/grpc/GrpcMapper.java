package driverservice.repository.grpc;

import com.google.protobuf.Timestamp;
import driverservice.grpc.FacilityMessage;
import driverservice.grpc.IllegalParkingReportMessage;
import driverservice.grpc.NotificationMessage;
import driverservice.grpc.PaymentMessage;
import driverservice.grpc.ReservationMessage;
import driverservice.grpc.SpotMessage;
import driverservice.grpc.UserMessage;
import driverservice.grpc.VehicleMessage;
import driverservice.model.IllegalParkingReport;
import driverservice.model.Notification;
import driverservice.model.ParkingFacility;
import driverservice.model.ParkingSpot;
import driverservice.model.Payment;
import driverservice.model.Reservation;
import driverservice.model.User;
import driverservice.model.Vehicle;

import java.math.BigDecimal;
import java.time.Instant;
import java.time.OffsetDateTime;
import java.time.ZoneId;
import java.util.UUID;

/**
 * Converts between our model classes and the gRPC messages from proto/parking_data.proto.
 * Proto strings are never null: "" means "no value".
 */
final class GrpcMapper {

    private GrpcMapper() {
    }

    // ------------------------------------------------------------ value helpers

    static String text(String value) {
        return value == null ? "" : value;
    }

    static String nullIfEmpty(String value) {
        return value == null || value.isEmpty() ? null : value;
    }

    static String id(UUID value) {
        return value == null ? "" : value.toString();
    }

    static UUID uuid(String value) {
        return value == null || value.isEmpty() ? null : UUID.fromString(value);
    }

    static String money(BigDecimal value) {
        return value == null ? "0" : value.toPlainString();
    }

    static BigDecimal money(String value) {
        return value == null || value.isEmpty() ? null : new BigDecimal(value);
    }

    static Timestamp timestamp(OffsetDateTime value) {
        Instant instant = value.toInstant();
        return Timestamp.newBuilder().setSeconds(instant.getEpochSecond()).setNanos(instant.getNano()).build();
    }

    static OffsetDateTime time(Timestamp value) {
        Instant instant = Instant.ofEpochSecond(value.getSeconds(), value.getNanos());
        return OffsetDateTime.ofInstant(instant, ZoneId.systemDefault());
    }

    // ------------------------------------------------------------ users

    static User toModel(UserMessage m) {
        User u = new User();
        u.setId(uuid(m.getId()));
        u.setEmail(m.getEmail());
        u.setPasswordHash(m.getPasswordHash());
        u.setFirstName(nullIfEmpty(m.getFirstName()));
        u.setLastName(nullIfEmpty(m.getLastName()));
        u.setPhoneNumber(nullIfEmpty(m.getPhoneNumber()));
        u.setRole(m.getRole());
        u.setActive(m.getIsActive());
        u.setCreatedAt(time(m.getCreatedAt()));
        u.setUpdatedAt(time(m.getUpdatedAt()));
        return u;
    }

    static UserMessage toMessage(User u) {
        return UserMessage.newBuilder()
                .setId(id(u.getId()))
                .setEmail(text(u.getEmail()))
                .setPasswordHash(text(u.getPasswordHash()))
                .setFirstName(text(u.getFirstName()))
                .setLastName(text(u.getLastName()))
                .setPhoneNumber(text(u.getPhoneNumber()))
                .setRole(text(u.getRole()))
                .setIsActive(u.isActive())
                .build();
    }

    // ------------------------------------------------------------ vehicles

    static Vehicle toModel(VehicleMessage m) {
        Vehicle v = new Vehicle();
        v.setId(uuid(m.getId()));
        v.setDriverId(uuid(m.getDriverId()));
        v.setLicensePlate(m.getLicensePlate());
        v.setCountryCode(nullIfEmpty(m.getCountryCode()));
        v.setBrand(nullIfEmpty(m.getBrand()));
        v.setModel(nullIfEmpty(m.getModel()));
        v.setIsDefault(m.getIsDefault());
        v.setCreatedAt(time(m.getCreatedAt()));
        return v;
    }

    static VehicleMessage toMessage(Vehicle v) {
        return VehicleMessage.newBuilder()
                .setId(id(v.getId()))
                .setDriverId(id(v.getDriverId()))
                .setLicensePlate(text(v.getLicensePlate()))
                .setCountryCode(text(v.getCountryCode()))
                .setBrand(text(v.getBrand()))
                .setModel(text(v.getModel()))
                .setIsDefault(Boolean.TRUE.equals(v.getIsDefault()))
                .build();
    }

    // ------------------------------------------------------------ facilities and spots

    static ParkingFacility toModel(FacilityMessage m) {
        ParkingFacility f = new ParkingFacility();
        f.setId(uuid(m.getId()));
        f.setName(m.getName());
        f.setAddress(m.getAddress());
        f.setLatitude(m.getLatitude());
        f.setLongitude(m.getLongitude());
        f.setHourlyRate(money(m.getHourlyRate()));
        f.setCreatedAt(time(m.getCreatedAt()));
        return f;
    }

    static ParkingSpot toModel(SpotMessage m) {
        ParkingSpot s = new ParkingSpot();
        s.setId(uuid(m.getId()));
        s.setFacilityId(uuid(m.getFacilityId()));
        s.setSpotNumber(m.getSpotNumber());
        s.setCurrentStatus(m.getCurrentStatus());
        s.setAccessible(m.getIsAccessible());
        return s;
    }

    // ------------------------------------------------------------ reservations

    static Reservation toModel(ReservationMessage m) {
        Reservation r = new Reservation();
        r.setId(uuid(m.getId()));
        r.setDriverId(uuid(m.getDriverId()));
        r.setSpotId(uuid(m.getSpotId()));
        r.setVehicleId(uuid(m.getVehicleId()));
        r.setStartTime(time(m.getStartTime()));
        r.setEndTime(time(m.getEndTime()));
        r.setTotalPrice(money(m.getTotalPrice()));
        r.setStatus(m.getStatus());
        r.setCreatedAt(time(m.getCreatedAt()));
        return r;
    }

    static ReservationMessage toMessage(Reservation r) {
        return ReservationMessage.newBuilder()
                .setId(id(r.getId()))
                .setDriverId(id(r.getDriverId()))
                .setSpotId(id(r.getSpotId()))
                .setVehicleId(id(r.getVehicleId()))
                .setStartTime(timestamp(r.getStartTime()))
                .setEndTime(timestamp(r.getEndTime()))
                .setTotalPrice(money(r.getTotalPrice()))
                .setStatus(text(r.getStatus()))
                .build();
    }

    // ------------------------------------------------------------ payments

    static Payment toModel(PaymentMessage m) {
        Payment p = new Payment();
        p.setId(uuid(m.getId()));
        p.setReservationId(uuid(m.getReservationId()));
        p.setAmount(money(m.getAmount()));
        p.setPaymentMethod(m.getPaymentMethod());
        p.setPaymentStatus(m.getPaymentStatus());
        p.setTransactionId(nullIfEmpty(m.getTransactionId()));
        p.setPaidAt(m.hasPaidAt() ? time(m.getPaidAt()) : null);
        p.setCreatedAt(time(m.getCreatedAt()));
        return p;
    }

    static PaymentMessage toMessage(Payment p) {
        PaymentMessage.Builder builder = PaymentMessage.newBuilder()
                .setId(id(p.getId()))
                .setReservationId(id(p.getReservationId()))
                .setAmount(money(p.getAmount()))
                .setPaymentMethod(text(p.getPaymentMethod()))
                .setPaymentStatus(text(p.getPaymentStatus()))
                .setTransactionId(text(p.getTransactionId()));
        if (p.getPaidAt() != null) {
            builder.setPaidAt(timestamp(p.getPaidAt()));
        }
        return builder.build();
    }

    // ------------------------------------------------------------ notifications

    static Notification toModel(NotificationMessage m) {
        Notification n = new Notification(uuid(m.getDriverId()), uuid(m.getReservationId()),
                m.getTitle(), m.getMessage(), m.getType());
        n.setId(uuid(m.getId()));
        n.setIsRead(m.getIsRead());
        n.setCreatedAt(time(m.getCreatedAt()));
        return n;
    }

    static NotificationMessage toMessage(Notification n) {
        return NotificationMessage.newBuilder()
                .setDriverId(id(n.getDriverId()))
                .setReservationId(id(n.getReservationId()))
                .setTitle(text(n.getTitle()))
                .setMessage(text(n.getMessage()))
                .setType(text(n.getType()))
                .build();
    }

    // ------------------------------------------------------------ illegal parking reports

    static IllegalParkingReport toModel(IllegalParkingReportMessage m) {
        IllegalParkingReport r = new IllegalParkingReport();
        r.setId(uuid(m.getId()));
        r.setSpotId(uuid(m.getSpotId()));
        r.setVehicleId(uuid(m.getVehicleId()));
        r.setCountryCode(m.getCountryCode());
        r.setLicensePlate(m.getLicensePlate());
        r.setNote(nullIfEmpty(m.getNote()));
        r.setCreatedAt(time(m.getCreatedAt()));
        return r;
    }

    static IllegalParkingReportMessage toMessage(IllegalParkingReport r) {
        return IllegalParkingReportMessage.newBuilder()
                .setSpotId(id(r.getSpotId()))
                .setVehicleId(id(r.getVehicleId()))
                .setCountryCode(text(r.getCountryCode()))
                .setLicensePlate(text(r.getLicensePlate()))
                .setNote(text(r.getNote()))
                .build();
    }
}
