package driverservice.service;

import driverservice.model.User;
import driverservice.repository.UserRepository;
import org.springframework.http.HttpStatus;
import org.springframework.stereotype.Service;
import org.springframework.web.server.ResponseStatusException;

import java.util.Set;

/**
 * One login check for all apps. Every app says which roles may use it:
 *  - driver apps: DRIVER and STAFF (staff may also park, e.g. with a staff discount)
 *  - staff app:   STAFF only
 * A user with the wrong role gets the same answer as a wrong password.
 */
@Service
public class AuthService {

    public static final Set<String> DRIVER_APP_ROLES = Set.of("DRIVER", "STAFF");
    public static final Set<String> STAFF_APP_ROLES = Set.of("STAFF");

    private static final String WRONG_CREDENTIALS = "Wrong email or password";

    private final UserRepository userRepository;
    private final PasswordHasher passwordHasher;

    public AuthService(UserRepository userRepository, PasswordHasher passwordHasher) {
        this.userRepository = userRepository;
        this.passwordHasher = passwordHasher;
    }

    public User login(String email, String password, Set<String> allowedRoles) {
        if (email == null || email.isBlank() || password == null || password.isEmpty()) {
            throw new ResponseStatusException(HttpStatus.BAD_REQUEST, "Email and password are required");
        }

        User user = userRepository.findByEmail(email.trim())
                .orElseThrow(() -> new ResponseStatusException(HttpStatus.UNAUTHORIZED, WRONG_CREDENTIALS));

        if (!passwordHasher.matches(password, user.getPasswordHash())
                || !allowedRoles.contains(user.getRole())) {
            throw new ResponseStatusException(HttpStatus.UNAUTHORIZED, WRONG_CREDENTIALS);
        }
        if (!user.isActive()) {
            throw new ResponseStatusException(HttpStatus.FORBIDDEN, "This account is deactivated");
        }
        return user;
    }
}
