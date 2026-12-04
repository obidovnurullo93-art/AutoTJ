using System.Security.Claims;
using AutoTJ.Services.Messages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace AutoTJ.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IMessageService _messageService;

    public ChatHub(IMessageService messageService)
    {
        _messageService = messageService;
    }

    public override async Task OnConnectedAsync()
    {
        if (TryGetUserId(out var userId))
        {
            // Группа по userId — так сервер может адресно отправлять события конкретному
            // пользователю независимо от того, сколько вкладок/устройств у него открыто.
            await Groups.AddToGroupAsync(Context.ConnectionId, userId.ToString());

            // Пользователь только что стал "онлайн" — помечаем все сообщения,
            // адресованные ему, как доставленные, и уведомляем их отправителей.
            await _messageService.MarkDeliveredForUserAsync(userId, Context.ConnectionAborted);
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (TryGetUserId(out var userId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, userId.ToString());
        }

        await base.OnDisconnectedAsync(exception);
    }

    private bool TryGetUserId(out Guid userId)
    {
        var value = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? Context.User?.FindFirstValue("sub");

        return Guid.TryParse(value, out userId);
    }
}
