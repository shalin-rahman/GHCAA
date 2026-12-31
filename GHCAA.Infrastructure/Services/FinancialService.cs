using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using GHCAA.Infrastructure.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GHCAA.Infrastructure.Services
{
    public class FinancialService : IFinancialService
    {
        private readonly ApplicationDbContext _db;
        private readonly ICommunicationService _communication;
        private readonly INotificationService _notification;
        private readonly IFileStorageService _storage;
        private readonly IRealTimeService _realTime;
        private readonly ILogger<FinancialService> _logger;
        private readonly IOptions<GeneralSettingsOptions> _generalSettings;
        private readonly IUserService _userService;
        private readonly IActivityService _activityService;
        private readonly IGamificationService _gamification;
        private readonly IOrgConfigService _orgConfigService;
        private readonly IServiceProvider _serviceProvider;

        public FinancialService(
            ApplicationDbContext db,
            ICommunicationService communication,
            INotificationService notification,
            IFileStorageService storage,
            IRealTimeService realTime,
            ILogger<FinancialService> logger,
            IOptions<GeneralSettingsOptions> generalSettings,
            IUserService userService,
            IActivityService activityService,
            IGamificationService gamification,
            IOrgConfigService orgConfigService,
            IServiceProvider serviceProvider)
        {
            _db = db;
            _communication = communication;
            _notification = notification;
            _storage = storage;
            _realTime = realTime;
            _logger = logger;
            _generalSettings = generalSettings;
            _userService = userService;
            _activityService = activityService;
            _gamification = gamification;
            _orgConfigService = orgConfigService;
            _serviceProvider = serviceProvider;
        }

        public async Task<IEnumerable<PaymentHistoryDto>> GetMemberPaymentHistoryAsync(int memberId, CancellationToken cancellationToken = default)
        {
            var history = await _db.PaymentHistories
                .AsNoTracking()
                .Where(p => p.MemberId == memberId)
                .OrderByDescending(p => p.PaidAt)
                .ToListAsync(cancellationToken);

            return history.Select(MapToPaymentDto);
        }

        public async Task<PaymentHistoryDto> RecordPaymentAsync(CreatePaymentHistoryDto dto, CancellationToken cancellationToken = default)
        {
            var payment = new PaymentHistory
            {
                MemberId = dto.MemberId,
                TransactionId = dto.TransactionId,
                Amount = dto.Amount,
                PaidAt = DateTime.SpecifyKind(dto.PaidAt, DateTimeKind.Utc),
                Status = Enums.PaymentStatus.Pending,
                FinancialCategory = dto.FinancialCategory,
                PaymentMethod = dto.PaymentMethod,
                Notes = dto.Notes
            };

            await _db.PaymentHistories.AddAsync(payment, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);

            // 82.32: a guest (no MemberId — an event that AllowNonMembers) has no member folder to
            // store a receipt against and no member record to email or notify. IFileStorageService,
            // the email templates and in-app notifications are all keyed by a real member id, so
            // none of that is attempted for a guest payment; it stays recorded, just without those
            // side effects. Capturing guest contact details for a receipt/notification path is
            // separate feature work, not part of stopping the crash this guarded.
            if (payment.MemberId.HasValue)
            {
                var memberId = payment.MemberId.Value;

                // Handle Receipt Upload if present
                if (dto.Receipt != null)
                {
                    using var ms = new MemoryStream();
                    await dto.Receipt.CopyToAsync(ms, cancellationToken);
                    ms.Position = 0;

                    var path = await _storage.SaveFileAsync(ms, dto.Receipt.FileName, memberId, Enums.FileUploadType.PaymentProof, cancellationToken);

                    payment.ReceiptPath = path;

                    // Track in FileUploads table too
                    var fu = new FileUpload
                    {
                        MemberId = memberId,
                        UploadType = Enums.FileUploadType.PaymentProof,
                        FileName = dto.Receipt.FileName,
                        FilePath = path,
                        SizeBytes = dto.Receipt.Length
                    };
                    await _db.FileUploads.AddAsync(fu, cancellationToken);

                    await _db.SaveChangesAsync(cancellationToken);
                }

                // Send Notification
                // We use simple fire-and-forget or await? The interface awaits.
                // Using try-catch for notification to not block payment recording if email fails?
                // Existing code awaited it. keeping it consistent.
                try
                {
                    await _communication.SendIndividualEmailAsync(memberId, Constants.TemplateCodes.PaymentReceived, new Dictionary<string, string>
                    {
                        { "Amount", payment.Amount.ToString("N2") },
                        { "TrxID", payment.TransactionId }
                    }, cancellationToken);
                }
                catch
                {
                    // Log warning? For now just continue as payment is recorded.
                }

                // In-app notification: same PAYMENT_RECEIVED template the email above just used,
                // so an admin editing that template changes both channels at once (82.21).
                await _notification.CreateNotificationFromTemplateAsync(
                    memberId,
                    Constants.TemplateCodes.PaymentReceived,
                    Enums.NotificationType.GeneralSystem,
                    fallbackTitle: "Payment Recorded",
                    fallbackMessage: $"Your payment of {payment.Amount:N2} (TrxID: {payment.TransactionId}) has been received and is pending verification.",
                    templateVars: new Dictionary<string, string>
                    {
                        { "Amount", payment.Amount.ToString("N2") },
                        { "TrxID", payment.TransactionId }
                    },
                    targetUrl: "/portal/payments",
                    cancellationToken: cancellationToken);
            }

            return MapToPaymentDto(payment);
        }

        public async Task<bool> UpdatePaymentStatusAsync(int paymentId, Enums.PaymentStatus status, string? notes = null, CancellationToken cancellationToken = default)
        {
            var payment = await _db.PaymentHistories.FindAsync(new object[] { paymentId }, cancellationToken);
            if (payment == null) return false;

            payment.Status = status;
            if (!string.IsNullOrEmpty(notes))
            {
                payment.Notes = string.IsNullOrEmpty(payment.Notes) ? notes : $"{payment.Notes} | {notes}";
            }

            FinancialRecord? ledgerRow = null;
            if (status == Enums.PaymentStatus.Completed
                && !await _db.FinancialRecords.IgnoreQueryFilters().AnyAsync(r => r.PaymentHistoryId == paymentId, cancellationToken))
            {
                ledgerRow = LedgerEntries.ForPayment(payment, adminId: 0);
                _db.FinancialRecords.Add(ledgerRow);
            }

            try
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
                await _db.SaveChangesAsync(cancellationToken);
                if (ledgerRow != null) await LinkSingleOpenDueAsync(payment, DateTime.UtcNow, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateException) when (ledgerRow != null)
            {
                // Two callbacks for one payment can arrive together. The one that lost the unique
                // index has nothing left to do.
                _db.Entry(ledgerRow).State = EntityState.Detached;
                _db.Entry(payment).State = EntityState.Detached;
                if (!await _db.FinancialRecords.IgnoreQueryFilters().AnyAsync(r => r.PaymentHistoryId == paymentId, cancellationToken)) throw;
                return true;
            }

            if (status == Enums.PaymentStatus.Completed)
            {
                // 82.32: a guest payment (MemberId null) has nobody to notify — the admin alert
                // below still fires either way, since that one is not member-scoped.
                if (payment.MemberId.HasValue)
                {
                    // PAYMENT_STATUS_UPDATED already exists as a seeded template with no live email
                    // caller; routing this notification through it (82.21) means it stops being dead data.
                    await _notification.CreateNotificationFromTemplateAsync(
                        payment.MemberId.Value,
                        Constants.TemplateCodes.PaymentStatusUpdated,
                        Enums.NotificationType.GeneralSystem,
                        fallbackTitle: "Payment Verified",
                        fallbackMessage: $"Your payment of {payment.Amount:N2} has been successfully verified.",
                        templateVars: new Dictionary<string, string>
                        {
                            { "TrxID", payment.TransactionId },
                            { "Status", status.ToString() }
                        },
                        targetUrl: "/finance/history",
                        cancellationToken: cancellationToken);
                }

                // Trigger Live Admin Alert (Real-time Audit Trace)
                await _realTime.SendAdminAlertAsync("NEW_PAYMENT", new
                {
                    MemberId = payment.MemberId,
                    Amount = payment.Amount,
                    TransactionId = payment.TransactionId,
                    Timestamp = DateTime.UtcNow
                });
            }

            return true;
        }

        public async Task<IReadOnlyList<PendingPaymentDto>> GetPendingPaymentsAsync(CancellationToken cancellationToken = default)
        {
            var pending = await _db.PaymentHistories
                .AsNoTracking()
                .Where(p => p.Status == Enums.PaymentStatus.Pending)
                .OrderBy(p => p.PaidAt).ThenBy(p => p.Id)
                .Select(p => new
                {
                    p.Id,
                    p.MemberId,
                    p.Amount,
                    p.TransactionId,
                    p.ReceiptPath,
                    p.PaidAt,
                    p.FinancialCategory
                })
                .ToListAsync(cancellationToken);

            var memberIds = pending.Where(p => p.MemberId.HasValue).Select(p => p.MemberId!.Value).Distinct().ToList();
            // The Member query filter hides archived members, which left their pending rows nameless.
            var members = await _db.Members
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(m => memberIds.Contains(m.Id))
                .Select(m => new { m.Id, m.FullName, m.IsArchived })
                .ToDictionaryAsync(m => m.Id, cancellationToken);
            var openDues = await _db.MembershipDues
                .AsNoTracking()
                .Where(d => memberIds.Contains(d.MemberId) && !d.IsPaid && d.PaymentHistoryId == null)
                .Select(d => new { d.Id, d.MemberId, d.Amount })
                .ToListAsync(cancellationToken);

            return pending.Select(p =>
            {
                int? dueId = null;
                if (p.MemberId.HasValue && p.FinancialCategory == Enums.FinancialCategory.MembershipFee)
                {
                    var fits = openDues.Where(d => d.MemberId == p.MemberId.Value && d.Amount == p.Amount).Take(2).ToList();
                    if (fits.Count == 1) dueId = fits[0].Id;
                }

                var member = p.MemberId.HasValue && members.TryGetValue(p.MemberId.Value, out var m) ? m : null;
                return new PendingPaymentDto
                {
                    Id = p.Id,
                    MemberId = p.MemberId,
                    MemberName = member?.FullName,
                    MemberArchived = member?.IsArchived ?? false,
                    DueId = dueId,
                    Amount = p.Amount,
                    TransactionReference = p.TransactionId,
                    ProofPath = p.ReceiptPath,
                    SubmittedAt = p.PaidAt
                };
            }).ToList();
        }

        public async Task<PaymentReviewResult> VerifyPaymentAsync(int paymentId, int adminUserId, CancellationToken cancellationToken = default)
        {
            var payment = await _db.PaymentHistories.AsNoTracking().FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken);
            if (payment == null) return new PaymentReviewResult { Outcome = PaymentReviewOutcome.NotFound };
            if (payment.Status != Enums.PaymentStatus.Pending) return new PaymentReviewResult { Outcome = PaymentReviewOutcome.Settled };

            if (await MatchesNoOpenDueAsync(payment, cancellationToken))
                return new PaymentReviewResult { Outcome = PaymentReviewOutcome.AmountMismatch };

            var now = DateTime.UtcNow;
            int? dueId = null;
            // One transaction, so a payment is never left Completed with its due still open or its
            // ledger row missing.
            await using (var transaction = await _db.Database.BeginTransactionAsync(cancellationToken))
            {
                // The Status guard in the WHERE makes a second admin acting at the same moment get Settled
                // instead of a second notification.
                var claimed = await _db.PaymentHistories
                    .Where(p => p.Id == paymentId && p.Status == Enums.PaymentStatus.Pending)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(p => p.Status, Enums.PaymentStatus.Completed)
                        .SetProperty(p => p.UpdatedAt, now)
                        .SetProperty(p => p.UpdatedByAdminId, adminUserId), cancellationToken);
                if (claimed == 0) return new PaymentReviewResult { Outcome = PaymentReviewOutcome.Settled };

                dueId = await LinkSingleOpenDueAsync(payment, now, cancellationToken);

                _db.FinancialRecords.Add(LedgerEntries.ForPayment(payment, adminUserId));
                await _db.SaveChangesAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            }

            await AfterReviewAsync(payment, adminUserId, Enums.PaymentStatus.Completed, dueId, null, cancellationToken);
            return new PaymentReviewResult { Outcome = PaymentReviewOutcome.Done, DueId = dueId };
        }

        public async Task<PaymentReviewResult> RejectPaymentAsync(int paymentId, int adminUserId, string reason, CancellationToken cancellationToken = default)
        {
            var trimmed = (reason ?? string.Empty).Trim();
            var visible = trimmed.Count(c => !char.IsWhiteSpace(c) && !char.IsControl(c));
            if (visible < Constants.PaymentReview.MinReasonLength || trimmed.Length > Constants.PaymentReview.MaxReasonLength)
                return new PaymentReviewResult { Outcome = PaymentReviewOutcome.InvalidReason };

            var payment = await _db.PaymentHistories.AsNoTracking().FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken);
            if (payment == null) return new PaymentReviewResult { Outcome = PaymentReviewOutcome.NotFound };
            if (payment.Status != Enums.PaymentStatus.Pending) return new PaymentReviewResult { Outcome = PaymentReviewOutcome.Settled };

            var now = DateTime.UtcNow;
            var claimed = await _db.PaymentHistories
                .Where(p => p.Id == paymentId && p.Status == Enums.PaymentStatus.Pending)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.Status, Enums.PaymentStatus.Failed)
                    .SetProperty(p => p.RejectionReason, trimmed)
                    .SetProperty(p => p.UpdatedAt, now)
                    .SetProperty(p => p.UpdatedByAdminId, adminUserId), cancellationToken);
            if (claimed == 0) return new PaymentReviewResult { Outcome = PaymentReviewOutcome.Settled };

            await AfterReviewAsync(payment, adminUserId, Enums.PaymentStatus.Failed, null, trimmed, cancellationToken);
            return new PaymentReviewResult { Outcome = PaymentReviewOutcome.Done };
        }

        // Call inside the transaction that completes the payment.
        private async Task<int?> LinkSingleOpenDueAsync(PaymentHistory payment, DateTime paidAt, CancellationToken cancellationToken)
        {
            var dueId = await FindSingleOpenDueIdAsync(payment, cancellationToken);
            if (!dueId.HasValue) return null;

            // Guarded in the WHERE, so two payments completed together cannot both take one due.
            var linked = await _db.MembershipDues
                .Where(d => d.Id == dueId.Value && !d.IsPaid && d.PaymentHistoryId == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(d => d.IsPaid, true)
                    .SetProperty(d => d.PaymentDate, paidAt)
                    .SetProperty(d => d.PaymentHistoryId, payment.Id), cancellationToken);
            return linked == 1 ? dueId : null;
        }

        // Only a membership fee settles a due, and only when exactly one unpaid due of that member
        // has the same amount. A declaration carries no due id, so anything looser could mark the
        // wrong year paid.
        private async Task<int?> FindSingleOpenDueIdAsync(PaymentHistory payment, CancellationToken cancellationToken)
        {
            if (!payment.MemberId.HasValue || payment.FinancialCategory != Enums.FinancialCategory.MembershipFee) return null;

            var fits = await _db.MembershipDues
                .Where(d => d.MemberId == payment.MemberId.Value && !d.IsPaid && d.PaymentHistoryId == null && d.Amount == payment.Amount)
                .Select(d => d.Id)
                .Take(2)
                .ToListAsync(cancellationToken);
            return fits.Count == 1 ? fits[0] : null;
        }

        // A membership fee must equal one of the member's open dues. A member with no open due is
        // let through, because an applicant pays before the first due is raised.
        private async Task<bool> MatchesNoOpenDueAsync(PaymentHistory payment, CancellationToken cancellationToken)
        {
            if (!payment.MemberId.HasValue || payment.FinancialCategory != Enums.FinancialCategory.MembershipFee) return false;

            var openAmounts = await _db.MembershipDues
                .Where(d => d.MemberId == payment.MemberId.Value && !d.IsPaid && d.PaymentHistoryId == null)
                .Select(d => d.Amount)
                .ToListAsync(cancellationToken);
            return openAmounts.Count > 0 && !openAmounts.Contains(payment.Amount);
        }

        // The status change is already saved, so a failed audit row or notification is logged
        // rather than turned into an error the admin would retry against a settled payment.
        private async Task AfterReviewAsync(PaymentHistory payment, int adminUserId, Enums.PaymentStatus newStatus, int? dueId, string? reason, CancellationToken cancellationToken)
        {
            var verified = newStatus == Enums.PaymentStatus.Completed;
            try
            {
                var metadata = System.Text.Json.JsonSerializer.Serialize(new
                {
                    PaymentId = payment.Id,
                    OldStatus = payment.Status.ToString(),
                    NewStatus = newStatus.ToString(),
                    DueId = dueId,
                    Reason = reason
                });
                await _activityService.LogActivityAsync(
                    payment.MemberId,
                    verified ? Constants.PaymentReview.VerifiedAuditType : Constants.PaymentReview.RejectedAuditType,
                    verified
                        ? $"Payment {payment.TransactionId} of {payment.Amount:N2} verified."
                        : $"Payment {payment.TransactionId} of {payment.Amount:N2} rejected: {reason}",
                    actorId: adminUserId,
                    source: Constants.ActivitySources.Web,
                    metadata: metadata,
                    cancellationToken: cancellationToken);

                if (payment.MemberId.HasValue)
                {
                    var vars = new Dictionary<string, string>
                    {
                        { "TrxID", payment.TransactionId },
                        { "Status", newStatus.ToString() }
                    };
                    if (reason != null) vars["Reason"] = reason;

                    await _notification.CreateNotificationFromTemplateAsync(
                        payment.MemberId.Value,
                        Constants.TemplateCodes.PaymentStatusUpdated,
                        Enums.NotificationType.GeneralSystem,
                        fallbackTitle: verified ? "Payment Verified" : "Payment Rejected",
                        fallbackMessage: verified
                            ? $"Your payment of {payment.Amount:N2} has been successfully verified."
                            : $"Your payment of {payment.Amount:N2} (TrxID: {payment.TransactionId}) was rejected. Reason: {reason}",
                        templateVars: vars,
                        targetUrl: "/finance/history",
                        cancellationToken: cancellationToken);
                }

                if (verified)
                {
                    await _realTime.SendAdminAlertAsync("NEW_PAYMENT", new
                    {
                        MemberId = payment.MemberId,
                        Amount = payment.Amount,
                        TransactionId = payment.TransactionId,
                        Timestamp = DateTime.UtcNow
                    });
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Payment {PaymentId} was set to {Status} but the audit row or member notice failed.", payment.Id, newStatus);
            }
        }

        public async Task<IEnumerable<MembershipHistoryDto>> GetMemberMembershipHistoryAsync(int memberId, CancellationToken cancellationToken = default)
        {
            var history = await _db.MembershipHistories
                .AsNoTracking()
                .Where(h => h.MemberId == memberId)
                .OrderByDescending(h => h.ChangedAt)
                .ToListAsync(cancellationToken);

            return history.Select(h => new MembershipHistoryDto
            {
                Id = h.Id,
                MemberId = h.MemberId,
                OldType = h.ChangedFrom,
                NewType = h.ChangedTo,
                ChangeDate = h.ChangedAt,
                Reason = h.Reason,
                ChangedByAdminId = h.ChangedByAdminId
            });
        }

        public async Task RecordMembershipChangeAsync(int memberId, string from, string to, int? adminId = null, string? reason = null, CancellationToken cancellationToken = default)
        {
            var history = new MembershipHistory
            {
                MemberId = memberId,
                ChangedFrom = from,
                ChangedTo = to,
                ChangedByAdminId = adminId,
                Reason = reason,
                ChangedAt = DateTime.UtcNow
            };

            await _db.MembershipHistories.AddAsync(history, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
        }

        public async Task<IEnumerable<MembershipDueDto>> GetMemberDuesAsync(int memberId, CancellationToken cancellationToken = default)
        {
            var dues = await _db.MembershipDues
                .AsNoTracking()
                .Where(d => d.MemberId == memberId)
                .OrderByDescending(d => d.Year)
                .ToListAsync(cancellationToken);

            return dues.Select(d => new MembershipDueDto
            {
                Id = d.Id,
                MemberId = d.MemberId,
                Year = d.Year,
                Amount = d.Amount,
                DueDate = d.DueDate,
                IsPaid = d.IsPaid,
                PaidAt = d.PaymentDate
            });
        }

        public async Task<IEnumerable<MembershipFeeConfigDto>> GetMembershipFeeConfigsAsync(CancellationToken cancellationToken = default)
        {
            var configs = await _db.MembershipFeeConfigs
                .AsNoTracking()
                .OrderBy(c => c.MembershipType)
                .ThenByDescending(c => c.EffectiveDate)
                .ToListAsync(cancellationToken);

            return configs.Select(c => new MembershipFeeConfigDto
            {
                Id = c.Id,
                Category = c.Category,
                MembershipType = c.MembershipType.ToString(),
                Amount = c.Amount,
                EffectiveDate = c.EffectiveDate,
                EffectiveTo = c.EffectiveTo,
                IsActive = c.IsActive,
                Description = c.Description
            });
        }

        public async Task<MembershipFeeConfigDto> AddMembershipFeeConfigAsync(CreateMembershipFeeConfigDto dto, int adminMemberId, CancellationToken cancellationToken = default)
        {
            if (!Enum.TryParse<Enums.MembershipType>(dto.MembershipType, true, out var type))
            {
                throw new ArgumentException($"Invalid MembershipType: {dto.MembershipType}");
            }

            var config = new MembershipFeeConfig
            {
                Category = dto.Category,
                MembershipType = type,
                Amount = dto.Amount,
                EffectiveDate = DateTime.SpecifyKind(dto.EffectiveDate, DateTimeKind.Utc),
                EffectiveTo = dto.EffectiveTo.HasValue ? DateTime.SpecifyKind(dto.EffectiveTo.Value, DateTimeKind.Utc) : null,
                IsActive = dto.IsActive,
                Description = dto.Description,
                CreatedByAdminId = adminMemberId,
                CreatedAt = DateTime.UtcNow
            };

            await EnsureFeeConfigKeyFreeAsync(config, cancellationToken);
            _db.MembershipFeeConfigs.Add(config);
            await _db.SaveChangesAsync(cancellationToken);

            return new MembershipFeeConfigDto
            {
                Id = config.Id,
                Category = config.Category,
                MembershipType = config.MembershipType.ToString(),
                Amount = config.Amount,
                EffectiveDate = config.EffectiveDate,
                EffectiveTo = config.EffectiveTo,
                IsActive = config.IsActive,
                Description = config.Description
            };
        }

        public async Task<MembershipFeeConfigDto> UpdateMembershipFeeConfigAsync(UpdateMembershipFeeConfigDto dto, int adminMemberId, CancellationToken cancellationToken = default)
        {
            var config = await _db.MembershipFeeConfigs.FindAsync(new object[] { dto.Id }, cancellationToken);
            if (config == null) throw new KeyNotFoundException($"MembershipFeeConfig with ID {dto.Id} not found.");

            var oldKey = (config.Category, config.MembershipType, config.EffectiveDate);
            if (dto.Category.HasValue) config.Category = dto.Category.Value;
            config.Amount = dto.Amount;
            config.EffectiveDate = DateTime.SpecifyKind(dto.EffectiveDate, DateTimeKind.Utc);
            config.EffectiveTo = dto.EffectiveTo.HasValue ? DateTime.SpecifyKind(dto.EffectiveTo.Value, DateTimeKind.Utc) : null;
            config.IsActive = dto.IsActive;
            config.Description = dto.Description;
            // distinct from "CreatedBy", we might want "UpdatedBy" later, but for now simple update.

            // Only when the key moves. A row that already shares its key with another, left over
            // from before the index, must still be editable.
            if (oldKey != (config.Category, config.MembershipType, config.EffectiveDate))
                await EnsureFeeConfigKeyFreeAsync(config, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);

            return new MembershipFeeConfigDto
            {
                Id = config.Id,
                Category = config.Category,
                MembershipType = config.MembershipType.ToString(),
                Amount = config.Amount,
                EffectiveDate = config.EffectiveDate,
                EffectiveTo = config.EffectiveTo,
                IsActive = config.IsActive,
                Description = config.Description
            };
        }

        // 62.56g: Category + MembershipType + EffectiveDate is unique
        // (IX_MembershipFeeConfigs_Category_MembershipType_EffectiveDate). Checked here so the admin
        // gets a 400 with a reason instead of a 500 from the index.
        private async Task EnsureFeeConfigKeyFreeAsync(MembershipFeeConfig config, CancellationToken cancellationToken)
        {
            var taken = await _db.MembershipFeeConfigs.AnyAsync(f =>
                f.Category == config.Category && f.MembershipType == config.MembershipType &&
                f.EffectiveDate == config.EffectiveDate && f.Id != config.Id, cancellationToken);
            if (taken)
                throw new DuplicateKeyException(
                    $"A {config.Category} fee for {config.MembershipType} effective {config.EffectiveDate:yyyy-MM-dd} already exists.");
        }

        public async Task<decimal> GetApplicableMembershipFeeAsync(Enums.MembershipType type, int year, CancellationToken cancellationToken = default)
        {
            return await GetApplicableFeeAsync(Enums.FinancialCategory.MembershipFee, type, new DateTime(year, 1, 1, 0, 0, 0, DateTimeKind.Utc), cancellationToken);
        }

        public async Task<decimal> GetApplicableFeeAsync(Enums.FinancialCategory category, Enums.MembershipType type, DateTime date, CancellationToken cancellationToken = default)
        {
            // The most recent config where EffectiveDate <= target date AND (EffectiveTo == null OR EffectiveTo >= target date) AND IsActive == true
            var config = await _db.MembershipFeeConfigs
                .AsNoTracking()
                .Where(c => c.IsActive && c.Category == category && c.MembershipType == type && c.EffectiveDate <= date && (c.EffectiveTo == null || c.EffectiveTo >= date))
                .OrderByDescending(c => c.EffectiveDate)
                .FirstOrDefaultAsync(cancellationToken);

            return config?.Amount ?? 0;
        }

        // FR-19. The admission fee is already paid by now, because approval refuses without it.
        public async Task RaiseFirstDueAsync(int memberId, Enums.MembershipType type, DateTime approvedAt, CancellationToken cancellationToken = default)
        {
            if (await _db.MembershipDues.AnyAsync(d => d.MemberId == memberId && d.Year == approvedAt.Year, cancellationToken)) return;

            var amount = await GetApplicableFeeAsync(Enums.FinancialCategory.MembershipFee, type, approvedAt, cancellationToken);
            if (amount == 0) return;

            // Most approvals fall after 31 March, and a new member must not start in arrears.
            var annualDueDate = AnnualDueDate(approvedAt.Year);
            var earliestDueDate = approvedAt.Date.AddDays(Constants.Membership.FirstDueGraceDays);
            var due = new MembershipDue
            {
                MemberId = memberId,
                Year = approvedAt.Year,
                Amount = amount,
                DueDate = annualDueDate > earliestDueDate ? annualDueDate : earliestDueDate
            };

            // An applicant may have paid the subscription, not the admission fee, before approval.
            // Gateway approval accepts more than the fee, so the smallest payment that covers it counts.
            var unlinked = await _db.PaymentHistories
                .Where(p => p.MemberId == memberId && p.FinancialCategory == Enums.FinancialCategory.MembershipFee
                    && p.Status == Enums.PaymentStatus.Completed
                    && !_db.MembershipDues.Any(d => d.PaymentHistoryId == p.Id))
                .ToListAsync(cancellationToken);
            // Sorted in memory because SQLite cannot order by a decimal.
            var paid = unlinked.Where(p => p.Amount >= amount).OrderBy(p => p.Amount).ThenBy(p => p.Id).FirstOrDefault();
            if (paid != null)
            {
                due.IsPaid = true;
                due.PaymentDate = paid.PaidAt;
                due.PaymentHistoryId = paid.Id;
            }

            _db.MembershipDues.Add(due);
            await _db.SaveChangesAsync(cancellationToken);
        }

        private static DateTime AnnualDueDate(int year) => new(year, 3, 31, 0, 0, 0, DateTimeKind.Utc);

        public async Task GenerateAnnualDuesAsync(int year, CancellationToken cancellationToken = default)
        {
            // Only generate for Active members
            var activeMembers = await _db.Members
                .AsNoTracking()
                .Where(m => m.Status == Enums.MembershipStatus.Active && !m.IsArchived)
                .ToListAsync(cancellationToken);

            // Pre-fetch fees to avoid N+1 queries
            var membershipTypes = Enum.GetValues<Enums.MembershipType>();
            var feeMap = new Dictionary<Enums.MembershipType, decimal>();

            foreach (var type in membershipTypes)
            {
                feeMap[type] = await GetApplicableMembershipFeeAsync(type, year, cancellationToken);
            }

            // 98.15. One query for the members already billed this year, not one per member.
            var alreadyBilled = (await _db.MembershipDues
                .Where(d => d.Year == year)
                .Select(d => d.MemberId)
                .ToListAsync(cancellationToken)).ToHashSet();

            foreach (var member in activeMembers)
            {
                if (alreadyBilled.Contains(member.Id)) continue;

                if (!feeMap.TryGetValue(member.MembershipType, out var amount))
                {
                    amount = 0;
                }

                if (amount == 0) continue;

                var due = new MembershipDue
                {
                    MemberId = member.Id,
                    Year = year,
                    Amount = amount,
                    DueDate = AnnualDueDate(year),
                    IsPaid = false
                };

                _db.MembershipDues.Add(due);
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> MarkDueAsPaidAsync(int dueId, int paymentHistoryId, CancellationToken cancellationToken = default)
        {
            var due = await _db.MembershipDues.FindAsync(new object[] { dueId }, cancellationToken);
            if (due == null) return false;

            due.IsPaid = true;
            due.PaymentDate = DateTime.UtcNow;
            due.PaymentHistoryId = paymentHistoryId;

            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> DeletePaymentAsync(int paymentId, int adminId, CancellationToken cancellationToken = default)
        {
            var payment = await _db.PaymentHistories.FindAsync(new object[] { paymentId }, cancellationToken);
            if (payment == null || payment.IsArchived) return false;

            // Find any dues linked to this payment and reset them
            var linkedDues = await _db.MembershipDues
                .Where(d => d.PaymentHistoryId == paymentId)
                .ToListAsync(cancellationToken);

            foreach (var due in linkedDues)
            {
                due.IsPaid = false;
                due.PaymentDate = null;
                due.PaymentHistoryId = null;
            }

            // 82.16: soft delete, replacing _db.PaymentHistories.Remove(payment). Unlinking the
            // dues above already reverses the payment's effect, so the row itself has no work left
            // to do except be evidence that it happened — which is exactly the reason not to
            // destroy it. PaymentHistoryConfiguration's query filter keeps it out of ordinary reads.
            payment.IsArchived = true;
            payment.DeletedAt = DateTime.UtcNow;
            payment.DeletedByAdminId = adminId;

            var ledgerRow = await _db.FinancialRecords.FirstOrDefaultAsync(r => r.PaymentHistoryId == paymentId, cancellationToken);
            if (ledgerRow != null && !await _db.FinancialRecords.AnyAsync(r => r.ReversesRecordId == ledgerRow.Id, cancellationToken))
                _db.FinancialRecords.Add(LedgerEntries.Reversal(ledgerRow, "the payment was removed", adminId));

            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<byte[]> GenerateTaxReceiptAsync(int paymentId, CancellationToken cancellationToken = default)
        {
            var payment = await _db.PaymentHistories
                .AsNoTracking()
                .Include(p => p.Member)
                .FirstOrDefaultAsync(p => p.Id == paymentId, cancellationToken);

            if (payment == null) throw new KeyNotFoundException("Payment record not found.");
            if (payment.Member == null) throw new InvalidOperationException("Payment has no associated member.");

            var config = await _orgConfigService.GetConfigAsync();

            // Create PDF using QuestPDF
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1, Unit.Inch);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header().Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("PAYMENT RECEIPT").FontSize(24).Bold().FontColor(Colors.Blue.Medium);
                            col.Item().Text($"{config.Branding.ShortName}").FontSize(14).Bold();
                        });

                        row.RelativeItem().AlignRight().Column(col =>
                        {
                            col.Item().Text($"Receipt #: {payment.Id:D6}");
                            col.Item().Text($"Date: {payment.PaidAt:dd MMM yyyy}");
                        });
                    });

                    page.Content().PaddingVertical(1, Unit.Centimetre).Column(col =>
                    {
                        col.Item().BorderBottom(1).PaddingBottom(5).Text("Member Information").Bold();
                        col.Item().PaddingTop(5).Row(row =>
                        {
                            row.RelativeItem().Text("Name:");
                            row.RelativeItem().Text(payment.Member.FullName);
                        });
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Text("Membership ID:");
                            row.RelativeItem().Text(payment.Member.MembershipNumber ?? "Pending");
                        });

                        col.Item().PaddingVertical(20).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(30);
                                columns.RelativeColumn();
                                columns.ConstantColumn(100);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Text("#");
                                header.Cell().Text("Description");
                                header.Cell().AlignRight().Text($"Amount ({config.Currency.Code})");
                                header.Cell().Element(Block).PaddingBottom(5).BorderBottom(1);
                            });

                            table.Cell().Text("1");
                            table.Cell().Text($"{payment.FinancialCategory} - TrxID: {payment.TransactionId}");
                            table.Cell().AlignRight().Text($"{payment.Amount:N2}");
                        });

                        col.Item().AlignRight().PaddingRight(5).Text($"Total: {payment.Amount:N2} {config.Currency.Code}").FontSize(14).Bold();

                        col.Item().PaddingTop(50).Text("Note: This is an automatically generated receipt and does not require a signature.").FontSize(10).Italic().FontColor(Colors.Grey.Medium);
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Page ");
                        x.CurrentPageNumber();
                    });
                });
            });

            using var stream = new MemoryStream();
            document.GeneratePdf(stream);
            return stream.ToArray();
        }

        static IContainer Block(IContainer container)
        {
            return container
                .Border(1)
                .Background(Colors.Grey.Lighten3)
                .ShowOnce()
                .MinWidth(50)
                .MinHeight(50)
                .AlignCenter()
                .AlignMiddle();
        }

        // Saved Payment Methods
        public async Task<IEnumerable<SavedPaymentMethodDto>> GetSavedPaymentMethodsAsync(int memberId, CancellationToken cancellationToken = default)
        {
            var methods = await _db.SavedPaymentMethods
                .AsNoTracking()
                .Where(s => s.MemberId == memberId)
                .OrderByDescending(s => s.LastUsedAt)
                .ToListAsync(cancellationToken);

            return methods.Select(s => new SavedPaymentMethodDto
            {
                Id = s.Id,
                DisplayName = s.DisplayName,
                Method = s.Method,
                AccountNumber = s.AccountNumber,
                Icon = s.Icon,
                IsDefault = s.IsDefault
            });
        }

        public async Task<SavedPaymentMethodDto> AddSavedPaymentMethodAsync(int memberId, CreateSavedPaymentMethodDto dto, CancellationToken cancellationToken = default)
        {
            var method = new SavedPaymentMethod
            {
                MemberId = memberId,
                DisplayName = dto.DisplayName,
                Method = dto.Method,
                AccountNumber = dto.AccountNumber,
                CreatedAt = DateTime.UtcNow,
                LastUsedAt = DateTime.UtcNow
            };

            await _db.SavedPaymentMethods.AddAsync(method, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);

            return new SavedPaymentMethodDto
            {
                Id = method.Id,
                DisplayName = method.DisplayName,
                Method = method.Method,
                AccountNumber = method.AccountNumber,
                Icon = method.Icon,
                IsDefault = method.IsDefault
            };
        }

        public async Task<bool> DeleteSavedPaymentMethodAsync(int memberId, int id, CancellationToken cancellationToken = default)
        {
            var method = await _db.SavedPaymentMethods
                .FirstOrDefaultAsync(s => s.Id == id && s.MemberId == memberId, cancellationToken);

            if (method == null) return false;

            _db.SavedPaymentMethods.Remove(method);
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }

        private static PaymentHistoryDto MapToPaymentDto(PaymentHistory p)
        {
            return new PaymentHistoryDto
            {
                Id = p.Id,
                MemberId = p.MemberId,
                TransactionId = p.TransactionId,
                Amount = p.Amount,
                PaidAt = p.PaidAt,
                Status = p.Status,
                FinancialCategory = p.FinancialCategory,
                PaymentMethod = p.PaymentMethod,
                Notes = p.Notes,
                RejectionReason = p.RejectionReason
            };
        }

        public async Task<int?> GetPaymentOwnerMemberIdAsync(int paymentId, CancellationToken cancellationToken = default)
        {
            var payment = await _db.PaymentHistories.FindAsync(new object[] { paymentId }, cancellationToken);
            return payment?.MemberId;
        }

        public async Task<int?> GetMemberIdForUserAsync(int userId, CancellationToken cancellationToken = default)
        {
            var user = await _db.Users.FindAsync(new object[] { userId }, cancellationToken);
            return user?.MemberId;
        }

        public Task<bool> IsGatewayPaymentAlreadyProcessedAsync(string gatewayPaymentId, CancellationToken cancellationToken = default)
            => _db.PaymentHistories.AnyAsync(p => p.GatewayPaymentId == gatewayPaymentId && p.Status == Enums.PaymentStatus.Completed, cancellationToken);

        public async Task<PaymentHistoryDto?> GetPaymentSnapshotByTransactionIdAsync(string transactionId, CancellationToken cancellationToken = default)
        {
            var payment = await _db.PaymentHistories.AsNoTracking().FirstOrDefaultAsync(p => p.TransactionId == transactionId, cancellationToken);
            if (payment == null) return null;
            return new PaymentHistoryDto
            {
                Id = payment.Id,
                MemberId = payment.MemberId,
                TransactionId = payment.TransactionId,
                Amount = payment.Amount,
                PaidAt = payment.PaidAt,
                Status = payment.Status,
                FinancialCategory = payment.FinancialCategory,
                PaymentMethod = payment.PaymentMethod,
                Notes = payment.Notes,
                RejectionReason = payment.RejectionReason
            };
        }

        public async Task StampGatewayPaymentIdAsync(int paymentId, string gatewayPaymentId, CancellationToken cancellationToken = default)
        {
            var payment = await _db.PaymentHistories.FindAsync(new object[] { paymentId }, cancellationToken);
            if (payment == null) return;
            payment.GatewayPaymentId = gatewayPaymentId;
            await _db.SaveChangesAsync(cancellationToken);
        }
    }
}
