using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using static GHCAA.Domain.Enums;

namespace GHCAA.Infrastructure.Services;

// 37.16g: a manual assignment and a declared winner reach the committee through these same checks.
// The caller owns the transaction and any notification. A refusal is a CommitteeRefusalException
// whose message is shown to the person.
internal static class EcMemberAssigner
{
    // endCurrentHolderReason lets a manual assignment replace the holder of a single seat.
    // Declare leaves it null and sets canReplaceHolder false, so a held seat refuses instead of
    // ending someone's term, and the refusal does not offer a replace the caller cannot do.
    public static async Task<EcPosition> AssignAsync(ApplicationDbContext db, int periodId, int memberId, int position,
        DateTime startDate, string? reason, CancellationToken ct,
        VacancyReason? endCurrentHolderReason = null, string? endCurrentHolderNote = null, bool canReplaceHolder = true)
    {
        var member = await db.Members.FindAsync(new object[] { memberId }, ct);
        if (member == null || member.Status != MembershipStatus.Active)
        {
            throw new CommitteeRefusalException("Only active members can be assigned to the Executive Committee.");
        }

        var ecPosition = await db.EcPositions.FirstOrDefaultAsync(p => p.Id == position && p.IsActive, ct);
        if (ecPosition == null)
        {
            throw new CommitteeRefusalException("Pick a committee position.");
        }

        var currentHolders = await db.ECMembers
            .Include(em => em.Member)
            .Where(em => em.ECPeriodId == periodId && em.Position == position && em.EndDate == null)
            .ToListAsync(ct);
        if (currentHolders.Any(h => h.MemberId == memberId))
        {
            throw new CommitteeRefusalException("This member already holds that seat.");
        }
        // A position with spare seats takes another holder. When a multi-seat position is full
        // there is no safe guess at whom to replace, so the admin ends one term first.
        if (currentHolders.Count >= ecPosition.SeatCount && ecPosition.SeatCount > 1)
        {
            throw new CommitteeRefusalException($"All {ecPosition.SeatCount} {ecPosition.Name} seats are held. End one term first.");
        }
        if (currentHolders.Count > 0 && ecPosition.SeatCount == 1)
        {
            if (endCurrentHolderReason == null)
            {
                var name = currentHolders[0].Member?.FullName ?? "another member";
                throw new CommitteeRefusalException(canReplaceHolder
                    ? $"{ecPosition.Name} is held by {name}. End their term first, or replace them and give a reason."
                    : $"{ecPosition.Name} is held by {name}. End their term first.");
            }
            foreach (var holder in currentHolders)
            {
                EndTerm(holder, endCurrentHolderReason.Value, endCurrentHolderNote);
            }
        }

        db.ECMembers.Add(new ECMember
        {
            ECPeriodId = periodId,
            MemberId = memberId,
            Position = position,
            StartDate = startDate,
            ChangeReason = reason
        });
        // Saved per row so the next winner for the same position counts this one.
        await db.SaveChangesAsync(ct);
        return ecPosition;
    }

    public static void EndTerm(ECMember ecMember, VacancyReason reason, string? note)
    {
        // System.Text.Json lets an unknown number such as 99 through to here.
        if (!Enum.IsDefined(reason))
        {
            throw new InvalidOperationException("Pick a reason the term ended.");
        }
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (reason == VacancyReason.Other && note == null)
        {
            throw new InvalidOperationException("Say what happened when the reason is Other.");
        }
        if (note != null && note.Length > Constants.Governance.VacancyNoteMaxLength)
        {
            throw new InvalidOperationException($"The note can be at most {Constants.Governance.VacancyNoteMaxLength} characters.");
        }

        ecMember.EndDate = DateTime.UtcNow;
        ecMember.EndReason = reason;
        ecMember.EndNote = note;
    }
}

// Still an InvalidOperationException, so manual-assign callers need no change. Declare catches only this.
internal sealed class CommitteeRefusalException(string message) : InvalidOperationException(message);
