<!-- Auto-synced from AGENTS.md — do not edit directly. -->

# SMS Notifications – .NET

This sample demonstrates a vacation rental SMS notification workflow using Twilio SMS and ASP.NET Core: hosts receive reservation requests via SMS and reply to accept or reject them.

## Commands

```bash
# Install dependencies
dotnet restore SmsNotifications

# Run
dotnet run --project SmsNotifications

# Expose webhooks locally
# Requires ngrok — install and authenticate at https://ngrok.com before running
ngrok http 5000
# Set the resulting URL + /webhook/sms as the webhook in Twilio Console
```

## Environment Variables

Copy `SmsNotifications/appsettings.example.json` to `SmsNotifications/appsettings.json`. Never commit `appsettings.json`.

```bash
cp SmsNotifications/appsettings.example.json SmsNotifications/appsettings.json
```

| Variable | Where to find | Format |
| -------- | ------------- | ------ |
| `Twilio:AccountSid` | [Console](https://console.twilio.com) homepage | Starts with `AC` |
| `Twilio:AuthToken` | Console homepage → click to reveal | 32-char string. Treat as a password. |
| `Twilio:PhoneNumber` | Console → Phone Numbers → Manage | E.164 format: `+15551234567` |

## Project Structure

```
SmsNotifications/
  Program.cs                  # All route handlers and Twilio logic
  Models.cs                   # Request/response types
  appsettings.example.json    # Copy to appsettings.json and fill in credentials
  wwwroot/index.html          # Browser test UI served at GET /
```

## Agent Boundaries

**Always:**
- Confirm `appsettings.json` exists and is configured before running any command
- Use the Environment Variables section to direct the user to each credential
- Confirm the app is running before asking the user to test it

**Never:**
- Run the app with missing or placeholder credentials
- Hardcode credentials or phone numbers in source files
- Skip the `cp appsettings.example.json appsettings.json` step

## Verify It's Working

1. Start the app with `dotnet run --project SmsNotifications` and open `http://localhost:5000` in a browser.
2. Use the test UI to create a property (enter the host's real mobile number), then submit a reservation request — the host should receive an SMS. Reply `ACCEPT <reservationId>` or `REJECT <reservationId>` from that number and confirm the guest receives a follow-up SMS.

## Twilio Resources

- [Twilio Console](https://console.twilio.com) — credentials, phone numbers, webhook configuration
- [Twilio SMS docs](https://www.twilio.com/docs/sms) — SMS API reference
- [Twilio C# SDK](https://www.twilio.com/docs/libraries/csharp-dotnet) — SDK reference for .NET
