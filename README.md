# SMS Notifications – .NET

This sample app demonstrates how to automate a vacation rental notification workflow using [Twilio SMS](https://www.twilio.com/docs/sms) and ASP.NET Core. A host can notify guests of a reservation request via SMS and accept or reject it by replying to the message.

## Workflow

1. A host creates a property listing via the API
2. A guest submits a reservation request
3. The host receives an SMS with the request details
4. The host replies `ACCEPT <id>` or `REJECT <id>`
5. The guest is notified of the outcome via SMS

## Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download) 8 or later
- A [Twilio account](https://www.twilio.com/try-twilio) with an SMS-enabled phone number
- A public URL for your webhook (use [ngrok](https://ngrok.com) for local development)

## Setup

1. **Configure app settings**

   ```bash
   cp SmsNotifications/appsettings.example.json SmsNotifications/appsettings.json
   ```

   Open `SmsNotifications/appsettings.json` and fill in your Twilio credentials:

   ```json
   {
     "Twilio": {
       "AccountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
       "AuthToken": "your_auth_token_here",
       "PhoneNumber": "+15551234567"
     }
   }
   ```

   Your Account SID and Auth Token are on the [Twilio Console dashboard](https://console.twilio.com).

2. **Configure your Twilio webhook**

   In the [Twilio Console](https://console.twilio.com), go to your phone number's settings and set the **A message comes in** webhook to:

   ```
   https://your-domain/webhook/sms
   ```

   For local development, use ngrok to expose your server:

   ```bash
   ngrok http 5000
   ```

3. **Run the app**

   ```bash
   dotnet run --project SmsNotifications
   ```

   The project targets .NET 8 by default. If you have a different version installed, update the `<TargetFramework>` line in `SmsNotifications/SmsNotifications.csproj` to match — for example `net9.0`, `net10.0`. The code is compatible with all versions from 8 onward.

4. **Open the test UI**

   Navigate to [http://localhost:5000](http://localhost:5000) in your browser. The test UI lets you walk through the full workflow without needing to write any code or use a tool like Postman.

## Test UI

The app serves a simple browser-based test interface at `/`. It walks you through the workflow in three steps:

1. **Create a Property** — enter a name, address, and host phone number
2. **Request a Reservation** — enter guest details and dates; the property ID is auto-filled from step 1. This triggers an SMS to the host.
3. **Check Reservation Status** — look up whether the reservation is pending, accepted, or rejected; the reservation ID is auto-filled from step 2.

Each step shows the API response inline so you can see exactly what happened.

## API Endpoints

### Create a property
```
POST /properties
Content-Type: application/json

{
  "name": "Beach House",
  "address": "123 Ocean Ave",
  "hostPhone": "+15551234567"
}
```

### Request a reservation
```
POST /reservations
Content-Type: application/json

{
  "propertyId": "1",
  "guestName": "Jane Doe",
  "guestPhone": "+15559876543",
  "checkIn": "2025-07-01",
  "checkOut": "2025-07-07"
}
```

### Check reservation status
```
GET /reservations/{id}
```

### SMS webhook (called by Twilio)
```
POST /webhook/sms
```

The host responds to the SMS notification by replying:
- `ACCEPT <reservationId>` — accepts the request and notifies the guest
- `REJECT <reservationId>` — rejects the request and notifies the guest
