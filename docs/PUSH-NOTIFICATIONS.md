# Free push notifications with Firebase Cloud Messaging

Firebase Cloud Messaging is used for Android push delivery. The API never stores Firebase credentials in source control.

## Database

Run `docs/sql/001-create-push-device-table.sql` once against the dialer database. It is safe to rerun and does not alter existing tables or stored procedures.

## Android application

1. Create a Firebase project and add Android app id `io.pro.dialer`.
2. Download `google-services.json` into the Ionic project root. Do not commit it.
3. Install `cordova-plugin-firebasex` using the version compatible with the selected Cordova Android upgrade.
4. Rebuild the APK. `PushNotificationService` registers and refreshes the FCM token through the authenticated API route `POST /api/v1/push/devices`.

## API sender

Create a Firebase service account with only the Firebase Messaging permission and store its JSON outside the web root. The outbound FCM HTTP v1 sender must read that credential from protected IIS configuration. Never place the service-account JSON or legacy server key in `appsettings.json`.
