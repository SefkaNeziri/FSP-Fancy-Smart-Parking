/**
 * This class was made for testing purposes. It allowed me to generate a hashed password immediately and quickly
 * from the terminal. It can be used to create hashed password if the password is forgotten, or we need a new one.
 * I have decided not to delete the class since I already spent time developing it, and it can be
 * useful again later. It is commented out so it can't be called or referenced.
 *
 * To use this class, uncomment it, right click it and run it. It will ask for the password to hash in the terminal,
 * and output you the hashed password.
 */

/*package fsp.parkingApplication.config;

import org.springframework.security.crypto.bcrypt.BCryptPasswordEncoder;

import java.util.Scanner;

public class PasswordHashGenerator {

    public static void main(String[] args) {

        Scanner scanner = new Scanner(System.in);

        System.out.print("Enter password: ");
        String password = scanner.nextLine();

        BCryptPasswordEncoder encoder = new BCryptPasswordEncoder();

        String passwordHash = encoder.encode(password);

        System.out.println("\nBCrypt password hash:");
        System.out.println(passwordHash);

        scanner.close();
    }
}
*/
