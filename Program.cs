var builder = WebApplication.CreateBuilder(args);

// Force Kestrel to listen on port 5244
builder.WebHost.UseUrls("http://0.0.0.0:5244");

var app = builder.Build();
app.UseWebSockets();
app.Map("/chat", async context =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        using var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        var handler = new ChatRoomApp.Services.ChatWebSocketHandler();
        await handler.HandleAsync(webSocket);
    }
    else
    {
        context.Response.StatusCode = 400;
    }
});
app.Run();
