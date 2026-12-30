# Envygram_API

**Envygram_API** is the backend for the Envygram social network. It is an ASP.NET Core 9 Web API that handles accounts and authentication, posts with image hosting, likes, comments, follows, user profiles, real-time chat over SignalR, and an admin API. It stores data in SQL Server through Entity Framework Core, keeps uploaded images in Cloudinary, and makes post/comment creation idempotent.

If you're setting it up for the first time, start with [Quick start](#quick-start). For a codebase tour, see [How it works](#how-it-works) and [API overview](#api-overview).

## What the API provides

| Area | Capabilities |
|---|---|
| Auth | Register, login (bearer tokens), current user, logout; seeded roles `User`, `Moderator`, `Admin`; account lockout on repeated failed logins |
| Users | Current profile, list of all users with follow status, profile update with profile/cover image upload |
| Posts | Paginated feed, personal posts, post count, create (text and/or image), edit description/replace/remove image, delete; likes toggle |
| Comments | List comments per post, create (idempotent), delete |
| Follows | Toggle follow, followers/following lists, counts |
| Chat | List conversations with last message and unread count, paginated message history, create private conversation, send message (saved and broadcast over SignalR) |
| Admin | List/get users, assign/remove `Moderator`/`Admin` roles (protects the last admin), delete users while preserving their posts |
| Idempotency | `Idempotency-Key` header enforced on post and comment creation; same key + same payload replays the original response; same key + different payload returns `409 Conflict` |

## Tech stack

- **ASP.NET Core 9** Web API (controllers) with built-in OpenAPI document generation
- **Entity Framework Core 9** on **SQL Server** (code-first migrations in `Migrations/`)
- **ASP.NET Core Identity** with bearer tokens and roles
- **SignalR** hub for live chat delivery
- **CloudinaryDotNet** for image upload and deletion

## Prerequisites

- **.NET 9 SDK** — `dotnet --version` should report `9.x`
- **SQL Server** — LocalDB (installed with Visual Studio), SQL Server Express, or a full instance/Docker container
- **EF Core CLI** — install once with `dotnet tool install --global dotnet-ef`
- **Cloudinary account** — grab your cloud name, API key, and API secret from the Cloudinary dashboard

## Quick start

All commands below are run from the `Envygram_API` project folder (the one containing `Envygram_API.csproj`).

```bash
# 1. Restore packages
dotnet restore

# 2. Configure secrets (see "Configuration" for what each value means)
dotnet user-secrets set "ConnectionStrings:EnvygramData" "Server=localhost;Database=EnvygramDb;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "Cloudinary:CloudName" "your-cloud-name"
dotnet user-secrets set "Cloudinary:ApiKey" "your-api-key"
dotnet user-secrets set "Cloudinary:ApiSecret" "your-api-secret"

# 3. Create/update the database from the migrations
dotnet ef database update

# 4. Run the API
dotnet run
```

On startup the API creates the `User`, `Moderator`, and `Admin` roles if they don't exist, checks for a configured admin email, and begins listening on the URL in `Program.cs` (`builder.WebHost.UseUrls("http://0.0.0")` — port 80; see [Configuration](#configuration)).

### Verify it's working

```bash
# Register a user (returns bearer tokens as JSON)
curl -X POST http://localhost:80/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"username":"alice","email":"alice@example.com","password":"Password1","firstName":"Alice","lastName":"Smith"}'

# Log in (returns accessToken, refreshToken, expiresin, and the user profile)
curl -X POST http://localhost:80/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"alice","password":"Password1"}'
```

Copy the `accessToken` from the login response and use it as `Authorization: Bearer <token>` for every other endpoint:

```bash
TOKEN="paste-access-token-here"

# Who am I?
curl http://localhost:80/api/auth/me -H "Authorization: Bearer $TOKEN"

# Create a post (requires an Idempotency-Key header)
curl -X POST http://localhost:80/api/posts/createpost \
  -H "Authorization: Bearer $TOKEN" \
  -H "Idempotency-Key: 3f0c9c2e-1a2b-4c3d-9e8f-7a6b5c4d3e2f" \
  -F "Description=Hello Envygram!"

# Read the feed
curl "http://localhost:80/api/posts/getposts?page=1&pageSize=10" -H "Authorization: Bearer $TOKEN"
```

In Development, the OpenAPI document is served at `/openapi/v1.json`.

### Create an admin account

1. Register an account (via the frontend or the register endpoint above).
2. Point the API at that account's email:
   ```bash
   dotnet user-secrets set "Admin:Email" "alice@example.com"
   ```
3. Restart the API — `AdminSeeder` promotes that user to `Admin` at startup.

> The account must already exist when the API starts, otherwise startup fails with `No registered user was found with email: …`. Don't set `Admin:Email` until after you've registered.

## Configuration

Secrets live in .NET user-secrets, not in `appsettings.json`. Environment variables with the same names (using `__` instead of `:`) work too.

| Key | Required | Purpose |
|---|---|---|
| `ConnectionStrings:EnvygramData` | Yes | SQL Server connection string for `EnvygramDbContext` |
| `Cloudinary:CloudName` | Yes (for uploads) | Cloudinary cloud name |
| `Cloudinary:ApiKey` | Yes (for uploads) | Cloudinary API key |
| `Cloudinary:ApiSecret` | Yes (for uploads) | Cloudinary API secret |
| `Admin:Email` | No | Email of an existing user to promote to `Admin` on startup |

### Networking notes

A few values are hardcoded in `Program.cs` and matter when connecting a frontend:

- **Listen URL** — `builder.WebHost.UseUrls("http://0.0.0")` overrides `launchSettings.json` (`http://localhost:5273` / `https://localhost:7048`). It is meant to bind port 80 on all interfaces; if Kestrel rejects the string, use `http://0.0.0.0:80` or a port of your choice.
- **HTTPS redirect** — `app.UseHttpsRedirection()` is enabled. If you serve plain HTTP (as the frontend defaults expect), either remove that line for local development or host HTTPS and update the frontend URLs to `https://`.
- **CORS** — the `ReactApp` policy currently allows only `http://192.168.1.91:5173`. Add your frontend's origin (for example `http://localhost:5173`) to the `WithOrigins(...)` list.
- **Frontend defaults** — the Envygram frontend calls `http://<same-host>:80/api` and `http://<same-host>:80/hubs/chat`, so an API on port 80 of the same host works with no frontend changes.

## How it works

### Request flow

```
Browser / SignalR client
        │
        ▼
Controllers/          Validate input, check ownership/roles, shape responses
        │
        ├── Repositories/     Read queries for posts/comments/users (DTO projections)
        ├── services/         ICloudinaryService → Cloudinary upload/delete
        ├── Idempotency/      IdempotencyService wraps post/comment creation
        └── Data/             EnvygramDbContext (EF Core) ──► SQL Server
```

- **Controllers** are the entry points (`/api/[controller]`). Most are `[Authorize]`; `AdminController` requires the `Admin` role. They resolve the current user with `UserManager<User>.GetUserAsync(User)` / `GetUserId(User)`.
- **Repositories** (`PostRepository`, `CommentRepository`, `UserRepository`) hold read queries and project straight to DTOs with `AsNoTracking()`.
- **CloudinaryService** uploads images and deletes old ones. Controllers clean up newly uploaded images if the database save fails, and delete replaced/orphaned images after the database commit.
- **SignalR** — `ChatHub` lets a client join a conversation group only if it is a participant. `ChatController.SendMessage` persists the message, updates the conversation timestamp, and broadcasts `ReceiveMessage` through `IHubContext<ChatHub>`.

### Data model

| Entity | Key relationships |
|---|---|
| `User` (Identity) | Has many `Posts`, `Comments`, `LikedPosts`; follows/followers via `Follow` |
| `Post` | `UserId` nullable, `SetNull` on user delete; likes and comments cascade on delete; stores `ImageUrl`/`ImagePublicId` |
| `PostLike` | Composite key `(PostId, UserId)` — one like per user per post |
| `Comment` | Cascades with its post; `UserId` becomes null if the user is deleted |
| `Follow` | Composite key `(FollowerId, FollowingId)`; both FKs use `NoAction` |
| `Conversation` | Has many `ConversationParticipant` (composite key `(ConversationId, UserId)`) and `Message` |
| `Message` | Cascades with conversation; sender FK `NoAction`; indexed on `(ConversationId, SentAt)` and `SenderId` |
| `IdempotencyRecord` | Unique index `(UserId, Operation, Key)`; stores request hash, serialized response, status code, and expiry (24 h); cascades with user |

### Idempotent writes (posts and comments)

Both `POST /api/posts/createpost` and `POST /api/comment/{postId}/createcomment` require a non-empty `Idempotency-Key` header (max 128 chars):

1. The server computes a SHA-256 **request fingerprint** — for posts: trimmed description + SHA-256 of the image bytes; for comments: post id + trimmed comment text.
2. Inside a `Serializable` transaction, `IdempotencyService` looks up an existing, unexpired record for the same `(userId, operation, key)`.
   - **Found, same fingerprint** → replay the stored response and status code (no new post/comment is created).
   - **Found, different fingerprint** → `409 Conflict`: the key was already used for a different request.
   - **Expired** → the old record is replaced.
   - **Not found** → the operation runs, its response and status are saved with a 24-hour expiry, and everything commits together.
3. If the operation throws, the transaction rolls back and the error is returned — the client can retry with the same key.

The frontend stores its pending key in `sessionStorage` so a failed submission can be retried safely.

### Startup seeding

- `RoleSeeder` creates `User`, `Moderator`, and `Admin` roles.
- `AdminSeeder` reads `Admin:Email`; if set, it finds that account and adds it to `Admin` (idempotent).

## Project structure

```
Controllers/
  AuthController.cs       register, login, logout, me
  UserController.cs       me, all users, profile update (multipart images)
  PostsController.cs      feed, personal posts, create/edit/delete, like toggle
  CommentController.cs    list, create (idempotent), delete
  FollowController.cs     toggle follow, followers/following, counts
  ChatController.cs       conversations, messages, send message + SignalR broadcast
  AdminController.cs      user listing/details, roles, safe user deletion
DTOs/                     Request/response contracts (including Admin/ and ChatDTOs/)
models/                   Entities: User, Post, Comment, PostLike, Follow, Chatmodels/*
Data/
  EnvygramDbcontext.cs    DbSets, relationships, keys, indexes
  RoleSeeder.cs           Creates default roles
  AdminSeeder.cs          Promotes configured email to Admin
Repositories/             Interfaces + EF Core implementations
services/                 ICloudinaryService / CloudinaryService
Hubs/ChatHub.cs           JoinConversation / LeaveConversation + group naming
Idempotency/              IIdempotencyService, IdempotencyService, IdempotencyRecord
Migrations/               EF Core migrations
Exceptions/               PostNotFoundException
Program.cs                DI registration, auth, CORS, pipeline, seeding, hub mapping
```

## API overview

All routes are under `/api`. Protected routes require `Authorization: Bearer <accessToken>`. Request/response JSON uses camelCase.

### Auth — `/api/auth`

| Method | Route | Auth | Body / notes |
|---|---|---|---|
| POST | `/register` | – | `{ username, email, password, firstName, lastName }` — creates the account with the `User` role and returns Identity bearer tokens |
| POST | `/login` | – | `{ username, password }` — returns `{ accessToken, expiresin, refreshToken, user }`; repeated failures trigger lockout |
| POST | `/logout` | – | Clears the sign-in cookie |
| GET | `/me` | Yes | Current user's profile |

### Users — `/api/user`

| Method | Route | Auth | Notes |
|---|---|---|---|
| GET | `/me` | Yes | Current user's profile |
| GET | `/all` | Yes | All users with `isFollowedByCurrentUser` |
| PATCH | `/update` | Yes | `multipart/form-data`: `firstName`, `lastName`, `worksAt`, `relationshipStatus`, `livesIn`, `country`, `occupation`, `profileImage`, `coverImage` |

### Posts — `/api/posts`

| Method | Route | Auth | Notes |
|---|---|---|---|
| GET | `/getposts?page=1&pageSize=10` | Yes | Paginated feed; `pageSize` clamped to 1–50; includes author, like count, and whether you liked each post |
| GET | `/getpersonalposts` | Yes | Current user's posts |
| GET | `/getpostcount` | Yes | Number of posts by the current user |
| POST | `/createpost` | Yes | `multipart/form-data`: `description` (max 2000), `image`; **requires `Idempotency-Key`**; text or image required; returns `201` with the new post |
| POST | `/{postId}/like` | Yes | Toggles like; returns `{ isLikedByCurrentUser, likesCount }` |
| PUT | `/{postId}/update` | Yes, author only | `multipart/form-data`: `description`, `image`, `removeImage` (cannot upload and remove at once) |
| DELETE | `/{postId}/delete` | Yes, author only | Deletes the post (likes/comments cascade) and its Cloudinary image |

### Comments — `/api/comment`

| Method | Route | Auth | Notes |
|---|---|---|---|
| GET | `/post/{postId}/comments` | Yes | Comments for a post |
| POST | `/{postId}/createcomment` | Yes | `{ commentMessage }` (max 1000); **requires `Idempotency-Key`**; returns `201` |
| DELETE | `/{commentId}/delete` | Yes, author only | Deletes a comment |

### Follows — `/api/follow`

| Method | Route | Auth | Notes |
|---|---|---|---|
| POST | `/{userId}` | Yes | Toggles follow/unfollow |
| GET | `/{userId}/followers` | Yes | Followers list |
| GET | `/{userId}/following` | Yes | Following list |
| GET | `/{userId}/counts` | Yes | `{ followersCount, followingCount }` |

### Chat — `/api/chat`

| Method | Route | Auth | Notes |
|---|---|---|---|
| GET | `/conversations` | Yes | Your conversations with participants, last message, and unread count, newest activity first |
| GET | `/conversations/{conversationId}/getmessages?page=1&pageSize=30` | Yes, participant only | Paginated messages (`pageSize` 1–100), returned oldest first within the page |
| POST | `/createconversation` | Yes | `{ otherUserId }` — returns the existing private conversation if one already exists, otherwise creates it (`201`) |
| POST | `/conversations/{conversationId}/sendmessage` | Yes, participant only | `{ content }` (1–4000 chars after trim) — saves the message, updates the conversation, broadcasts `ReceiveMessage` |

### Admin — `/api/admin` (requires the `Admin` role)

| Method | Route | Notes |
|---|---|---|
| GET | `/users?pageNumber=1&pageSize=10` | Paginated users (`pageSize` capped at 100) with total counts |
| GET | `/users/{id}` | User details including roles |
| PUT | `/users/{id}/roles/{role}` | Assign `Moderator` or `Admin` |
| DELETE | `/users/{id}/roles/{role}` | Remove `Moderator` or `Admin`; refuses to remove the last admin |
| DELETE | `/users/{id}` | Deletes the account in a transaction: removes their likes and follows, keeps their posts with ownership cleared, then deletes their Cloudinary profile/cover images |

### SignalR hub — `/hubs/chat`

- **Auth:** pass the bearer token as the `access_token` query string — a middleware in `Program.cs` copies it to the `Authorization` header for hub requests. Connect with:
  ```ts
  new HubConnectionBuilder()
    .withUrl("http://<host>:80/hubs/chat", { accessTokenFactory: () => accessToken })
    .withAutomaticReconnect()
    .build();
  ```
- **Client → server:** `JoinConversation(conversationId)` (throws if you're not a participant), `LeaveConversation(conversationId)`.
- **Server → client:** `ReceiveMessage` with `{ id, conversationId, content, senderId, senderUserName, senderProfilePicture, sentAt, editedAt }`.

## Database changes

```bash
# After changing entities or DbContext configuration:
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

To start over, drop the database and run `dotnet ef database update` again.

## Troubleshooting

| Symptom | Cause / fix |
|---|---|
| Startup throws `No registered user was found with email: …` | `Admin:Email` is set to an email that hasn't registered yet — register first or remove the key |
| Startup fails parsing `http://0.0.0` | Change the `UseUrls` value in `Program.cs` to `http://0.0.0.0:80` (or another port) and update the frontend URL |
| Login/register requests fail from the browser with CORS | Add your frontend origin to the `ReactApp` CORS policy in `Program.cs` |
| Image upload returns 500 | Missing or invalid `Cloudinary:*` secrets, or a rejected file |
| `Idempotency-Key header is required` (400) | Send a unique key per logical post/comment creation; reuse it only when retrying the same payload |
| `409 Conflict` on create | That key was already used for a different description/image/comment — generate a new key |
| `dotnet ef` not recognized | Install the tool: `dotnet tool install --global dotnet-ef`, then reopen the terminal |
| First run fails opening the database | Check the connection string; make sure SQL Server is running and the DB user can create databases |

## Limitations / possible next steps

- The API issues refresh tokens, but there is no `/auth/refresh` endpoint yet, and logout does not revoke already-issued bearer tokens.
- Conversation unread counts rely on `ConversationParticipant.LastReadAt`, which is never updated by an endpoint yet, so unread badges don't clear.
- Opening a new conversation or liking a post has no idempotency/concurrency handling beyond database constraints.
- No automated tests yet.

## Related repositories

- **[Envygram](../Envygram)** — React + TypeScript frontend (feed, profile, real-time chat)
