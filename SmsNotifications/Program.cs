using Twilio;
using Twilio.Rest.Api.V2010.Account;
using SmsNotifications;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseExceptionHandler(err => err.Run(async ctx =>
{
    ctx.Response.StatusCode = 500;
    ctx.Response.ContentType = "application/json";
    await ctx.Response.WriteAsJsonAsync(new { error = "An unexpected error occurred. Check your Twilio credentials and try again." });
}));

app.UseDefaultFiles();
app.UseStaticFiles();

// Initialize Twilio
var accountSid = builder.Configuration["Twilio:AccountSid"]!;
var authToken = builder.Configuration["Twilio:AuthToken"]!;
var twilioPhone = builder.Configuration["Twilio:PhoneNumber"]!;
TwilioClient.Init(accountSid, authToken);

// In-memory store (replace with a real database in production)
var properties = new Dictionary<string, Property>();
var reservations = new Dictionary<string, Reservation>();

// POST /properties - Host creates a property listing
app.MapPost("/properties", (CreatePropertyRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Name) ||
        string.IsNullOrWhiteSpace(request.Address) ||
        string.IsNullOrWhiteSpace(request.HostPhone))
    {
        return Results.BadRequest(new { error = "name, address, and hostPhone are required" });
    }

    var property = new Property
    {
        Id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(),
        Name = request.Name,
        Address = request.Address,
        HostPhone = NormalizePhone(request.HostPhone)
    };

    properties[property.Id] = property;
    return Results.Created($"/properties/{property.Id}", new { message = "Property created", property });
});

// POST /reservations - Guest requests a reservation
app.MapPost("/reservations", async (CreateReservationRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.PropertyId) ||
        string.IsNullOrWhiteSpace(request.GuestName) ||
        string.IsNullOrWhiteSpace(request.GuestPhone) ||
        string.IsNullOrWhiteSpace(request.CheckIn) ||
        string.IsNullOrWhiteSpace(request.CheckOut))
    {
        return Results.BadRequest(new { error = "propertyId, guestName, guestPhone, checkIn, and checkOut are required" });
    }

    if (!properties.TryGetValue(request.PropertyId, out var property))
        return Results.NotFound(new { error = "Property not found" });

    var reservation = new Reservation
    {
        Id = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString(),
        PropertyId = request.PropertyId,
        GuestName = request.GuestName,
        GuestPhone = NormalizePhone(request.GuestPhone),
        CheckIn = request.CheckIn,
        CheckOut = request.CheckOut,
        Status = "pending"
    };

    reservations[reservation.Id] = reservation;

    try
    {
        await MessageResource.CreateAsync(
            to: new Twilio.Types.PhoneNumber(property.HostPhone),
            from: new Twilio.Types.PhoneNumber(twilioPhone),
            body: $"New reservation request for \"{property.Name}\"!\n" +
                  $"Guest: {reservation.GuestName}\n" +
                  $"Check-in: {reservation.CheckIn}  Check-out: {reservation.CheckOut}\n" +
                  $"Reservation ID: {reservation.Id}\n\n" +
                  $"Reply ACCEPT {reservation.Id} or REJECT {reservation.Id} to respond."
        );
    }
    catch (Exception ex)
    {
        return Results.Json(new { error = $"Reservation saved but SMS failed: {ex.Message}" }, statusCode: 502);
    }

    return Results.Created($"/reservations/{reservation.Id}", new { message = "Reservation requested. Host has been notified.", reservation });
});

// POST /webhook/sms - Twilio sends the host's reply here
app.MapPost("/webhook/sms", async (HttpRequest httpRequest) =>
{
    var form = await httpRequest.ReadFormAsync();
    var body = (form["Body"].FirstOrDefault() ?? "").Trim();
    var fromNumber = NormalizePhone(form["From"].FirstOrDefault() ?? "");

    var parts = body.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    if (parts.Length < 2)
        return Results.Content(TwimlResponse("Unknown command. Reply ACCEPT or REJECT followed by the reservation ID."), "text/xml");

    var action = parts[0].ToUpper();
    var reservationId = parts[1];

    if (!reservations.TryGetValue(reservationId, out var reservation))
        return Results.Content(TwimlResponse("Reservation ID not found. Please reply ACCEPT or REJECT followed by the reservation ID."), "text/xml");

    if (!properties.TryGetValue(reservation.PropertyId, out var property) || property.HostPhone != fromNumber)
        return Results.Content(TwimlResponse("You are not authorized to manage this reservation."), "text/xml");

    if (action == "ACCEPT")
    {
        reservation.Status = "accepted";

        await MessageResource.CreateAsync(
            to: new Twilio.Types.PhoneNumber(reservation.GuestPhone),
            from: new Twilio.Types.PhoneNumber(twilioPhone),
            body: $"Great news, {reservation.GuestName}! Your reservation for \"{property.Name}\" has been ACCEPTED.\n" +
                  $"Check-in: {reservation.CheckIn}  Check-out: {reservation.CheckOut}\n" +
                  $"We look forward to hosting you!"
        );

        return Results.Content(TwimlResponse($"You accepted the reservation for {reservation.GuestName}. They have been notified."), "text/xml");
    }

    if (action == "REJECT")
    {
        reservation.Status = "rejected";

        await MessageResource.CreateAsync(
            to: new Twilio.Types.PhoneNumber(reservation.GuestPhone),
            from: new Twilio.Types.PhoneNumber(twilioPhone),
            body: $"Hi {reservation.GuestName}, unfortunately your reservation request for \"{property.Name}\" has been declined.\n" +
                  $"Please explore other available properties."
        );

        return Results.Content(TwimlResponse($"You rejected the reservation for {reservation.GuestName}. They have been notified."), "text/xml");
    }

    return Results.Content(TwimlResponse($"Unknown command. Reply ACCEPT {reservationId} or REJECT {reservationId}."), "text/xml");
});

// GET /reservations/{id} - Check reservation status
app.MapGet("/reservations/{id}", (string id) =>
{
    if (!reservations.TryGetValue(id, out var reservation))
        return Results.NotFound(new { error = "Reservation not found" });

    return Results.Ok(reservation);
});

app.Run();

static string TwimlResponse(string message) =>
    $"<?xml version=\"1.0\" encoding=\"UTF-8\"?><Response><Message>{message}</Message></Response>";

static string NormalizePhone(string phone)
{
    var digits = new string(phone.Where(char.IsDigit).ToArray());
    return "+" + digits;
}
