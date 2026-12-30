using Envygram_API.Data;
using Envygram_API.DTOs.ChatDTOs;
using Envygram_API.Hubs;
using Envygram_API.models;
using Envygram_API.models.Chatmodels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Envygram_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ChatController : ControllerBase
    {
        private readonly EnvygramDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IHubContext<ChatHub> _hubContext;

        public ChatController(
            EnvygramDbContext context,
            UserManager<User> userManager,
            IHubContext<ChatHub> hubContext
            )
        {
            _context = context;
            _userManager = userManager;
            _hubContext = hubContext;
        }

        [HttpGet("conversations")]
        public async Task<IActionResult> GetConversations()
        {
            // 1. Get the currently authenticated user.
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Unauthorized();

            // 2. Retrieve conversations belonging to this user.
            var conversations = await _context.Conversations
                .Where(c => c.Participants.Any(
                    p => p.UserId == currentUser.Id))
                .Select(c => new ConversationResponse
                {
                    Id = c.Id,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt,

                    // 3. Get participants.
                    Participants = c.Participants.Select(p =>
                        new ConversationParticipantResponse
                        {
                            UserId = p.UserId,
                            UserName = p.User.UserName ?? "Unknown",
                            ProfilePicture = p.User.ProfilePicture
                        }).ToList(),

                    // 4. Get the latest message.
                    LastMessage = c.Messages
                        .OrderByDescending(m => m.SentAt)
                        .ThenByDescending(m => m.Id)
                        .Select(m => new LastMessageResponse
                        {
                            Id = m.Id,
                            Content = m.Content,
                            SenderId = m.SenderId,
                            SentAt = m.SentAt
                        })
                        .FirstOrDefault(),


                    // 5. Count unread messages.
                    UnreadCount = c.Messages.Count(m =>
                        m.SenderId != currentUser.Id &&
                        c.Participants.Any(p =>
                            p.UserId == currentUser.Id &&
                            (!p.LastReadAt.HasValue ||
                             m.SentAt > p.LastReadAt.Value)
                        ))
                })
                .OrderByDescending(c => c.UpdatedAt)
                .ToListAsync();

            return Ok(conversations);
        }


        [HttpGet("conversations/{conversationId:int}/getmessages")]
        public async Task<IActionResult> GetConversations(int conversationId, [FromQuery] int page = 1, [FromQuery] int pageSize = 30)
        {
            // 1. Get the currently authenticated user.
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Unauthorized();

            // 2. Validate pagination parameters.
            if (page < 1)
            {
                return BadRequest(new
                {
                    message = "Page must be greater than zero."
                });
            }

            if (pageSize < 1 || pageSize > 100)
            {
                return BadRequest(new
                {
                    message = "Page size must be between 1 and 100."
                });
            }

            var conversationExists = await _context.Conversations.AnyAsync(c => c.Id == conversationId);

            if(!conversationExists)
            {
                return NotFound(new
                {
                    message = "Conversation not found."
                });
            }

            var isUserAParticipant = await _context.ConversationParticipants
                .AnyAsync(cp =>
                cp.ConversationId == conversationId &&
                cp.UserId == currentUser.Id);

            if (!isUserAParticipant)
            {
                return Forbid("User is not part of the conversation");
            }

            // 4. Get the total number of messages.
            var totalCount = await _context.Messages
                .CountAsync(m => m.ConversationId == conversationId);

            var messages = await _context.Messages
                            .Where(m => m.ConversationId == conversationId)
                            .OrderByDescending(m => m.SentAt)
                            .ThenByDescending(m => m.Id)
                            .Skip((page - 1) * pageSize)
                            .Take(pageSize)
                            .Select(m => new MessageResponse
                            {
                                Id = m.Id,
                                ConversationId = m.ConversationId,
                                Content = m.Content,
                                SenderId = m.SenderId,
                                SenderUserName = m.Sender.UserName ?? "Unknown",
                                SenderProfilePicture = m.Sender.ProfilePicture,
                                SentAt = m.SentAt,
                                EditedAt = m.EditedAt
                            }).ToListAsync();

            // Reverse the page so messages appear oldest first.
            messages.Reverse();


            //Build the paginated response.
            var response = new MessagePageResponse
            {
                Messages = messages,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(
                    (double)totalCount / pageSize)
            };

            return Ok(response);

        }

        [HttpPost("createconversation")]
        public async Task<IActionResult> CreateConversation(
        [FromBody] CreateConversationRequest request)
        {
            // 1. Get the currently authenticated user.
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Unauthorized();

            // 2. Prevent users from chatting with themselves.
            if (currentUser.Id == request.OtherUserId)
            {
                return BadRequest(new
                {
                    message = "You cannot create a conversation with yourself."
                });
            }

            // 3. Check whether the other user exists.
            var otherUser = await _userManager.FindByIdAsync(
                request.OtherUserId
            );

            if (otherUser == null)
            {
                return NotFound(new
                {
                    message = "User not found."
                });
            }

            // 4. Look for an existing private conversation.
            var existingConversation = await _context.Conversations
                .Include(c => c.Participants)
                .ThenInclude(p => p.User)
                .Where(c =>
                    c.Participants.Count() == 2 &&
                    c.Participants.Any(p =>
                        p.UserId == currentUser.Id) &&
                    c.Participants.Any(p =>
                        p.UserId == otherUser.Id))
                .FirstOrDefaultAsync();

            if (existingConversation != null)
            {
                return Ok(MapConversation(existingConversation));
            }

            // 5. Create a new conversation.
            var conversation = new Conversation
            {
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                Participants = new List<ConversationParticipant>
        {
            new ConversationParticipant
            {
                UserId = currentUser.Id
            },
            new ConversationParticipant
            {
                UserId = otherUser.Id
            }
        }
            };

            _context.Conversations.Add(conversation);

            await _context.SaveChangesAsync();

            // 6. Return the newly created conversation.
            var response = MapConversation(conversation);

           
            return StatusCode(
                StatusCodes.Status201Created,
                response
            );
        }

        private static ConversationResponse MapConversation(Conversation conversation)
        {
            return new ConversationResponse
            {
                Id = conversation.Id,
                CreatedAt = conversation.CreatedAt,
                UpdatedAt = conversation.UpdatedAt,

                Participants = conversation.Participants.Select(p =>
                    new ConversationParticipantResponse
                    {
                        UserId = p.UserId,
                        UserName = p.User.UserName ?? "Unknown",
                        ProfilePicture = p.User.ProfilePicture
                    })
            };
        }


        [HttpPost("conversations/{conversationId:int}/sendmessage")]
        public async Task<IActionResult> SendMessage(
            int conversationId,
            [FromBody] SendMessageRequest request)
        {
            // 1. Get the currently authenticated user.
            var currentUser = await _userManager.GetUserAsync(User);

            if (currentUser == null)
                return Unauthorized();

            // 2. Validate the message content.
            var content = request.Content.Trim();

            if (string.IsNullOrWhiteSpace(content))
            {
                return BadRequest(new
                {
                    message = "Message cannot be empty."
                });
            }

            if (content.Length > 4000)
            {
                return BadRequest(new
                {
                    message = "Message cannot exceed 4000 characters."
                });
            }

            // 3. Find the conversation and verify membership.
            var conversation = await _context.Conversations
                .Where(c => c.Id == conversationId && c.Participants.Any(p => p.UserId == currentUser.Id))
                .FirstOrDefaultAsync();

            if (conversation == null)
            {
                return NotFound(new
                {
                    message = "Conversation not found."
                });
            }

            // 4. Create the message.
            var message = new Message
            {
                Content = content,
                ConversationId = conversationId,
                SenderId = currentUser.Id,
                SentAt = DateTime.UtcNow
            };

            // 5. Update the conversation's activity timestamp.
            conversation.UpdatedAt = message.SentAt;

            // 6. Save both changes to SQL Server.
            _context.Messages.Add(message);

            await _context.SaveChangesAsync();

            // 7. Build the response.
            var response = new MessageResponse
            {
                Id = message.Id,
                ConversationId = message.ConversationId,
                Content = message.Content,
                SenderId = currentUser.Id,
                SenderUserName = currentUser.UserName ?? "Unknown",
                SenderProfilePicture = currentUser.ProfilePicture,
                SentAt = message.SentAt,
                EditedAt = message.EditedAt
            };

            // Broadcast the saved message to the conversation group.
            await _hubContext.Clients
                .Group(ChatHub.GetConversationGroup(conversationId))
                .SendAsync("ReceiveMessage", response);


            return StatusCode(
                StatusCodes.Status201Created,
                response
            );
        }

    }

}
