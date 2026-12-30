using Envygram_API.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Envygram_API.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly EnvygramDbContext _context;

        public ChatHub(EnvygramDbContext context)
        {
            _context = context;
        }

        // Join a conversation's SignalR group
        public async Task JoinConversation(int conversationId)
        {
            // Get the authenticated user's ID
            var userId = Context.UserIdentifier;

            if (string.IsNullOrEmpty(userId))
            {
                throw new HubException(
                    "Unable to identify the authenticated user.");
            }

            // Check whether the user belongs to this conversation.
            var isParticipant = await _context.ConversationParticipants
                .AnyAsync(cp => cp.ConversationId == conversationId &&
                         cp.UserId == userId);

            if (!isParticipant)
            {
                throw new HubException(
                    "You are not a participant in this conversation.");
            }

            // Add this connection to the group.
            await Groups.AddToGroupAsync(Context.ConnectionId, GetConversationGroup(conversationId));
        }

                 // Leave a conversation's SignalR group.
        public async Task LeaveConversation(int conversationId)
        {
            await Groups.RemoveFromGroupAsync(
                Context.ConnectionId,
                GetConversationGroup(conversationId));
        }

        // Generate a consistent group name.
        public static string GetConversationGroup(int conversationId)
        {
            return $"conversation-{conversationId}";
        }
    }
    
}
