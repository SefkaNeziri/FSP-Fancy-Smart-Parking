package fsp.driverFrontend.Controller;

import fsp.driverFrontend.ApiClient;
import fsp.driverFrontend.Navigator;
import fsp.driverFrontend.ReservationView;
import javafx.event.ActionEvent;
import javafx.fxml.FXML;
import javafx.scene.control.Alert;
import javafx.scene.control.ButtonType;
import javafx.scene.control.ListView;

/**
 * Use case 6: the driver's reservations (from the server) and cancelling one.
 */
public class ReservationsController {

  @FXML
  private ListView<ReservationView> reservationList;

  // Loads the current driver's reservations.
  @FXML
  private void initialize() {
    refreshReservations();
  }

  private void refreshReservations() {
    try {
      reservationList.getItems().setAll(ReservationView.loadForCurrentDriver());
    } catch (ApiClient.ApiException e) {
      showMessage(e.getMessage());
    }
  }

  // Cancels the selected reservation.
  @FXML
  private void handleCancel() {

    ReservationView selected =
        reservationList.getSelectionModel().getSelectedItem();

    if (selected == null) {
      showMessage("Please select a reservation.");
      return;
    }

    String status = selected.reservation().status();
    if ("CANCELLED".equals(status) || "COMPLETED".equals(status)) {
      showMessage("This reservation cannot be cancelled any more.");
      return;
    }

    Alert confirmation = new Alert(
        Alert.AlertType.CONFIRMATION
    );

    confirmation.setTitle("Cancel Reservation");
    confirmation.setHeaderText("Confirm cancellation");
    confirmation.setContentText(
        "Do you want to cancel the reservation for " + selected.spotLabel() + "?"
    );

    if (confirmation.showAndWait()
        .filter(button -> button == ButtonType.OK)
        .isEmpty()) {
      return;
    }

    // The server cancels it, frees the spot, refunds a payment and sends a notification.
    try {
      ApiClient.cancelReservation(selected.reservation().id());
      showMessage("The reservation was cancelled. If it was paid, the payment will be refunded.");
    } catch (ApiClient.ApiException e) {
      showMessage(e.getMessage());
    }

    refreshReservations();
  }

  @FXML
  private void handleBack(ActionEvent event) {
    Navigator.goTo(event, "dashboard.fxml");
  }

  private void showMessage(String message) {
    Alert alert = new Alert(Alert.AlertType.INFORMATION);
    alert.setTitle("Fancy Smart Parking");
    alert.setHeaderText("My Reservations");
    alert.setContentText(message);
    alert.showAndWait();
  }
}
