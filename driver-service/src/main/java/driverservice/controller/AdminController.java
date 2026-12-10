package driverservice.controller;

import driverservice.dto.AdminFacilityRequest;
import driverservice.dto.AdminSpotRequest;
import driverservice.dto.AdminSpotResponse;
import driverservice.dto.AdminUserResponse;
import driverservice.dto.LoginRequest;
import driverservice.dto.UserStatusRequest;
import driverservice.model.ParkingFacility;
import driverservice.service.AdminService;
import org.springframework.http.HttpStatus;
import org.springframework.web.bind.annotation.*;

import java.util.List;
import java.util.UUID;

/**
 * Admin data (use cases 10, 11, 12) stored in the database.
 * Called by the C# API Gateway, which the admin website talks to.
 */
@RestController
@RequestMapping("/api/admin")
public class AdminController {

    private final AdminService adminService;

    public AdminController(AdminService adminService) {
        this.adminService = adminService;
    }

    @PostMapping("/login")
    public AdminUserResponse login(@RequestBody LoginRequest request) {
        return adminService.login(request);
    }

    @GetMapping("/users")
    public List<AdminUserResponse> getUsers() {
        return adminService.getUsers();
    }

    @PatchMapping("/users/{id}/status")
    @ResponseStatus(HttpStatus.NO_CONTENT)
    public void setUserStatus(@PathVariable UUID id, @RequestBody UserStatusRequest request) {
        adminService.setUserActive(id, request.active());
    }

    @GetMapping("/facilities")
    public List<ParkingFacility> getFacilities() {
        return adminService.getFacilities();
    }

    @PostMapping("/facilities")
    @ResponseStatus(HttpStatus.CREATED)
    public ParkingFacility createFacility(@RequestBody AdminFacilityRequest request) {
        return adminService.createFacility(request);
    }

    @PutMapping("/facilities/{id}")
    public ParkingFacility updateFacility(@PathVariable UUID id, @RequestBody AdminFacilityRequest request) {
        return adminService.updateFacility(id, request);
    }

    @GetMapping("/spots")
    public List<AdminSpotResponse> getSpots() {
        return adminService.getSpots();
    }

    @PostMapping("/spots")
    @ResponseStatus(HttpStatus.CREATED)
    public AdminSpotResponse createSpot(@RequestBody AdminSpotRequest request) {
        return adminService.createSpot(request);
    }

    @PutMapping("/spots/{id}")
    public AdminSpotResponse updateSpot(@PathVariable UUID id, @RequestBody AdminSpotRequest request) {
        return adminService.updateSpot(id, request);
    }

    @DeleteMapping("/spots/{id}")
    @ResponseStatus(HttpStatus.NO_CONTENT)
    public void deleteSpot(@PathVariable UUID id) {
        adminService.deleteSpot(id);
    }
}
