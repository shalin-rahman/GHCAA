namespace GHCAA.Domain
{
    public class Enums
    {
        public enum MembershipStatus { Applied, Active, InactivePayment, InactiveResigned, Terminated, Rejected }
        public enum MembershipType { Founding, Executive, General, Associate, Honorary, Advisory, Guest }
        public enum MemberCategory { None, LifelongPatron, Sponsor, Advisor, Mentor, Recruiter, Active, Volunteer, Contributor, Guest, Student }
        // 95.3: why a committee seat fell vacant. Other needs a note saying what happened.
        public enum VacancyReason { Died, Resigned, Removed, TermEnded, Other }
        public enum AmendmentRoute { ExecutiveCommittee, MemberPetition }
        public enum BloodGroup { Unknown, APositive, ANegative, BPositive, BNegative, OPositive, ONegative, ABPositive, ABNegative }
        public enum Gender { None, Male, Female, Other }
        public enum Degree { HSC, Bachelor, Masters, PhD, Other }

        // File / OTP / Payment support enums
        public enum FileUploadType { Photo, Certificate, PaymentProof, Signature, GalleryPhoto, NewsImage, NoticeDocument }
        public enum FileUploadStatus { Pending, Approved, Rejected }
        public enum OtpPurpose { Registration, PasswordReset, AdminStepUp }
        public enum PaymentStatus { Pending, Completed, Failed, Refunded }

        // Financial Ledger Enums
        public enum FinancialRecordType { Income, Expense }
        public enum FinancialCategory { MembershipFee, RegistrationFee, Donation, Event, Maintenance, Salary, Utilities, ReunionFee, Sponsorship, Grant, Refund, Other }

        // News & Updates Enums
        public enum NewsCategory { News, OrganisationalUpdate, BusinessInformation }

        // Job Hub Enums
        public enum JobCategory { IT, Finance, Engineering, Marketing, Education, Health, PublicSector, Mentorship, Other }

        // Event Registration Enums
        public enum EventRegistrationStatus { Pending, Approved, Rejected, Waitlisted, Cancelled }

        // Payment Method Enums
        public enum PaymentMethod { ManualReceipt, BKash, Nagad, Rocket, CreditCard, BankTransfer, CashOnHand }

        // Payment Gateway Enums
        public enum PaymentGateway { None, Stripe, PayPal, SSLCommerz, BkashGateway, NagadGateway, RocketGateway, BankTransferGateway, Manual, DGePay }

        public enum SubmissionStatus { Draft, Pending, Approved, Rejected }
        public enum ArticleCategory { Event, Magazine, Regular }
        public enum PostType { News, Notice }

        // Family Linking Enums
        public enum RelationshipType { Spouse, Parent, Child, Sibling, Other }
        public enum FamilyLinkStatus { Requested, Accepted, Rejected, Cancelled }
        public enum EventStatus { Draft, Published, Archived }


        // Volunteer Enums
        public enum VolunteerRole { EventOrganizer, GuestManagement, ContentCreator, Mentor, TechnicalSupport, Other }

        public enum NotificationType { EventCreation, ParticipationApproval, RegistrationUpdate, GeneralSystem, DirectMessage, ApprovalRequest, CommitteeAssignment }
        public enum SocialProvider { Google, Facebook }

        // Communication Template Enums
        public enum MessageChannel { Email, Sms }

        // Fundraising Enums (TODO 37.3)
        public enum PledgeStatus { Pledged, PartiallyPaid, Paid, Lapsed, Cancelled }

        public enum ElectionPhase { Announced, Nomination, Scrutiny, Withdrawal, CandidateList, Campaign, Polling, Counting, Declared, Archived }
        public enum NominationStatus { Submitted, UnderScrutiny, Accepted, Rejected, Withdrawn }
        // 37.16h. Voters see a nomination photo only after an official approves it.
        public enum NominationPhotoStatus { None, Pending, Approved, Rejected }
        public enum ElectionTieRule { DrawingLots, RunOff, ChairCastingVote }
        // 37.14d. Stored as a number, so new values go at the end.
        public enum ElectionConflictRelation { Spouse, Parent, Child, Sibling, Proposer, Seconder }
        // 37.14m. The seven checks on the scrutiny sheet (ER-17) and the 15 items on the handover
        // checklist (ER-34). The columns store the number, so new values go at the end.
        public enum ScrutinyCheckItem { MembershipVerified, VotingMember, MinimumMembershipPeriod, FoundingMemberRequirement, DocumentsComplete, NominationFeePaid, DeclarationSigned }
        public enum HandoverCheckItem { Constitution, MinuteBooks, MembershipRegister, BankDocuments, ChequeBooks, FinancialRecords, FixedAssets, OfficeKeys, WebsiteAccess, EmailAccounts, SocialMediaAccounts, DigitalArchive, ElectionArchive, Contracts, OfficialSeal }
        // Spec 023 (37.12b): what an election persona can do. Which persona has which flag is
        // data, not code. See ElectionPersonaSeeder.
        [System.Flags]
        public enum ElectionPermission : long
        {
            None = 0,
            ViewDashboard = 1,
            ViewAudit = 2,
            ManageSetup = 4,
            ManageVoterRoll = 8,
            DecideNominations = 16,
            AppointOfficials = 32,
            SetBallotKey = 64,
            ChangePhase = 128,
            Count = 256,
            Declare = 512,
            DecideAppeals = 1024,
            Approve = 2048
        }
        // Spec 023 (37.12a, 37.12f, 37.13h): election steps that need a second official to approve.
        // New values go at the end; the column stores the number.
        public enum ElectionApprovalAction { Publish, OpenPolling, ReplaceBallotKey, ClosePolling, Declare, Archive, Count, EmergencyRevoke, DecideRecount, ExtendPolling, DeclareUncontested, PurgeBallotData }
        public enum ElectionCandidateOrder { Random, Alphabetical }
        // 37.14s. Which copy of an election form the print button gives first.
        public enum ElectionPrintMode { Blank, Filled }
        // 37.14s. A row in ElectionContents is a public page or the layout of one form.
        public enum ElectionContentKind { Page, Form }
        // How the public site shows a page. FormsHandbook splits it into one card per form.
        public enum ElectionPageFormat { Prose, FormsHandbook, Form }

        public enum ScholarshipApplicationStatus { Draft, Submitted, UnderReview, Shortlisted, Awarded, Rejected, Withdrawn }
        public enum DisbursementStatus { Pending, Approved, Paid, Cancelled }
        public enum ArchivePublicationState { Draft, Published, Archived }
        public enum ArchiveModerationState { Pending, Approved, Rejected }
        public enum CredentialType { MembershipCertificate, IdCard, ElectionDocument }
    }
}