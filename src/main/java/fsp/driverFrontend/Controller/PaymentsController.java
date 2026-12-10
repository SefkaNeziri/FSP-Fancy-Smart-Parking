package fsp.driverFrontend.Controller;

import fsp.driverFrontend.ApiClient;
import fsp.driverFrontend.ApiModels;
import fsp.driverFrontend.Navigator;
import fsp.driverFrontend.ReservationView;
import javafx.event.ActionEvent;
import javafx.fxml.FXML;
import javafx.scene.control.Alert;
import javafx.scene.control.ComboBox;
import javafx.scene.control.Label;
import javafx.scene.control.TextField;

import java.util.Locale;

/**
 * Use case 4: pay for a reservation. The payment is simulated by the server
 * (any 16-digit card number is accepted), but it is saved in the database.
 */
public class PaymentsController {

  @FXML
  private ComboBox<ReservationView> reservationComboBox;

  @FXML
  private Label paymentDetailsLabel;

  @FXML
  private TextField cardNumberField;

  @FXML
  private void initialize() {

    reservationComboBox.valueProperty().addListener(
        (observable, oldValue, newValue) -> updateDetails()
    );

    loadUnpaidReservations();
  }

  // Only reservations that still wait for payment can be paid.
  private void loadUnpaidReservations() {
    try {
      reservationComboBox.getItems().setAll(
          ReservationView.loadForCurrentDriver().stream()
              .filter(r -> "PENDING_PAYMENT".equals(r.reservation().status()))
              .toList()
      );
    } catch (ApiClient.ApiException e) {
      showMessage(e.getMessage());
    }

    reservationComboBox.getSelectionModel().selectFirst();
    updateDetails();
  }

  // Displays information about the selected reservation.
  private void updateDetails() {

    ReservationView selected =
        reservationComboBox.getValue();

    if (selected == null) {
      paymentDetailsLabel.setText(
          "No unpaid reservations found."
      );
      return;
    }

    paymentDetailsLabel.setText(
        String.format(Locale.US,
            "Total: %.2f DKK | Status: %s",
            selected.reservation().totalPrice(),
            selected.reservation().status()
        )
    );
  }

  // Sends the payment to the server.
  @FXML
  private void handleSimulatePayment() {

    ReservationView selected =
        reservationComboBox.getValue();

    if (selected == null) {
      showMessage("Please select a reservation.");
      return;
    }

    String cardNumber = cardNumberField.getText().replaceAll("\\s+", "");
    if (!cardNumber.matches("\\d{16}")) {
      showMessage("Please enter a card number with 16 digits.");
      return;
    }

    try {
      ApiModels.Payment payment = ApiClient.pay(selected.reservation().id(), "CARD", cardNumber);
      cardNumberField.clear();
      showMessage("Payment successful. Transaction: " + payment.transactionId());
    } catch (ApiClient.ApiException e) {
      // e.g. "Payment failed, please try again" - the driver can try again
      showMessage(e.getMessage());
    }

    loadUnpaidReservations();
  }

  @FXML
  private void handleBack(ActionEvent event) {
    Navigator.goTo(event, "dashboard.fxml");
  }

  private void showMessage(String message) {
    Alert alert = new Alert(Alert.AlertType.INFORMATION);
    alert.setTitle("Fancy Smart Parking");
    alert.setHeaderText("Payments");
    alert.setContentText(message);
    alert.showAndWait();
  }
}
