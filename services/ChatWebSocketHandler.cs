using System.Net.WebSockets;
using System.Text;
using System.Collections.Concurrent;

namespace ChatRoomApp.Services
{
    public class ChatWebSocketHandler
    {
        // Store connected clients and their names
        private static readonly ConcurrentDictionary<WebSocket, string> _clients = new();

        public async Task HandleAsync(WebSocket webSocket)
        {
            _clients.TryAdd(webSocket, "Anonymous");
            var buffer = new byte[1024 * 4];

            while (webSocket.State == WebSocketState.Open)
            {
                var result = await webSocket.ReceiveAsync(
                    new ArraySegment<byte>(buffer),
                    CancellationToken.None
                );

                if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    if (string.IsNullOrWhiteSpace(message)) continue;
                    
                    // If message starts with NAME: update client name
                    if (message.StartsWith("NAME:"))
                    {
                        var name = message.Substring(5).Trim();
                        _clients[webSocket] = string.IsNullOrWhiteSpace(name) ? "Anonymous" : name;
                        Console.WriteLine($"Client set name: {_clients[webSocket]}");
                        continue;
                    }
                    var senderName = _clients[webSocket];
                    var formattedMessage = $"[{senderName}] : {message}";
                    Console.WriteLine(formattedMessage);

                    var response = Encoding.UTF8.GetBytes(formattedMessage);
                    // Broadcast to all clients
                    foreach (var client in _clients.Keys)
                    {
                        if (client.State == WebSocketState.Open)
                        {
                            await client.SendAsync(
                                new ArraySegment<byte>(response),
                                WebSocketMessageType.Text,
                                true,
                                CancellationToken.None
                            );
                        }
                    }
                }
                else if (result.MessageType == WebSocketMessageType.Close)
                {
                    _clients.TryRemove(webSocket, out _);
                    await webSocket.CloseAsync(
                        WebSocketCloseStatus.NormalClosure,
                        "Closing",
                        CancellationToken.None
                    );
                }
            }
        }
    }
}
