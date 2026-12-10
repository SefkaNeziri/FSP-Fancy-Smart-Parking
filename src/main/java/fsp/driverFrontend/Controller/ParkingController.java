package fsp.driverFrontend.Controller;

import fsp.driverFrontend.ApiClient;
import fsp.driverFrontend.ApiModels;
import fsp.driverFrontend.Navigator;
import fsp.driverFrontend.Session;
import javafx.event.ActionEvent;
import javafx.fxml.FXML;
import javafx.scene.control.Alert;
import javafx.scene.control.ComboBox;
import javafx.scene.control.DatePicker;
import javafx.scene.control.Label;
import javafx.scene.control.ListView;

import java.awt.Desktop;
import java.math.BigDecimal;
import java.net.URI;
import java.time.LocalDate;
import java.time.LocalDateTime;
import java.time.LocalTime;
import java.time.ZoneId;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

/**
 * Use case 1 (search parking) and use case 2 (reserve a spot).
 * Facilities and free spots come live from the database (through the API Gateway).
 */
public class ParkingController {

  // Test coordinates: Horsens (the app has no GPS)
  private static final double LATITUDE = 55.86;
  private static final double LONGITUDE = 9.85;

  @FXML
  private ListView<SpotOption> parkingList;

  @FXML
  private ComboBox<SpotOption> spotComboBox;

  @FXML
  private DatePicker datePicker;

  @FXML
  private ComboBox<String> timeComboBox;

  @FXML
  private ComboBox<Integer> hoursComboBox;

  @FXML
  private Label priceLabel;

  /** One free spot together with its facility, as shown in the list. */
  public record SpotOption(ApiModels.Facility facility, ApiModels.Spot spot) {
    @Override
    public String toString() {
      return String.format(Locale.US, "%s - Spot %s%s (%.2f DKK/hour, %.1f km)",
          facility.name(), spot.spotNumber(), spot.accessible() ? " [accessible]" : "",
          facility.hourlyRate(), facility.distanceKm());
    }
  }

  // Prepares the data when the Parking screen is opened.
  @FXML
  private void initialize() {

    loadAvailableSpots();

    // The user selects the reservation start time.
    for (int hour = 0; hour < 24; hour++) {
      timeComboBox.getItems().add(
          String.format("%02d:00", hour)
      );
    }

    hoursComboBox.getItems().addAll(1, 2, 3, 4, 5, 6);

    datePicker.setValue(LocalDate.now());
    timeComboBox.setValue(String.format("%02d:00", Math.min(LocalTime.now().getHour() + 1, 23)));
    hoursComboBox.setValue(1);

    // Selecting an item from the list automatically updates the ComboBox.
    parkingList.getSelectionModel()
        .selectedItemProperty()
        .addListener((observable, oldSpot, newSpot) -> {
          if (newSpot != null) {
            spotComboBox.setValue(newSpot);
          }
        });

    // When the user changes the parking space or duration,
    // the price is automatically updated.
    spotComboBox.valueProperty().addListener(
        (observable, oldValue, newValue) -> updatePrice()
    );

    hoursComboBox.valueProperty().addListener(
        (observable, oldValue, newValue) -> updatePrice()
    );

    spotComboBox.getSelectionModel().selectFirst();
    updatePrice();
  }

  // Loads nearby facilities (nearest first) and their free spots from the server.
  private void loadAvailableSpots() {
    List<SpotOption> options = new ArrayList<>();
    try {
      for (ApiModels.Facility facility : ApiClient.getNearbyFacilities(LATITUDE, LONGITUDE)) {
        for (ApiModels.Spot spot : ApiClient.getSpots(facility.id(), "AVAILABLE")) {
          options.add(new SpotOption(facility, spot));
        }
      }
    } catch (ApiClient.ApiException e) {
      showMessage(Alert.AlertType.ERROR, e.getMessage());
    }

    parkingList.getItems().setAll(options);
    spotComboBox.getItems().setAll(options);
  }

  // Calculates the price based on the selected facility price and duration.
  private void updatePrice() {

    SpotOption option = spotComboBox.getValue();
    Integer hours = hoursComboBox.getValue();

    if (option == null || hours == null) {
      priceLabel.setText("Estimated price: 0.00 DKK");
      return;
    }

    BigDecimal total = option.facility().hourlyRate().multiply(BigDecimal.valueOf(hours));

    priceLabel.setText(
        String.format(Locale.US, "Estimated price: %.2f DKK", total)
    );
  }

  // Sends the reservation to the server. The server locks the spot, so it cannot be booked twice.
  @FXML
  private void handleReserve(ActionEvent event) {

    SpotOption option = spotComboBox.getValue();
    LocalDate date = datePicker.getValue();
    String time = timeComboBox.getValue();
    Integer hours = hoursComboBox.getValue();

    if (option == null || date == null
        || time == null || hours == null) {
      showMessage(Alert.AlertType.WARNING,
          "Please select all reservation details.");
      return;
    }

    LocalDateTime start = LocalDateTime.of(date, LocalTime.parse(time));

    // It is not possible to reserve a time slot in the past.
    if (!start.isAfter(LocalDateTime.now())) {
      showMessage(Alert.AlertType.WARNING,
          "Please select a future date and time.");
      return;
    }

    try {
      ApiModels.Reservation reservation = ApiClient.reserve(
          Session.driverId(),
          option.spot().id(),
          Session.defaultVehicleId(),
          start.atZone(ZoneId.systemDefault()).toOffsetDateTime(),
          hours
      );

      showMessage(Alert.AlertType.INFORMATION,
          String.format(Locale.US,
              "Spot %s at %s is reserved. Price: %.2f DKK.%nPlease pay the reservation under Payments.",
              option.spot().spotNumber(), option.facility().name(), reservation.totalPrice()));

      Navigator.goTo(event, "reservations.fxml");

    } catch (ApiClient.ApiException e) {
      // e.g. "Spot is not available" when another driver was faster
      showMessage(Alert.AlertType.WARNING, e.getMessage());
      loadAvailableSpots();
      spotComboBox.getSelectionModel().selectFirst();
    }
  }

  @FXML
  private void handleBack(ActionEvent event) {
    Navigator.goTo(event, "dashboard.fxml");
  }

  // Opens Google Maps with directions to the selected facility.
  @FXML
  private void handleNavigate() {
    SpotOption selected = spotComboBox.getValue();

    if (selected == null) {
      showMessage(
          Alert.AlertType.WARNING,
          "Please select a parking spot first."
      );
      return;
    }

    try {
      String destination = String.format(Locale.US, "%f,%f",
          selected.facility().latitude(), selected.facility().longitude());

      String mapsUrl =
          "https://www.google.com/maps/dir/?api=1"
              + "&destination=" + destination
              + "&travelmode=driving";

      Desktop.getDesktop().browse(URI.create(mapsUrl));

    } catch (Exception e) {
      showMessage(
          Alert.AlertType.ERROR,
          "Could not open Google Maps."
      );
      e.printStackTrace();
    }
  }

  private void showMessage(
      Alert.AlertType type,
      String message
  ) {
    Alert alert = new Alert(type);
    alert.setTitle("Fancy Smart Parking");
    alert.setHeaderText("Parking Reservation");
    alert.setContentText(message);
    alert.showAndWait();
  }
}
