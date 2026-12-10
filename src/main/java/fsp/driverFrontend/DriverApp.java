
package fsp.driverFrontend;

import javafx.application.Application;
import javafx.fxml.FXMLLoader;
import javafx.scene.Scene;
import javafx.stage.Stage;

public class DriverApp extends Application {

  @Override
  public void start(Stage stage) throws Exception {

    FXMLLoader loader = new FXMLLoader(
        DriverApp.class.getResource("/login.fxml")
    );

    Scene scene = new Scene(loader.load());

    stage.setTitle("Fancy Smart Parking");
    stage.setScene(scene);
    stage.setResizable(false);
    stage.show();
  }

  // close the gRPC connection to the gateway when the window is closed
  @Override
  public void stop() {
    NotificationClient.shutdown();
  }

  public static void main(String[] args) {
    launch(args);
  }
}
