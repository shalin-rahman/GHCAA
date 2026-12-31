using GHCAA.Application.DTOs;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GHCAA.Infrastructure.Services
{
    // Registry list/search, the admin dashboard counters, and the admin-facing bulk record
    // update — the read/write surface admins use to browse and edit the whole membership.
    public partial class MemberService
    {
        public async Task<object> GetDashboardStatsAsync(bool isPrivileged, CancellationToken cancellationToken = default)
        {
            var totalMembers = await _db.Members.CountAsync(m => !m.IsArchived, cancellationToken);
            var applied = await _db.Members.CountAsync(m => m.Status == Enums.MembershipStatus.Applied && !m.IsArchived, cancellationToken);
            var active = await _db.Members.CountAsync(m => m.Status == Enums.MembershipStatus.Active && !m.IsArchived, cancellationToken);
            var inactive = await _db.Members.CountAsync(m => (m.Status == Enums.MembershipStatus.InactivePayment || m.Status == Enums.MembershipStatus.InactiveResigned) && !m.IsArchived, cancellationToken);

            decimal? balance = null;
            if (isPrivileged)
            {
                // A verified payment posts its own ledger row. Payments completed before that rule
                // have no row, so they are added from PaymentHistories below.
                var ledgerIncome = await _db.FinancialRecords
                    .Where(r => r.RecordType == Enums.FinancialRecordType.Income)
                    .SumAsync(r => r.Amount, cancellationToken);

                var ledgerExpense = await _db.FinancialRecords
                    .Where(r => r.RecordType == Enums.FinancialRecordType.Expense)
                    .SumAsync(r => r.Amount, cancellationToken);

                // 82.32: PaymentHistoryConfiguration's query filter also hides a payment whose
                // Member is archived, on top of hiding soft-deleted rows. FinancialRecords carries
                // no such filter, so archiving a member silently shrank the org-wide balance by
                // everything they had already paid — money already received is not undone by the
                // payer being archived later. IgnoreQueryFilters() restores that half; !IsArchived is
                // reapplied by hand since that half of the filter is still correct here.
                var memberPayments = await _db.PaymentHistories
                    .IgnoreQueryFilters()
                    .Where(p => p.Status == Enums.PaymentStatus.Completed && !p.IsArchived
                        && !_db.FinancialRecords.Any(r => r.PaymentHistoryId == p.Id))
                    .SumAsync(p => p.Amount, cancellationToken);

                balance = ledgerIncome + memberPayments - ledgerExpense;
            }

            return new
            {
                TotalMembers = totalMembers,
                Applied = applied,
                Active = active,
                Inactive = inactive,
                Balance = balance,
                LastUpdated = DateTime.UtcNow
            };
        }

        public async Task<object> GetAllMembersAsync(int page = 1, int pageSize = 10, string searchQuery = "", string statusFilter = "all", string categoryFilter = "all", string membershipTypeFilter = "all", bool includeArchived = false, bool isPrivileged = false, CancellationToken cancellationToken = default)
        {
            IQueryable<Member> query = _db.Members
                .AsNoTracking()
                .AsSplitQuery() // Prevent duplicates from collection includes
                .Include(m => m.ECMembers)
                .ThenInclude(em => em.ECPeriod)
                .Include(m => m.ECMembers)
                .ThenInclude(em => em.EcPosition)
                .Include(m => m.AcademicHistory.Where(a => a.IsOrgProfile)) // The summary shows only the org record
                .Include(m => m.ProfessionalHistory.Where(p => p.IsCurrent)); // and the current job

            if (includeArchived)
            {
                query = query.IgnoreQueryFilters();
            }

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                var q = searchQuery.ToLower();
                // Special case for M-ID search used in refresh
                if (q.StartsWith("m-") && int.TryParse(q.Substring(2), out var mid))
                {
                    query = query.Where(m => m.Id == mid);
                }
                else
                {
                    var terms = q.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    foreach (var term in terms)
                    {
                        query = query.Where(m =>
                            (m.FullName != null && m.FullName.ToLower().Contains(term)) ||
                            (m.Email != null && m.Email.ToLower().Contains(term)) ||
                            (m.MembershipNumber != null && m.MembershipNumber.ToLower().Contains(term)) ||
                            (m.MobileNo != null && m.MobileNo.ToLower().Contains(term)) ||
                            m.AcademicHistory.Any(a => a.InstitutionName.ToLower().Contains(term) || a.Degree.ToLower().Contains(term) || a.Subject.ToLower().Contains(term)) ||
                            m.ProfessionalHistory.Any(p => p.OrganizationName.ToLower().Contains(term) || p.Designation.ToLower().Contains(term)));
                    }
                }
            }

            // Apply status filter
            if (!string.IsNullOrWhiteSpace(statusFilter) && statusFilter != "all")
            {
                if (statusFilter == "Applied")
                {
                    query = query.Where(m => m.Status == Enums.MembershipStatus.Applied);
                }
                else if (Enum.TryParse<Enums.MembershipStatus>(statusFilter, true, out var statusEnum))
                {
                    query = query.Where(m => m.Status == statusEnum);
                }
                else if (int.TryParse(statusFilter, out var statusInt))
                {
                    var casted = (Enums.MembershipStatus)statusInt;
                    query = query.Where(m => m.Status == casted);
                }
            }

            // Apply category filter
            if (!string.IsNullOrWhiteSpace(categoryFilter) && categoryFilter != "all")
            {
                if (Enum.TryParse<Enums.MemberCategory>(categoryFilter, true, out var catEnum))
                {
                    query = query.Where(m => m.Category == catEnum);
                }
                else if (int.TryParse(categoryFilter, out var catInt))
                {
                    var casted = (Enums.MemberCategory)catInt;
                    query = query.Where(m => m.Category == casted);
                }
            }

            // Apply membership type filter
            if (!string.IsNullOrWhiteSpace(membershipTypeFilter) && membershipTypeFilter != "all")
            {
                if (Enum.TryParse<Enums.MembershipType>(membershipTypeFilter, true, out var typeEnum))
                {
                    query = query.Where(m => m.MembershipType == typeEnum);
                }
                else if (int.TryParse(membershipTypeFilter, out var typeInt))
                {
                    var casted = (Enums.MembershipType)typeInt;
                    query = query.Where(m => m.MembershipType == casted);
                }
            }

            // Get total count
            var totalItems = await query.CountAsync(cancellationToken);

            // Apply paging
            var membersQuery = query.OrderByDescending(m => m.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize);

            var members = await membersQuery.ToListAsync(cancellationToken);
            var memberDtos = new List<MemberSummaryDto>();
            var ranks = await GetRanksAsync(members.Select(m => m.ContributionPoints).ToList(), cancellationToken);
            var pageIds = members.Select(m => m.Id).ToList();
            var inArrears = (await _db.MembershipDues
                .Where(d => pageIds.Contains(d.MemberId))
                .Where(MembershipRules.OverdueAt(DateTime.UtcNow))
                .Select(d => d.MemberId)
                .ToListAsync(cancellationToken)).ToHashSet();

            foreach (var member in members)
            {
                var dto = new MemberSummaryDto
                {
                    Id = member.Id,
                    FullName = member.FullName,
                    Status = member.Status,
                    HasArrears = inArrears.Contains(member.Id),
                    AppliedDate = member.AppliedDate.ToLocalTime(),
                    MembershipNumber = member.MembershipNumber,
                    PhotoPath = member.PhotoPath,
                    BloodGroup = member.BloodGroup,
                    MembershipType = member.MembershipType,
                    Category = member.Category,
                    IsArchived = member.IsArchived,
                    IsEmailPublic = member.IsEmailPublic,
                    IsMobilePublic = member.IsMobilePublic,
                    IsAddressPublic = member.IsAddressPublic,
                    IsNIDPublic = member.IsNIDPublic,

                    // Gamification
                    ContributionPoints = member.ContributionPoints,
                    Rank = ranks[member.ContributionPoints],
                    CategoryBadge = GetCategoryBadge(member.ContributionPoints),

                    // Mask PII if not privileged (SuperAdmin or self) AND not public
                    Email = (isPrivileged || member.IsEmailPublic) ? (member.Email ?? "") : (MaskPii(member.Email, 3, 3) ?? ""),
                    MobileNo = (isPrivileged || member.IsMobilePublic) ? (member.MobileNo ?? "") : (MaskPii(member.MobileNo, 4, 3) ?? ""),
                    NID = (isPrivileged || member.IsNIDPublic) ? (member.NID ?? "") : (MaskPii(member.NID, 3, 2) ?? "")
                };

                if (member.ECMembers != null && member.ECMembers.Any())
                {
                    dto.ECHistory = member.ECMembers.Select(em => new ECHistoryDto
                    {
                        Id = em.Id,
                        PeriodId = em.ECPeriodId,
                        PeriodTitle = em.ECPeriod?.Title ?? "Unknown",
                        Position = em.EcPosition?.Key ?? string.Empty,
                        PositionId = em.Position,
                        PositionName = em.EcPosition?.Name ?? string.Empty,
                        StartDate = em.StartDate.ToLocalTime(),
                        EndDate = em.EndDate.HasValue ? em.EndDate.Value.ToLocalTime() : null,
                        ChangeReason = em.ChangeReason,
                        EndReason = em.EndReason,
                        EndNote = isPrivileged ? em.EndNote : null,
                        IsCurrent = em.ECPeriod?.IsActive ?? false
                    }).OrderByDescending(h => h.StartDate).ToList();
                }

                // Enhanced Summary Data from normalized tables
                var ghcRecord = AcademicRecord.EarliestOrgRecord(member.AcademicHistory);
                if (ghcRecord != null)
                {
                    dto.BatchLabel = AcademicRecord.BatchLabel(member.AcademicHistory);
                    dto.GHCLastCertificatePassingYear = ghcRecord.PassingYear;
                    dto.GHCLastCertificate = ghcRecord.Degree;
                    dto.GHCLastCertificateSubject = ghcRecord.Subject;
                }

                var currentJob = member.ProfessionalHistory?.FirstOrDefault(p => p.IsCurrent);
                if (currentJob != null)
                {
                    dto.Designation = currentJob.Designation;
                    dto.OrganizationName = currentJob.OrganizationName;
                    dto.ProfessionalSector = currentJob.Sector;
                    dto.Location = currentJob.Location;
                }

                memberDtos.Add(dto);
            }

            return new
            {
                TotalItems = totalItems,
                TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
                CurrentPage = page,
                PageSize = pageSize,
                Items = memberDtos
            };
        }

        public async Task<bool> AdminUpdateMemberAsync(int id, AdminMemberUpdateDto dto, int adminId, bool isPrivilegedCaller, CancellationToken cancellationToken = default)
        {
            var member = await _db.Members
                .Include(m => m.AcademicHistory)
                .Include(m => m.ProfessionalHistory)
                .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
            if (member == null) return false;

            // A plain Admin must never be able to rewrite a SuperAdmin's linked email — that email
            // is where SendAdminPasswordResetLinkAsync's reset link goes, so together the two would
            // let a lower-privileged Admin take over a SuperAdmin account.
            if (!isPrivilegedCaller)
            {
                var targetIsSuperAdmin = await _db.Users
                    .Where(u => u.MemberId == id)
                    .SelectMany(u => u.Roles)
                    .AnyAsync(r => r.Name == "SuperAdmin", cancellationToken);
                if (targetIsSuperAdmin)
                    throw new UnauthorizedAccessException("Only a SuperAdmin may edit a SuperAdmin's own member record.");
            }

            // Refuse before touching the member, so a refused edit leaves nothing tracked.
            if (dto.Category == Enums.MemberCategory.LifelongPatron && dto.MembershipType != Enums.MembershipType.Founding)
            {
                _logger.LogWarning("Admin update attempted to assign Lifelong Patron to a non-founding member {Id}.", id);
                throw new InvalidOperationException("Only Founding members can be assigned as Lifelong Patrons.");
            }
            if (MembershipRules.StatusChangeNeedsReason(member.Status, dto.Status) && string.IsNullOrWhiteSpace(dto.MembershipChangeReason))
                throw new InvalidOperationException($"Give a reason for changing the status from {member.Status} to {dto.Status}.");
            if (dto.AcademicHistory != null)
            {
                var institutionName = await GetConfiguredInstitutionNameAsync(cancellationToken);
                EnforceInstitutionalAcademicRecord(dto.AcademicHistory, institutionName);
            }

            var previousMembershipType = member.MembershipType;

            member.FullName = dto.FullName;
            member.FatherName = dto.FatherName;
            member.MotherName = dto.MotherName;
            member.DateOfBirth = DateTime.SpecifyKind(dto.DateOfBirth, DateTimeKind.Utc);
            member.NID = dto.NID;
            member.MobileNo = dto.MobileNo;
            member.Email = dto.Email;
            member.PresentAddress = dto.PresentAddress;
            member.PermanentAddress = dto.PermanentAddress;

            member.EmergencyContactName = dto.EmergencyContactName;
            member.EmergencyContactRelation = dto.EmergencyContactRelation;
            member.EmergencyContactPhone = dto.EmergencyContactPhone;
            if (!string.IsNullOrWhiteSpace(dto.TShirtSize)) member.TShirtSize = dto.TShirtSize;

            member.NotifyEventCreation = dto.NotifyEventCreation;
            member.NotifyParticipationApproval = dto.NotifyParticipationApproval;
            member.NotifyRegistrationUpdate = dto.NotifyRegistrationUpdate;
            member.NotifyRelevantUpdates = dto.NotifyRelevantUpdates;
            member.NotifyCommitteeChanges = dto.NotifyCommitteeChanges;

            member.Gender = dto.Gender;
            member.BloodGroup = dto.BloodGroup;
            member.MembershipNumber = dto.MembershipNumber;
            if (!string.IsNullOrWhiteSpace(dto.PhotoPath)) member.PhotoPath = dto.PhotoPath;
            if (!string.IsNullOrWhiteSpace(dto.SignaturePath)) member.SignaturePath = dto.SignaturePath;

            member.MembershipType = dto.MembershipType;
            ChangeStatus(member, dto.Status, adminId, string.IsNullOrWhiteSpace(dto.MembershipChangeReason) ? "Administrative Update" : dto.MembershipChangeReason.Trim());
            member.Category = dto.Category;
            member.MembershipChangeReason = dto.MembershipChangeReason;
            member.ECChangeReason = dto.ECChangeReason;
            member.IsVerified = dto.IsVerified;
            member.ContributionPoints = dto.ContributionPoints;
            member.LastUpdateDate = DateTime.UtcNow;

            // Summary fields sync (for directory/search performance)
            if (!string.IsNullOrWhiteSpace(dto.CertificatePath)) member.CertificatePath = dto.CertificatePath;
            if (!string.IsNullOrWhiteSpace(dto.PaymentProofPath)) member.PaymentProofPath = dto.PaymentProofPath;

            // Sync Academic History
            if (dto.AcademicHistory != null)
            {
                member.AcademicHistory.Clear();
                foreach (var a in dto.AcademicHistory)
                {
                    member.AcademicHistory.Add(new AcademicRecord
                    {
                        InstitutionName = a.InstitutionName,
                        Degree = a.Degree,
                        Subject = a.Subject,
                        AdmissionYear = a.AdmissionYear,
                        PassingYear = a.PassingYear ?? 0,
                        IsOrgProfile = a.IsOrgProfile,
                        Result = a.Result
                    });
                }
            }

            // Sync Professional History
            if (dto.ProfessionalHistory != null)
            {
                member.ProfessionalHistory.Clear();
                foreach (var p in dto.ProfessionalHistory)
                {
                    member.ProfessionalHistory.Add(new ProfessionalRecord
                    {
                        OrganizationName = p.OrganizationName,
                        Designation = p.Designation,
                        Sector = p.Sector,
                        Location = p.Location,
                        StartDate = DateTime.SpecifyKind(p.StartDate, DateTimeKind.Utc),
                        EndDate = p.EndDate.HasValue ? DateTime.SpecifyKind(p.EndDate.Value, DateTimeKind.Utc) : null,
                        IsCurrent = p.IsCurrent
                    });
                }
            }

            // Sync EC History
            if (dto.ECHistory != null)
            {
                var existingEC = await _db.ECMembers.Where(ec => ec.MemberId == id).ToListAsync(cancellationToken);
                _db.ECMembers.RemoveRange(existingEC);
                var positions = await _db.EcPositions.AsNoTracking().ToListAsync(cancellationToken);

                foreach (var ec in dto.ECHistory)
                {
                    var period = await _db.ECPeriods.FirstOrDefaultAsync(p => p.Title == ec.PeriodTitle, cancellationToken);
                    if (period == null) continue;

                    // 95.2: older clients send only the position key, so fall back to it.
                    var position = ec.PositionId > 0
                        ? positions.FirstOrDefault(p => p.Id == ec.PositionId)
                        : positions.FirstOrDefault(p => string.Equals(p.Key, ec.Position, StringComparison.OrdinalIgnoreCase));
                    if (position == null)
                    {
                        throw new InvalidOperationException($"Pick a committee position for {period.Title}.");
                    }

                    // 95.3: the governance page refuses a holder once every seat is taken, so this form must too.
                    if (!ec.EndDate.HasValue)
                    {
                        var otherHolders = await _db.ECMembers.CountAsync(other => other.MemberId != id
                            && other.ECPeriodId == period.Id && other.Position == position.Id && other.EndDate == null, cancellationToken);
                        if (otherHolders >= position.SeatCount)
                        {
                            throw new InvalidOperationException(position.SeatCount == 1
                                ? $"{position.Name} in {period.Title} already has a current holder. End their term on the governance page first."
                                : $"All {position.SeatCount} {position.Name} seats in {period.Title} are held. End one term on the governance page first.");
                        }
                    }

                    _db.ECMembers.Add(new ECMember
                    {
                        MemberId = id,
                        ECPeriodId = period.Id,
                        Position = position.Id,
                        StartDate = DateTime.SpecifyKind(ec.StartDate, DateTimeKind.Utc),
                        EndDate = ec.EndDate.HasValue ? DateTime.SpecifyKind(ec.EndDate.Value, DateTimeKind.Utc) : null,
                        ChangeReason = ec.ChangeReason,
                        EndReason = ec.EndDate.HasValue ? ec.EndReason : null,
                        EndNote = ec.EndDate.HasValue ? ec.EndNote : null
                    });
                }
            }

            member.IsMobilePublic = dto.IsMobilePublic;
            member.IsNIDPublic = dto.IsNIDPublic;

            member.IsEmailPublic = dto.IsEmailPublic;
            member.IsAddressPublic = dto.IsAddressPublic;
            member.IsVerified = dto.IsVerified;
            member.ContributionPoints = dto.ContributionPoints;
            member.LastUpdateDate = DateTime.UtcNow;

            // Its save also stores the edit above, so it runs only after the EC seat checks pass.
            if (previousMembershipType != dto.MembershipType)
            {
                await _financialService.RecordMembershipChangeAsync(
                    id,
                    previousMembershipType.ToString(),
                    dto.MembershipType.ToString(),
                    adminId,
                    dto.MembershipChangeReason ?? "Administrative Update",
                    cancellationToken);
            }

            await _db.SaveChangesAsync(cancellationToken);

            // Rotate SecurityStamp if status transitions to Terminated or Resigned — invalidates all JWT sessions
            if (dto.Status == Enums.MembershipStatus.Terminated || dto.Status == Enums.MembershipStatus.InactiveResigned)
            {
                var user = await _db.Users.FirstOrDefaultAsync(u => u.MemberId == id, cancellationToken);
                if (user != null)
                {
                    user.RotateSecurityStamp();
                    await _db.SaveChangesAsync(cancellationToken);
                    await _tokenService.RevokeAllRefreshTokensAsync(user.Id, cancellationToken);
                    _logger.LogWarning("SecurityStamp rotated for member {MemberId} — all existing sessions terminated.", id);
                }
            }

            _logger.LogInformation("Member {MemberId} information updated by Admin", id);
            return true;
        }

        public async Task<object> GetPublicStatsAsync(CancellationToken cancellationToken = default)
        {
            var activeMembers = await _db.Members.CountAsync(m => m.Status == Enums.MembershipStatus.Active && !m.IsArchived, cancellationToken);
            var ecMembers = await _db.ECMembers.Where(em => em.ECPeriod != null && em.ECPeriod.IsActive && em.EndDate == null).CountAsync(cancellationToken);
            var totalEvents = await _db.AlumniEvents.CountAsync(e => e.Status == Enums.EventStatus.Published, cancellationToken);

            return new
            {
                TotalActiveMembers = activeMembers,
                CurrentECMembers = ecMembers,
                PublishedEvents = totalEvents,
                LastUpdated = DateTime.UtcNow
            };
        }
    }
}
