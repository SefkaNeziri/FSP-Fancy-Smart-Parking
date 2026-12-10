package fsp.driverFrontend.Controller;

import fsp.driverFrontend.ApiClient;
import fsp.driverFrontend.ApiModels;
import fsp.driverFrontend.Navigator;
import fsp.driverFrontend.Session;
import javafx.event.ActionEvent;
import javafx.fxml.FXML;
import javafx.scene.control.ListView;

import java.time.ZoneId;
import java.time.format.DateTimeFormatter;
import java.util.List;

/**
 * Use case 5: notifications for the driver (reservation confirmed, time running out, cancelled).
 * The server creates them; the app shows the newest first.
 */
public class NotificationsController {

  private static final DateTimeFormatter FORMAT = DateTimeFormatter.ofPattern("dd.MM.yyyy HH:mm");

  @FXML
  private ListView<String> notificationList;

  @FXML
  private void initialize() {
    try {
      List<ApiModels.Notification> notifications = ApiClient.getNotifications(Session.driverId());

      notificationList.getItems().setAll(
          notifications.stream()
              .map(n -> n.createdAt().atZoneSameInstant(ZoneId.systemDefault()).format(FORMAT)
                  + " - " + n.title() + ": " + n.message())
              .toList()
      );
    } catch (ApiClient.ApiException e) {
      notificationList.getItems().setAll(e.getMessage());
      return;
    }

    if (notificationList.getItems().isEmpty()) {
      notificationList.getItems().add(
          "No notifications yet."
      );
    }
  }

  @FXML
  private void handleBack(ActionEvent event) {
    Navigator.goTo(event, "dashboard.fxml");
  }
}
