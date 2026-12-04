package fsp.parkingApplication.controller;

import fsp.parkingApplication.dto.StaffLoginDTO;
import fsp.parkingApplication.service.StaffLoginService;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

@RestController
@RequestMapping("/api/staff-login")
public class StaffLoginController {

    private final StaffLoginService staffLoginService;

    public StaffLoginController(StaffLoginService staffLoginService) {
        this.staffLoginService = staffLoginService;
    }

    // Authenticate staff using their email and password
    @PostMapping
    public ResponseEntity<String> login(@RequestBody StaffLoginDTO login) {

        boolean success = staffLoginService.login(
                login.getEmail(),
                login.getPassword()
        );

        // Return the result of the login attempt
        if (success) {
            return ResponseEntity.ok("Login successful");
        }

        return ResponseEntity.status(HttpStatus.UNAUTHORIZED).body("Invalid email or password");
    }
}