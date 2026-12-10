using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace Zumrah.Api.Features.Chat;

public class ChatHub : Hub
{
    private sealed class StudentConnection(Guid studentId)
    {
        public Guid StudentId { get; } = studentId;
        public ConcurrentDictionary<Guid, byte> Rooms { get; } = new();
    }

    private static readonly ConcurrentDictionary<string, StudentConnection> ConnectedStudents = new();

    private readonly ChatService _chatService;

    public ChatHub(ChatService chatService)
    {
        _chatService = chatService;
    }

    public override async Task OnConnectedAsync()
    {
        if (Guid.TryParse(Context.User?.FindFirst("sub")?.Value, out Guid studentId))
        {
            ConnectedStudents[Context.ConnectionId] = new StudentConnection(studentId);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        ConnectedStudents.TryRemove(Context.ConnectionId, out _);
        await base.OnDisconnectedAsync(exception);
    }

    // Removes all currently connected sessions for a student from these rooms.
    public static async Task RevokeRoomAccessAsync(
        IHubContext<ChatHub> hubContext,
        Guid studentId,
        IEnumerable<Guid> chatRoomIds)
    {
        foreach (var (connectionId, connection) in ConnectedStudents)
        {
            if (connection.StudentId != studentId)
                continue;

            foreach (var roomId in chatRoomIds.Distinct())
            {
                if (connection.Rooms.TryRemove(roomId, out _))
                    await hubContext.Clients.Client(connectionId)
                        .SendAsync("ChatAccessRevoked", new { chatRoomId = roomId });
            }
        }
    }

    public static async Task BroadcastRoomEventAsync(
        ChatService chatService, IHubClients<IClientProxy> clients, Guid roomId, string eventName, object payload,
        CancellationToken cancellation = default)
    {
        var joined = ConnectedStudents.Where(entry => entry.Value.Rooms.ContainsKey(roomId)).ToArray();
        if (joined.Length == 0)
            return;

        // Room membership is a subscription. Authorization can change while a socket is connected.
        var eligible = await chatService.GetEligibleRoomRecipientsAsync(
            roomId, joined.Select(entry => entry.Value.StudentId).Distinct().ToArray(), cancellation);

        string[] recipients = joined.Where(entry =>
            eligible.Contains(entry.Value.StudentId) && entry.Value.Rooms.ContainsKey(roomId))
            .Select(entry => entry.Key).ToArray();
        if (recipients.Length > 0)
            await clients.Clients(recipients).SendAsync(eventName, payload, cancellation);
    }

    public async Task JoinRoom(Guid chatRoomId)
    {
        // Gets the student ID from the authenticated connection
        if (!Guid.TryParse(Context.User?.FindFirst("sub")?.Value, out Guid studentId))
        {
            throw new HubException("UNAUTHORIZED");
        }

        // Checks whether the student can access the chat room
        var result = await _chatService.GetChatRoomAsync(studentId, chatRoomId, Context.ConnectionAborted);

        if (result.Error is not null)
        {
            throw new HubException(result.Error);
        }

        if (!ConnectedStudents.TryGetValue(Context.ConnectionId, out var connection))
            throw new HubException("UNAUTHORIZED");

        connection.Rooms.TryAdd(chatRoomId, 0);

        // Recheck access after joining in case enrollment changed.
        var accessAfterJoin = await _chatService.GetChatRoomAsync(
            studentId, chatRoomId, Context.ConnectionAborted);

        if (accessAfterJoin.Error is not null)
        {
            connection.Rooms.TryRemove(chatRoomId, out _);

            throw new HubException(accessAfterJoin.Error);
        }
    }

    public Task LeaveRoom(Guid chatRoomId)
    {
        if (ConnectedStudents.TryGetValue(Context.ConnectionId, out var connection))
            connection.Rooms.TryRemove(chatRoomId, out _);

        return Task.CompletedTask;
    }

    public async Task SendMessage(Guid chatRoomId, string? content)
    {
        // Gets the student ID from the authenticated connection
        if (!Guid.TryParse(Context.User?.FindFirst("sub")?.Value, out Guid studentId))
        {
            throw new HubException("UNAUTHORIZED");
        }

        // Saves the message through ChatService
        var result = await _chatService.SendMessageAsync(
            studentId,
            chatRoomId,
            content,
            Context.ConnectionAborted);

        // Handles service errors
        if (result.Error is not null)
        {
            var errorMessage = result.Error switch
            {
                "CHAT_ROOM_NOT_FOUND" => "Chat room not found.",
                "CHAT_ROOM_INACTIVE" => "This chat room is inactive.",
                "CHAT_ACCESS_DENIED" => "You do not have access to this chat room.",
                "STUDENT_NOT_FOUND" => "Student not found.",
                "INVALID_MESSAGE" => "Message cannot be empty.",
                "MESSAGE_TOO_LONG" => "Message exceeds 2000 characters.",
                _ => "Message could not be sent."
            };

            await Clients.Caller.SendAsync("MessageRejected", new
            {
                code = result.Error,
                message = errorMessage
            }, Context.ConnectionAborted);

            return;
        }

        if (result.Message is null)
        {
            throw new HubException("Message could not be sent.");
        }

        // Broadcasts the saved message to the chat room
        var message = result.Message;

        await BroadcastRoomEventAsync(_chatService, Clients, chatRoomId, "ReceiveMessage", new
        {
            messageId = message.MessageId,
            chatRoomId = message.ChatRoomId,
            studentId = message.StudentId,
            studentName = result.StudentName,
            content = message.Content,
            sentAt = message.SentAt
        });
    }
}
