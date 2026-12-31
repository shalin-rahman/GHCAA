using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using GHCAA.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;

namespace GHCAA.Infrastructure.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<UserService> _logger;
        private readonly ITokenService _tokenService;
        private readonly IOptions<AppSettingsOptions> _appSettings;
        private readonly IActivityService _activityService;
        private const string PasswordChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

        public UserService(ApplicationDbContext db, ILogger<UserService> logger, ITokenService tokenService, IOptions<AppSettingsOptions> appSettings, IActivityService activityService)
        {
            _db = db;
            _logger = logger;
            _tokenService = tokenService;
            _appSettings = appSettings;
            _activityService = activityService;
        }

        public async Task<User> CreateUserAccountAsync(int memberId, string username, string password, CancellationToken cancellationToken = default)
        {
            username = username.Replace(" ", "");
            password = password.Replace(" ", "");

            // Check if user already exists for this member
            var existingUser = await _db.Users.FirstOrDefaultAsync(u => u.MemberId == memberId, cancellationToken);
            if (existingUser != null)
            {
                _logger.LogWarning("User account already exists for MemberId {MemberId}", memberId);
                throw new InvalidOperationException($"User account already exists for member {memberId}");
            }

            // Check if username is already taken
            var usernameExists = await _db.Users.AnyAsync(u => u.Username == username, cancellationToken);
            if (usernameExists)
            {
                _logger.LogWarning("Username {Username} is already taken", username);
                throw new InvalidOperationException($"Username '{username}' is already taken");
            }

            // Hash password using BCrypt
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(password);

            // Create user
            var user = new User
            {
                Username = username,
                PasswordHash = passwordHash,
                MemberId = memberId,
                CreatedAt = DateTime.UtcNow,
                IsActive = true,
                MustChangePassword = true // Force change on first login
            };

            await _db.Users.AddAsync(user, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("User account created for MemberId {MemberId} with Username {Username}", memberId, username);

            return user;
        }

        public async Task<User> CreateSystemAdminAsync(string username, string password, string roleName, CancellationToken cancellationToken = default)
        {
            var usernameExists = await _db.Users.AnyAsync(u => u.Username == username, cancellationToken);
            if (usernameExists) throw new InvalidOperationException($"Username '{username}' is already taken");

            var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == roleName, cancellationToken);
            if (role == null) throw new InvalidOperationException($"Role '{roleName}' does not exist");

            var user = new User
            {
                Username = username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                MemberId = null, // System-level admin
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            user.Roles.Add(role);
            await _db.Users.AddAsync(user, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("System {Role} account created: {Username}", roleName, username);
            return user;
        }

        public async Task<IEnumerable<User>> GetAllUsersAsync(CancellationToken cancellationToken = default)
        {
            return await _db.Users
                .Include(u => u.Roles)
                .Include(u => u.Member)
                .ToListAsync(cancellationToken);
        }

        public async Task<bool> ChangePasswordAsync(int userId, string oldPassword, string newPassword, CancellationToken cancellationToken = default)
        {
            var user = await _db.Users.FindAsync(new object[] { userId }, cancellationToken);
            if (user == null) return false;

            if (!BCrypt.Net.BCrypt.Verify(oldPassword, user.PasswordHash))
            {
                return false;
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            user.MustChangePassword = false;
            user.RotateSecurityStamp(); // S5.4: invalidate existing JWTs
            await _db.SaveChangesAsync(cancellationToken);
            // A rotated SecurityStamp only invalidates access tokens — /api/auth/refresh mints a
            // fresh one carrying the new stamp and sails through, so a still-valid refresh token
            // must be revoked too or this "kill switch" is a no-op against it.
            await _tokenService.RevokeAllRefreshTokensAsync(userId, cancellationToken);
            return true;
        }

        public async Task<bool> DeleteSystemAdminAsync(int userId, CancellationToken cancellationToken = default)
        {
            // Only non-member (system-created) admin accounts may be hard-deleted here.
            // Member-linked accounts are the member's portal login and must be managed
            // via member archive/restore instead, to avoid silently locking a member out.
            var user = await _db.Users.FindAsync(new object[] { userId }, cancellationToken);
            if (user == null || user.MemberId != null || IsProtectedUsername(user.Username)) return false;
            if (await HasElectionRecordsAsync(userId, cancellationToken)) return false;

            _db.Users.Remove(user);
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("System admin account deleted: {UserId}", userId);
            return true;
        }

        // Every Restrict key from an election table to Users. A new one added there belongs here too.
        public async Task<bool> HasElectionRecordsAsync(int userId, CancellationToken cancellationToken = default) =>
            await _db.ElectionAppointments.AnyAsync(x => x.UserId == userId, cancellationToken)
            || await _db.ElectionApprovals.AnyAsync(x => x.RequestedByUserId == userId || x.ApprovedByUserId == userId || x.RejectedByUserId == userId || x.ExecutedByUserId == userId, cancellationToken)
            || await _db.ElectionRulesUnlocks.AnyAsync(x => x.OpenedByUserId == userId || x.ClosedByUserId == userId, cancellationToken)
            || await _db.ScrutinyDecisions.AnyAsync(x => x.DecidedByUserId == userId, cancellationToken)
            || await _db.ElectionPurgeRecords.AnyAsync(x => x.RequestedByUserId == userId || x.ApprovedByUserId == userId, cancellationToken)
            || await _db.ElectionConflictDeclarations.AnyAsync(x => x.DeclaredByUserId == userId, cancellationToken)
            || await _db.ElectionFormPrints.AnyAsync(x => x.PrintedByUserId == userId || x.RevokedByUserId == userId, cancellationToken)
            || await _db.ElectionPaperCounts.AnyAsync(x => x.EnteredByUserId == userId || x.ApprovedByUserId == userId, cancellationToken)
            || await _db.ElectionRecountRequests.AnyAsync(x => x.DecidedByUserId == userId || x.RecordedByUserId == userId || x.RecountedByUserId == userId, cancellationToken);

        public async Task<bool> SetUserActiveAsync(int userId, bool isActive, CancellationToken cancellationToken = default)
        {
            var user = await _db.Users.FindAsync(new object[] { userId }, cancellationToken);
            if (user == null || IsProtectedUsername(user.Username)) return false;

            user.IsActive = isActive;
            if (!isActive)
            {
                // Same reasoning as ChangePasswordAsync: disabling an account must kill both
                // the access token (via the stamp) and any still-valid refresh token, or the
                // account can keep working until its current JWT happens to expire.
                user.RotateSecurityStamp();
                await _tokenService.RevokeAllRefreshTokensAsync(userId, cancellationToken);
            }
            await _db.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("User {UserId} set to IsActive={IsActive}", userId, isActive);
            return true;
        }

        public async Task<bool> RecordFailedPasswordAsync(int userId, CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;
            var lockoutUntil = now.AddMinutes(Constants.Login.LockoutMinutes);
            var updated = await _db.Users
                .Where(u => u.Id == userId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.FailedLoginAttempts, u => u.FailedLoginAttempts + 1)
                    .SetProperty(u => u.LockoutUntil, u => u.FailedLoginAttempts + 1 >= Constants.Login.MaxFailedAttempts ? lockoutUntil : u.LockoutUntil),
                    cancellationToken);
            return updated == 1;
        }

        public async Task<bool> ResetFailedPasswordsAsync(int userId, CancellationToken cancellationToken = default)
        {
            var updated = await _db.Users
                .Where(u => u.Id == userId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(u => u.FailedLoginAttempts, 0)
                    .SetProperty(u => u.LockoutUntil, (DateTime?)null), cancellationToken);
            return updated == 1;
        }

        public async Task<bool> UnlockUserAsync(int userId, int adminId, CancellationToken cancellationToken = default)
        {
            var user = await _db.Users.Where(u => u.Id == userId)
                .Select(u => new { u.MemberId })
                .FirstOrDefaultAsync(cancellationToken);
            if (user == null)
                return false;

            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
            await ResetFailedPasswordsAsync(userId, cancellationToken);
            await _db.UserAuthenticators.IgnoreQueryFilters()
                .Where(a => a.UserId == userId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.FailedAttempts, 0)
                    .SetProperty(a => a.LockedUntil, (DateTime?)null), cancellationToken);
            await _activityService.LogActivityAsync(user.MemberId, Constants.Authenticator.AdminUnlockAuditType,
                $"Account unlocked for user {userId} by SuperAdmin {adminId}.", adminId, cancellationToken: cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            _logger.LogWarning("Account unlocked for user {UserId} by SuperAdmin {AdminId}", userId, adminId);
            return true;
        }

        // Protected usernames (AppSettings:ProtectedSuperAdmins) can't be deleted or disabled
        // through the admin API — same list ProtectedSuperAdminSeeder re-grants SuperAdmin to on
        // every boot, so disabling one here would just be undone (for the role) on next deploy
        // while leaving the account confusingly half-locked in the meantime.
        private bool IsProtectedUsername(string username)
        {
            if (string.Equals(username, Constants.CreatorAccount.Username, StringComparison.OrdinalIgnoreCase))
                return true;
            var protectedUsernames = _appSettings.Value.ProtectedSuperAdmins;
            return protectedUsernames.Contains(username, StringComparer.OrdinalIgnoreCase);
        }

        public async Task<(bool Success, string? ResetUrl)> SendAdminPasswordResetLinkAsync(int userId, CancellationToken cancellationToken = default)
        {
            var user = await _db.Users.FindAsync(new object[] { userId }, cancellationToken);
            if (user == null) return (false, null);

            var token = Guid.NewGuid().ToString("N");
            user.ResetToken = token;
            user.ResetTokenExpiry = DateTime.UtcNow.AddHours(24);
            await _db.SaveChangesAsync(cancellationToken);

            // Same reasoning as the member-facing reset (MemberService.SendAdminPasswordResetLinkAsync):
            // a token issued before the reset must not survive it.
            await _tokenService.RevokeAllRefreshTokensAsync(userId, cancellationToken);

            _logger.LogInformation("Admin password reset initiated for system account {UserId}", userId);

            // System admin accounts carry no email address, so there is nothing to send this to.
            // The URL goes back to the caller (RolesController) for the acting SuperAdmin to copy
            // and hand over manually, rather than being emailed like a member's reset link.
            var clientUrl = _appSettings.Value.ClientUrl;
            var resetUrl = $"{clientUrl}/reset-password?email={Uri.EscapeDataString(user.Username)}&token={token}";
            return (true, resetUrl);
        }

        public string GenerateDefaultPassword()
        {
            return new string(Enumerable.Range(0, 8)
                .Select(_ => PasswordChars[RandomNumberGenerator.GetInt32(PasswordChars.Length)])
                .ToArray());
        }
    }
}
