package driverservice.controller;

import driverservice.dto.DriverProfileResponse;
import driverservice.dto.LoginRequest;
import driverservice.service.DriverService;
import org.springframework.web.bind.annotation.PostMapping;
import org.springframework.web.bind.annotation.RequestBody;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

/**
 * Handles user login.
 */
@RestController
@RequestMapping("/api/login")
public class LoginController {

    private final DriverService driverService;

    public LoginController(DriverService driverService) {
        this.driverService = driverService;
    }

    // POST /api/login
    @PostMapping
    public DriverProfileResponse login(@RequestBody LoginRequest request) {
        return driverService.login(request);
    }
}
