package driverservice.controller;

import driverservice.dto.StaffLoginDTO;
import driverservice.service.AuthService;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;
import org.springframework.web.server.ResponseStatusException;

/**
 * Login for the parking staff app. Only users with the role STAFF are accepted,
 * so a driver account is rejected exactly like a wrong password.
 */
@RestController
@RequestMapping("/api/staff-login")
public class StaffLoginController {

    private final AuthService authService;

    public StaffLoginController(AuthService authService) {
        this.authService = authService;
    }

    // Authenticate staff using their email and password
    @PostMapping
    public ResponseEntity<String> login(@RequestBody StaffLoginDTO login) {
        try {
            authService.login(login.getEmail(), login.getPassword(), AuthService.STAFF_APP_ROLES);
            return ResponseEntity.ok("Login successful");
        } catch (ResponseStatusException e) {
            if (e.getStatusCode().value() == HttpStatus.UNAUTHORIZED.value()) {
                return ResponseEntity.status(HttpStatus.UNAUTHORIZED).body("Invalid email or password");
            }
            throw e;
        }
    }
}
