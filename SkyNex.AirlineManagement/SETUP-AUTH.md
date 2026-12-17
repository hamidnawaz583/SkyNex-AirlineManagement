# SkyNex accounts and Google sign-in

## First launch

The first launch opens the one-time administrator setup. Create the first administrator there. After that, the setup tab is hidden and administrators can create, update, deactivate, and remove accounts in **Administration**. New self-registered accounts and Google sign-ins receive the **Staff** role. Only an administrator can assign the Administrator role.

Local passwords are stored as salted PBKDF2-SHA256 hashes in the SQLite database. Existing user records are preserved; an existing administrator without a password can complete first-admin setup with that account's email address.

## Configure Google sign-in

Google sign-in uses the system browser, the desktop OAuth loopback callback, PKCE, and Google ID-token validation. It requests only the `openid`, `email`, and `profile` identity scopes; it does not read Gmail messages. Google sign-in is optional: local email/password accounts work without OAuth configuration.

1. In [Google Cloud Console](https://console.cloud.google.com/), configure the OAuth consent screen and add test users if the app remains in testing mode.
2. Create an OAuth client ID with application type **Desktop app**.
3. Set the client ID in the Windows user environment. If Google's downloaded desktop credential includes a client secret, set that too. Restart Visual Studio and the app afterward so they receive the values.

```powershell
[Environment]::SetEnvironmentVariable('SKYNEX_GOOGLE_CLIENT_ID', 'your-client-id.apps.googleusercontent.com', 'User')
[Environment]::SetEnvironmentVariable('SKYNEX_GOOGLE_CLIENT_SECRET', 'your-client-secret', 'User')
```

Keep the OAuth values out of source control. The app reads `SKYNEX_GOOGLE_CLIENT_ID` and optionally `SKYNEX_GOOGLE_CLIENT_SECRET` from its process environment. Google desktop OAuth details are in [Google's desktop app guide](https://developers.google.com/identity/protocols/oauth2/native-app).

## Roles and data

- **Administrator:** sees Administration and the admin control snapshot; can manage users and all operational data.
- **Staff:** works with flights, fleet, schedule, gates, alerts, and reports; cannot open Administration or grant roles.
- Both account types use the app's local SQLite database (`skynex.db`). This is a Windows desktop application, not a hosted web service; Google is only used to verify the sign-in identity.
