package fsp.driverFrontend.Controller;

import fsp.driverFrontend.ApiClient;
import fsp.driverFrontend.Navigator;
import fsp.driverFrontend.NotificationClient;
import fsp.driverFrontend.Session;
import fsp.driverFrontend.grpc.Notification;
import io.grpc.Context;
import javafx.application.Platform;
import javafx.event.ActionEvent;
import javafx.fxml.FXML;
import javafx.scene.control.ListView;

import java.time.Instant;
import java.time.ZoneId;
import java.time.format.DateTimeFormatter;
import java.util.List;

/**
 * Use case 5: notifications for the driver (reservation confirmed, time running out, cancelled).
 * Uses gRPC to the API Gateway: the list is loaded once, and new notifications
 * arrive live through a stream while this screen is open.
 */
public class NotificationsController {

  private static final DateTimeFormatter FORMAT =
      DateTimeFormatter.ofPattern("dd.MM.yyyy HH:mm").withZone(ZoneId.systemDefault());

  @FXML
  private ListView<String> notificationList;

  // the open gRPC stream - closed when the driver leaves the screen
  private Context.CancellableContext liveUpdates;

  @FXML
  private void initialize() {
    try {
      List<Notification> notifications = NotificationClient.getNotifications(Session.driverId());
      notificationList.getItems().setAll(notifications.stream().map(this::format).toList());
    } catch (ApiClient.ApiException e) {
      notificationList.getItems().setAll(e.getMessage());
      return;
    }

    if (notificationList.getItems().isEmpty()) {
      notificationList.getItems().add("No notifications yet.");
    }

    // new notifications are pushed by the gateway; the callbacks run on a gRPC thread,
    // so the list is changed on the JavaFX thread with Platform.runLater
    liveUpdates = NotificationClient.watchNotifications(
        Session.driverId(),
        notification -> Platform.runLater(() -> {
          notificationList.getItems().remove("No notifications yet.");
          notificationList.getItems().add(0, format(notification));
        }),
        error -> Platform.runLater(() ->
            notificationList.getItems().add("Live updates stopped: " + error))
    );
  }

  private String format(Notification n) {
    Instant created = Instant.ofEpochSecond(n.getCreatedAt().getSeconds(), n.getCreatedAt().getNanos());
    return FORMAT.format(created) + " - " + n.getTitle() + ": " + n.getMessage();
  }

  @FXML
  private void handleBack(ActionEvent event) {
    if (liveUpdates != null) {
      liveUpdates.cancel(null);
    }
    Navigator.goTo(event, "dashboard.fxml");
  }
}
