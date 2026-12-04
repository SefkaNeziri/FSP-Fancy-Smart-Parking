package fsp.parkingApplication.service;

import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Service;

@Service
public class StaffLoginServiceImpl implements StaffLoginService {

    private final JdbcTemplate jdbcTemplate;
    private final PasswordEncoder passwordEncoder;

    public StaffLoginServiceImpl(
            JdbcTemplate jdbcTemplate,
            PasswordEncoder passwordEncoder) {

        this.jdbcTemplate = jdbcTemplate;
        this.passwordEncoder = passwordEncoder;
    }

    @Override
    public boolean login(String email, String password) {

        String inputEmail = email.trim().toUpperCase();

        String sql = """
            SELECT email, password_hash
            FROM users
            WHERE role = 'STAFF'
            """;

        return jdbcTemplate.query(
                sql,
                resultSet -> {
                    while (resultSet.next()) {

                        String storedEmail = resultSet.getString("email")
                                .trim()
                                .toUpperCase();

                        if (storedEmail.equals(inputEmail)) {

                            String passwordHash = resultSet.getString("password_hash");

                            return passwordEncoder.matches(password, passwordHash);
                        }
                    }

                    return false;
                }
        );
    }
}