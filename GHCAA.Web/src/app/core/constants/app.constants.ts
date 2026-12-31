import { signal } from '@angular/core';
import { ORG_CONFIG_FALLBACK } from '../config/org-config-fallback.generated';
import { ELECTION_PHASE_LABELS, NOMINATION_STATUS_LABELS } from '../models/election.models';

// 82.44: the shared debounce delay for live search inputs (governance member search, directory,
// jobs, messages member picker, requests). Keep one value so every search field waits the same
// amount of time before firing.
export const SEARCH_DEBOUNCE_MS = 300;

// 100.4: how often the admin compose screen asks for a queued batch's progress.
export const MAIL_BATCH_POLL_MS = 3000;
export const MAIL_BATCH_STATUS = { Queued: 'Queued', Completed: 'Completed' } as const;

// 98.17: page size for the events, jobs and gallery lists. The API caps any request at 100.
export const LIST_PAGE_SIZE = 20;

// 98.25: the ledger and event registration lists cap a page at 200 on the server, so an
// export reads them 200 rows at a time.
export const EXPORT_PAGE_SIZE = 200;

// 98.1: Quill is loaded by the rich-text editor when it first opens, not by index.html.
// The CSP whitelists cdnjs for these. Change a URL and its SRI hash together.
export const QUILL_ASSETS = {
    SCRIPT: 'https://cdnjs.cloudflare.com/ajax/libs/quill/1.3.6/quill.min.js',
    SCRIPT_SRI: 'sha512-3OiXhM6bvRST0JlpR++aDMUh4n9QETHJdKEZ4U2gpDtyS8ZZF3h0072MaPDbjg/Q9W8Ki7G36Ay8I3xoUosPFg==',
    STYLE: 'https://cdnjs.cloudflare.com/ajax/libs/quill/1.3.6/quill.snow.css',
    STYLE_SRI: 'sha512-PVNMdkw+2UbxMaF03ZTxkRCySBl5QvZgSQPO0vuIpYIzb5h+Q18y8A/W/N4Vpo8EerHoi2DTZta/UxrdKPG0dA=='
} as const;

// Must match the cookie XsrfMiddleware compares against the header on the API.
export const XSRF = { COOKIE: 'XSRF-TOKEN', HEADER: 'X-XSRF-TOKEN' } as const;

// 37.12c: mirrors Constants.Policies.ElectionStaff on the API.
export const SUPER_ADMIN_ROLE = 'SuperAdmin';
export const ADMIN_ROLE = 'Admin';
export const ELECTION_STAFF_ROLES = [SUPER_ADMIN_ROLE, ADMIN_ROLE, 'ElectionOfficial'] as const;
// Mirrors Constants.Policies.AdminOnly on the API.
export const ADMIN_ROLES = [SUPER_ADMIN_ROLE, ADMIN_ROLE] as const;

// Which menu NavService.labelFor reads a page title from.
export const NAV_SCOPE = { ADMIN: 'admin', PORTAL: 'portal' } as const;
export type NavScope = typeof NAV_SCOPE[keyof typeof NAV_SCOPE];

// 37.13y/z: mirror the limits in Constants.Elections and AppointmentReasonDto on the API.
export const ELECTION_RULES_UNLOCK = { DEFAULT_MINUTES: 30, MAX_MINUTES: 60, REASON_MIN: 20, REASON_MAX: 1000 } as const;
export const ELECTION_APPOINTMENT_REASON_MAX = 400;
// Matches Constants.PaymentReview on the API.
export const PAYMENT_REJECT_REASON = { MIN_VISIBLE: 3, MAX: 500 } as const;
// Matches LedgerReversalDto on the API.
export const LEDGER_REVERSAL_REASON = { MIN_VISIBLE: 3, MAX: 400 } as const;

// Same text as Constants.EventCancellation.RefundCaution on the API (84.80).
export const EVENT_REFUND_CAUTION = 'Any refund depends on approval by the authority. If the refund is not approved, the amount will not be returned.';
// Registrations a member may still cancel. Rejected and Cancelled ones answer 409.
export const CANCELLABLE_REGISTRATION_STATUSES: readonly string[] = ['Pending', 'Approved', 'Waitlisted'];

// 82.42: the /lookups/{group} route takes any string and matches it against the Lookups
// table's LookupGroup column — these are the exact group names GHCAA.Mobile's DropdownService
// already calls with, so both clients ask the API for the same rows.
// 100.6: site content keys behind /privacy, /terms and /faq. Mirrors Constants.PolicyPages on the API.
export const POLICY_PAGES = {
    Group: 'policy',
    Privacy: 'privacy-policy',
    Terms: 'terms-of-use',
    Faq: 'faq'
} as const;

export const LOOKUP_GROUPS = {
    MembershipStatus: 'MembershipStatus',
    MemberCategory: 'MemberCategory',
    MembershipType: 'MembershipType',
    Gender: 'Gender',
    BloodGroup: 'BloodGroup',
    JobCategory: 'JobCategory',
    PassingYear: 'PassingYear',
    Degree: 'Degree',
    AcademicSubject: 'AcademicSubject',
    ProfessionalSector: 'ProfessionalSector',
    TShirtSize: 'TShirtSize',
    DiscussionCategory: 'DiscussionCategory'
} as const;

// Mirrors Constants.Discussion on the server.
export const DISCUSSION = {
    DEFAULT_CATEGORY: 'Other',
    MAX_COMMENT_LENGTH: 2000,
    PAGE_SIZE: 20
} as const;

export const DATE_FORMATS = {
    DMY: 'dd-MM-yyyy',
    MDY: 'MM/dd/yyyy'
} as const;

export type DateFormat = typeof DATE_FORMATS[keyof typeof DATE_FORMATS];

export const DEFAULT_DATE_FORMAT: DateFormat = DATE_FORMATS.DMY;
export const DATE_FORMAT_LABELS: Record<DateFormat, string> = {
    [DATE_FORMATS.DMY]: 'Day-Month-Year',
    [DATE_FORMATS.MDY]: 'Month/Day/Year'
};
export const DATE_FORMAT_PLACEHOLDERS: Record<DateFormat, string> = {
    [DATE_FORMATS.DMY]: 'dd-mm-yyyy',
    [DATE_FORMATS.MDY]: 'mm/dd/yyyy'
};
export const DATE_FORMAT_REGEX: Record<DateFormat, RegExp> = {
    [DATE_FORMATS.DMY]: /^(0[1-9]|[12][0-9]|3[01])-(0[1-9]|1[0-2])-\d{4}$/,
    [DATE_FORMATS.MDY]: /^(0[1-9]|1[0-2])\/(0[1-9]|[12][0-9]|3[01])\/\d{4}$/
};

export function normalizeDateFormat(value: unknown): DateFormat {
    return value === DATE_FORMATS.MDY ? DATE_FORMATS.MDY : DEFAULT_DATE_FORMAT;
}

export const DEVELOPER_INFO = {
    name: 'md habibur rahman shalin',
    email: 'shalin.rahman@gmail.com',
    link: 'mailto:shalin.rahman@gmail.com'
};

// 82.42: Applied/InactivePayment used to read "Pending"/"Inactive" here but "Pending Approval"/
// "Inactive (Unpaid)" on mobile (dropdown_service.dart). Matched to mobile's wording since that's
// also what LookupService.LOOKUP_FALLBACKS now uses when the API has no seeded rows for this group.
export const MEMBERSHIP_STATUS_MAP: Record<string | number, { label: string, class: string }> = {
    'Applied': { label: 'Pending Approval', class: 'pending' },
    0: { label: 'Pending Approval', class: 'pending' },
    'Active': { label: 'Active', class: 'active' },
    1: { label: 'Active', class: 'active' },
    'InactivePayment': { label: 'Inactive (Unpaid)', class: 'inactive' },
    2: { label: 'Inactive (Unpaid)', class: 'inactive' },
    'InactiveResigned': { label: 'Resigned', class: 'resigned' },
    3: { label: 'Resigned', class: 'resigned' },
    'Terminated': { label: 'Terminated', class: 'terminated' },
    4: { label: 'Terminated', class: 'terminated' }
};

export const BLOOD_GROUPS = [
    'A+', 'A-', 'B+', 'B-', 'O+', 'O-', 'AB+', 'AB-'
];

// 82.42: not exported any more — getBloodGroupName() below is its only remaining consumer.
// Screens that used to import this for their blood-group dropdown now call
// LookupService.getOptions(LOOKUP_GROUPS.BloodGroup) instead.
const BLOOD_GROUP_OPTIONS = [
    { value: 'Unknown', label: 'Not Specified' },
    { value: 'APositive', label: 'A+' },
    { value: 'ANegative', label: 'A-' },
    { value: 'BPositive', label: 'B+' },
    { value: 'BNegative', label: 'B-' },
    { value: 'OPositive', label: 'O+' },
    { value: 'ONegative', label: 'O-' },
    { value: 'ABPositive', label: 'AB+' },
    { value: 'ABNegative', label: 'AB-' }
];

export const GENDERS = [
    'Male', 'Female', 'Other'
];

export const TSHIRT_SIZES = [
    { value: 'S', label: 'Small (S)' },
    { value: 'M', label: 'Medium (M)' },
    { value: 'L', label: 'Large (L)' },
    { value: 'XL', label: 'Extra Large (XL)' },
    { value: 'XXL', label: 'Double Extra Large (XXL)' },
    { value: '3XL', label: 'Triple Extra Large (3XL)' }
];

// Mail kinds a member can turn off. kind matches Constants.MailKinds on the API.
export const EMAIL_PREFERENCES = [
    { key: 'notifyEventCreation', kind: 'event-creation', label: 'New event announcements' },
    { key: 'notifyParticipationApproval', kind: 'participation-approval', label: 'Event registration approved' },
    { key: 'notifyRegistrationUpdate', kind: 'registration-update', label: 'Event registration received' },
    { key: 'notifyRelevantUpdates', kind: 'relevant-updates', label: 'News and general updates' },
    { key: 'notifyCommitteeChanges', kind: 'committee-changes', label: 'Committee changes' }
] as const;

export type EmailPreferenceKey = typeof EMAIL_PREFERENCES[number]['key'];

// 82.42: not exported any more — getJobCategoryLabel() below is its only remaining consumer.
// jobs.ts now calls LookupService.getOptions(LOOKUP_GROUPS.JobCategory) to populate its select.
const JOB_CATEGORIES = [
    { id: 'IT', name: 'IT & Software Development' },
    { id: 'Finance', name: 'Finance & Banking' },
    { id: 'Engineering', name: 'Engineering & Construction' },
    { id: 'Marketing', name: 'Marketing & Sales' },
    { id: 'Education', name: 'Education & Research' },
    { id: 'Health', name: 'Healthcare & Pharma' },
    { id: 'PublicSector', name: 'Govt. & Public Sector' },
    { id: 'Mentorship', name: 'Mentorship & Career Guidance' },
    { id: 'Other', name: 'Other Opportunities' }
];

export const ARTICLE_CATEGORIES = [
    { value: 'Event', label: 'Event Highlights' },
    { value: 'Magazine', label: 'E-Magazine Article' },
    { value: 'Regular', label: 'Regular Portal Update' }
];

export const PAYMENT_STATUS_MAP: Record<string | number, { label: string, class: string }> = {
    Pending: { label: 'Pending Verification', class: 'pending' },
    0: { label: 'Pending Verification', class: 'pending' },
    Completed: { label: 'Completed', class: 'success' },
    1: { label: 'Completed', class: 'success' },
    Failed: { label: 'Failed', class: 'failed' },
    2: { label: 'Failed', class: 'failed' },
    Refunded: { label: 'Refunded', class: 'refunded' },
    3: { label: 'Refunded', class: 'refunded' }
};

// TODO 37.3: PledgeStatus { Pledged, PartiallyPaid, Paid, Lapsed, Cancelled } (GHCAA.Domain/Enums.cs).
export const PLEDGE_STATUS_MAP: Record<string | number, { label: string, class: string }> = {
    Pledged: { label: 'Pledged', class: 'pending' },
    0: { label: 'Pledged', class: 'pending' },
    PartiallyPaid: { label: 'Partially Paid', class: 'pending' },
    1: { label: 'Partially Paid', class: 'pending' },
    Paid: { label: 'Paid', class: 'success' },
    2: { label: 'Paid', class: 'success' },
    Lapsed: { label: 'Lapsed', class: 'failed' },
    3: { label: 'Lapsed', class: 'failed' },
    Cancelled: { label: 'Cancelled', class: 'failed' },
    4: { label: 'Cancelled', class: 'failed' }
};

// MentorshipStatus { Pending, Accepted, Declined, Completed } (GHCAA.Domain/Models/MentorshipRequest.cs).
export const MENTORSHIP_STATUS_MAP: Record<string | number, { label: string, class: string }> = {
    Pending: { label: 'Pending', class: 'pending' },
    0: { label: 'Pending', class: 'pending' },
    Accepted: { label: 'Accepted', class: 'success' },
    1: { label: 'Accepted', class: 'success' },
    Declined: { label: 'Declined', class: 'failed' },
    2: { label: 'Declined', class: 'failed' },
    Completed: { label: 'Completed', class: 'refunded' },
    3: { label: 'Completed', class: 'refunded' }
};

export const SUBMISSION_STATUS = {
    DRAFT: 'Draft',
    PENDING: 'Pending',
    APPROVED: 'Approved',
    REJECTED: 'Rejected'
} as const;

export const SUBMISSION_STATUS_MAP: Record<string | number, { label: string, class: string }> = {
    'Draft': { label: 'Draft', class: 'draft' },
    'Pending': { label: 'Pending Approval', class: 'pending' },
    'Approved': { label: 'Approved', class: 'active' },
    'Rejected': { label: 'Rejected', class: 'terminated' },
    0: { label: 'Draft', class: 'draft' },
    1: { label: 'Pending Approval', class: 'pending' },
    2: { label: 'Approved', class: 'active' },
    3: { label: 'Rejected', class: 'terminated' }
};

// 95.2: the label is the position name from the EcPositions table. There is no local list to
// fall back on, so a record with no name shows nothing rather than a guessed title.
export function getPositionLabel(record: { positionName?: string | null } | null | undefined): string {
    return record?.positionName ?? '';
}

// The open record, or the latest one when none is open.
export function getCurrentECRecord(ecHistory: any[] | undefined): any | null {
    if (!ecHistory || !Array.isArray(ecHistory) || ecHistory.length === 0) return null;
    return ecHistory.find(h => h.isCurrent && !h.endDate) ?? ecHistory[0];
}

// Empty when the member holds no committee record.
export function getCurrentECLabel(ecHistory: any[] | undefined): string {
    return getPositionLabel(getCurrentECRecord(ecHistory));
}

export function getCurrentECPeriod(ecHistory: any[] | undefined): string {
    if (!ecHistory || !Array.isArray(ecHistory) || ecHistory.length === 0) return '';
    const current = ecHistory.find(h => h.isCurrent && !h.endDate);
    if (current) return current.periodTitle;
    return ecHistory[0].periodTitle;
}

// With no period, falls back to the current record.
export function getECRecordForPeriod(ecHistory: any[] | undefined, periodId: number | null): any | null {
    if (!ecHistory || !Array.isArray(ecHistory) || ecHistory.length === 0) return null;
    if (!periodId) return getCurrentECRecord(ecHistory);
    return ecHistory.find(h => h.periodId === periodId) ?? null;
}

export function getStatusLabel(status: string | number): string {
    // Try original, then try parsing as number if it's a string digit
    const res = MEMBERSHIP_STATUS_MAP[status];
    if (res) return res.label;

    if (typeof status === 'string' && /^\d+$/.test(status)) {
        return MEMBERSHIP_STATUS_MAP[parseInt(status)]?.label || 'Unknown';
    }
    return 'Unknown';
}

export function getStatusClass(status: string | number): string {
    const res = MEMBERSHIP_STATUS_MAP[status];
    if (res) return res.class;

    if (typeof status === 'string' && /^\d+$/.test(status)) {
        return MEMBERSHIP_STATUS_MAP[parseInt(status)]?.class || '';
    }
    return '';
}

// Enum names in Enums.MemberCategory order, so an ordinal from the API maps to its key.
const MEMBER_CATEGORY_KEYS = [
    'None', 'LifelongPatron', 'Sponsor', 'Advisor', 'Mentor', 'Recruiter',
    'Active', 'Volunteer', 'Contributor', 'Guest', 'Student'
];

// Enum names in Enums.MembershipType order.
const MEMBERSHIP_TYPE_KEYS = ['Founding', 'Executive', 'General', 'Associate', 'Honorary', 'Advisory', 'Guest'];

type LabelPack = { membershipTypeLabels?: Record<string, string>; memberCategoryLabels?: Record<string, string> } | null | undefined;

// The labels come from OrgConfig. Until the server config loads, the build-time copy of the
// profile pack is used, so there is no second hand-kept list of labels here.
const FALLBACK_PACK: LabelPack = ORG_CONFIG_FALLBACK.localization?.locales?.['en'];

// Merged per key, so a server pack that leaves out one label keeps the fallback for that key.
function toLabelMaps(pack: LabelPack) {
    return {
        membershipType: { ...FALLBACK_PACK?.membershipTypeLabels, ...pack?.membershipTypeLabels } as Record<string, string>,
        memberCategory: { ...FALLBACK_PACK?.memberCategoryLabels, ...pack?.memberCategoryLabels } as Record<string, string>
    };
}

// A signal so a template or computed that read a label before the config arrived renders again.
const orgLabelMaps = signal(toLabelMaps(FALLBACK_PACK));

export function setOrgLabelMaps(pack: LabelPack): void {
    orgLabelMaps.set(toLabelMaps(pack));
}

// An enum name, or an ordinal as a number or digit string. Out-of-range ordinals give undefined.
function toEnumKey(value: string | number, keys: string[]): string | undefined {
    if (typeof value === 'number') return keys[value];
    return /^-?\d+$/.test(value) ? keys[parseInt(value, 10)] : value;
}

// Dropdown options with the live OrgConfig labels.
export function getMembershipTypeOptions(): { value: string; label: string }[] {
    const labels = orgLabelMaps().membershipType;
    return MEMBERSHIP_TYPE_KEYS.map(value => ({ value, label: labels[value] || value }));
}

export function getMemberCategoryOptions(): { value: string; label: string }[] {
    const labels = orgLabelMaps().memberCategory;
    return MEMBER_CATEGORY_KEYS.map(value => ({ value, label: labels[value] || value }));
}

export function getCategoryLabel(cat: string | number | null | undefined): string {
    const labels = orgLabelMaps().memberCategory;
    const noneLabel = labels['None'] || 'None';
    if (cat === null || cat === undefined || cat === '') return noneLabel;
    const key = toEnumKey(cat, MEMBER_CATEGORY_KEYS);
    if (!key) return noneLabel;
    return labels[key] || key;
}

export function getArticleCategoryLabel(category: string | number | null | undefined): string {
    if (typeof category === 'number') {
        return ARTICLE_CATEGORIES[category]?.label || 'Article';
    }
    return ARTICLE_CATEGORIES.find(item => item.value === category)?.label || category || 'Article';
}

/**
 * News / Notice filter tabs — shared by the admin console and the public+portal feed so
 * both stay in step. '' means "no filter".
 */
export const POST_TYPE_TABS: { value: '' | 'News' | 'Notice'; label: string }[] = [
    { value: '', label: 'All' },
    { value: 'News', label: 'News' },
    { value: 'Notice', label: 'Notices' }
];

/** Posts predating the PostType column have no value — they count as News. */
export function matchesPostType(
    postType: string | null | undefined,
    filter: '' | 'News' | 'Notice'
): boolean {
    if (!filter) return true;
    return (postType || 'News') === filter;
}

export function getJobCategoryLabel(category: string | null | undefined): string {
    return JOB_CATEGORIES.find(item => item.id === category || item.name === category)?.name || category || 'General';
}

export function getFinancialCategoryLabel(category: string | number | null | undefined): string {
    if (typeof category === 'number') {
        return FINANCIAL_CATEGORY_OPTIONS[category]?.label || 'Other';
    }
    return FINANCIAL_CATEGORY_OPTIONS.find(item => item.value === category)?.label || category || 'Other';
}

export function getPaymentStatusLabel(status: string | number | null | undefined): string {
    if (status === null || status === undefined) return 'Unknown';
    const match = PAYMENT_STATUS_MAP[status];
    if (match) return match.label;
    if (typeof status === 'string' && /^\d+$/.test(status)) {
        return PAYMENT_STATUS_MAP[parseInt(status, 10)]?.label || status;
    }
    return String(status);
}

export function getPaymentStatusClass(status: string | number | null | undefined): string {
    if (status === null || status === undefined) return '';
    const match = PAYMENT_STATUS_MAP[status];
    if (match) return match.class;
    if (typeof status === 'string' && /^\d+$/.test(status)) {
        return PAYMENT_STATUS_MAP[parseInt(status, 10)]?.class || '';
    }
    return '';
}

export function getPledgeStatusLabel(status: string | number | null | undefined): string {
    if (status === null || status === undefined) return 'Unknown';
    const match = PLEDGE_STATUS_MAP[status];
    if (match) return match.label;
    if (typeof status === 'string' && /^\d+$/.test(status)) {
        return PLEDGE_STATUS_MAP[parseInt(status, 10)]?.label || status;
    }
    return String(status);
}

export function getPledgeStatusClass(status: string | number | null | undefined): string {
    if (status === null || status === undefined) return '';
    const match = PLEDGE_STATUS_MAP[status];
    if (match) return match.class;
    if (typeof status === 'string' && /^\d+$/.test(status)) {
        return PLEDGE_STATUS_MAP[parseInt(status, 10)]?.class || '';
    }
    return '';
}

export function getMentorshipStatusLabel(status: string | number | null | undefined): string {
    if (status === null || status === undefined) return 'Unknown';
    const match = MENTORSHIP_STATUS_MAP[status];
    if (match) return match.label;
    if (typeof status === 'string' && /^\d+$/.test(status)) {
        return MENTORSHIP_STATUS_MAP[parseInt(status, 10)]?.label || status;
    }
    return String(status);
}

export function getMentorshipStatusClass(status: string | number | null | undefined): string {
    if (status === null || status === undefined) return '';
    const match = MENTORSHIP_STATUS_MAP[status];
    if (match) return match.class;
    if (typeof status === 'string' && /^\d+$/.test(status)) {
        return MENTORSHIP_STATUS_MAP[parseInt(status, 10)]?.class || '';
    }
    return '';
}

// ElectionPhase / NominationStatus are always sent as their string enum name (Election.models.ts).
const ELECTION_PHASE_CLASS_MAP: Record<string, string> = {
    Announced: 'pending',
    Nomination: 'pending',
    Scrutiny: 'pending',
    Withdrawal: 'pending',
    CandidateList: 'pending',
    Campaign: 'pending',
    Polling: 'success',
    Counting: 'pending',
    Declared: 'success',
    Archived: 'failed'
};

const NOMINATION_STATUS_CLASS_MAP: Record<string, string> = {
    Submitted: 'pending',
    UnderScrutiny: 'pending',
    Accepted: 'success',
    Rejected: 'failed',
    Withdrawn: 'failed'
};

export function getElectionPhaseLabel(phase: string | null | undefined): string {
    if (!phase) return 'Unknown';
    return ELECTION_PHASE_LABELS[phase as keyof typeof ELECTION_PHASE_LABELS] || phase;
}

export function getElectionPhaseClass(phase: string | null | undefined): string {
    if (!phase) return '';
    return ELECTION_PHASE_CLASS_MAP[phase] || '';
}

export function getNominationStatusLabel(status: string | null | undefined): string {
    if (!status) return 'Unknown';
    return NOMINATION_STATUS_LABELS[status as keyof typeof NOMINATION_STATUS_LABELS] || status;
}

export function getNominationStatusClass(status: string | null | undefined): string {
    if (!status) return '';
    return NOMINATION_STATUS_CLASS_MAP[status] || '';
}

// Takes the enum ordinal or the name, because endpoints send both. The label comes from OrgConfig
// and is already the full text ('Guest Member'), so templates must not append ' Member'.
export function getMembershipTypeLabel(type: string | number | null | undefined): string {
    const labels = orgLabelMaps().membershipType;
    const generalLabel = labels['General'] || 'General';
    if (type === null || type === undefined || type === '') return generalLabel;
    const key = toEnumKey(type, MEMBERSHIP_TYPE_KEYS);
    if (!key) return generalLabel;
    return labels[key] || key;
}

export function getBloodGroupName(bg: string | undefined | null): string {
    if (!bg) return '';
    const option = BLOOD_GROUP_OPTIONS.find(o => o.value === bg);
    return option ? option.label : bg;
}

// 95.3: why a committee term ended. Values must match Enums.VacancyReason on the API.
export const VACANCY_REASON_OPTIONS = [
    { value: 'Died', label: 'Died' },
    { value: 'Resigned', label: 'Resigned' },
    { value: 'Removed', label: 'Removed' },
    { value: 'TermEnded', label: 'Term ended' },
    { value: 'Other', label: 'Other' }
] as const;
export const VACANCY_REASON_OTHER = 'Other';
// Same limit as Constants.Governance.VacancyNoteMaxLength on the API.
export const VACANCY_NOTE_MAX_LENGTH = 500;
// Same limits as Constants.Credentials on the API.
export const CREDENTIAL_VALIDITY_MONTHS_MAX = 600;
export const CREDENTIAL_REASON_MAX_LENGTH = 500;

export function getVacancyReasonLabel(reason: string | null | undefined): string {
    return VACANCY_REASON_OPTIONS.find(o => o.value === reason)?.label || reason || '';
}

export const FINANCIAL_CATEGORY_OPTIONS = [
    { value: 'MembershipFee', label: 'Yearly Membership Fee' },
    { value: 'RegistrationFee', label: 'Registration Fee' },
    { value: 'Donation', label: 'Donation' },
    { value: 'Event', label: 'Event Fee' },
    { value: 'Maintenance', label: 'Maintenance' },
    { value: 'Salary', label: 'Salary' },
    { value: 'Utilities', label: 'Utilities' },
    { value: 'ReunionFee', label: 'Reunion Fee' },
    { value: 'Sponsorship', label: 'Sponsorship' },
    { value: 'Grant', label: 'Grant' },
    { value: 'Refund', label: 'Refund' },
    { value: 'Other', label: 'Other' }
];

/** Ledger categories that make sense for each record type. The API accepts any pairing. */
export const LEDGER_CATEGORIES_BY_TYPE: Record<'Income' | 'Expense', string[]> = {
    Income: ['MembershipFee', 'RegistrationFee', 'Donation', 'Event', 'ReunionFee', 'Sponsorship', 'Grant', 'Other'],
    Expense: ['Event', 'Maintenance', 'Salary', 'Utilities', 'Refund', 'Other']
};

// Kept client-side: the server's AcademicGroup says 'Humanities', stored records say 'Arts & Humanities'.
export const HSC_SUBJECT_GROUPS = ['Science', 'Arts & Humanities', 'Business Studies'];

// 82.42: getAcademicYears() removed — every screen that used it now calls
// LookupService.getAcademicYears() (sourced from the PassingYear lookup group) instead.

// Used only when the PassingYear lookup group comes back empty. Bangladesh has no daylight
// saving, so a fixed offset gives the association's year. Matches Constants.AcademicYears on the API.
export const PASSING_YEAR_FALLBACK = { EARLIEST: 1950, FUTURE_YEARS: 6, UTC_OFFSET_HOURS: 6 } as const;

export const IS_HSC = (cert: string | undefined | null) => cert === 'HSC';

export const ensureValidAcademicData = (member: any) => {
    // Process AcademicHistory array (New LinkedIn style)
    if (member.academicHistory && Array.isArray(member.academicHistory)) {
        member.academicHistory.forEach((item: any) => {
            if (IS_HSC(item.degree)) {
                // HSC uses science/arts/business from the combined subject list
            }
        });
    }
    if (member.AcademicHistory && Array.isArray(member.AcademicHistory)) {
        member.AcademicHistory.forEach((item: any) => {
            if (IS_HSC(item.degree)) {
                // HSC uses science/arts/business from the combined subject list
            }
        });
    }
};

// Router-navigable paths reused across multiple TS call-sites (router.navigate/parseUrl/
// createUrlTree). Deliberately scoped to paths that appeared duplicated in more than one
// file — not a full route table, and not used from templates (Angular routerLink can't
// import a TS constant without each component re-exposing it, which isn't worth doing for
// a handful of stable, low-churn destinations).
// localStorage key prefix for a member's ballot receipt PDF. Logout clears every key under it.
export const BALLOT_RECEIPT_KEY_PREFIX = 'ghcaa_ballot_receipt_';

export const ROUTES = {
    LOGIN: '/login',
    PORTAL_DASHBOARD: '/portal/dashboard',
    ADMIN_DASHBOARD: '/admin/dashboard',
    ADMIN_MEMBERS: '/admin/members',
    PORTAL_DIRECTORY: '/portal/directory',
    OFFICIALS_DASHBOARD: '/officials'
};

export const API_ENDPOINTS = {
    ADMIN: {
        MEMBERS: '/api/admin/members',
        MEMBERS_IMPORT: '/api/admin/members/import',
        MEMBERS_IMPORT_PREVIEW: '/api/admin/members/import/preview',
        STATS: '/api/admin/stats',
        COMMUNICATION: '/api/admin/comm',
        GOVERNANCE: '/api/admin/governance',
        CONTACT_MESSAGES: '/api/admin/contact-messages',
        SOCIAL_AUTH: '/api/admin/social-auth',
        POLLS: '/api/admin/polls',
        ERROR_LOGS: '/api/admin/error-logs',
        DEV_TRACKER: '/api/admin/dev-tracker'
    },
    MEMBER_COMMUNICATIONS: '/api/communications/me',
    PENDING: {
        ADMIN_SUMMARY: '/api/pending/admin/summary',
        MY_SUMMARY: '/api/pending/me/summary'
    },
    FAMILY_LINKS: '/api/family-links',
    CREDENTIALS: {
        MEMBER_LIST: (memberId: number) => `/api/admin/members/${memberId}/credentials`,
        REVOKE: (shortCode: string) => `/api/verify/${encodeURIComponent(shortCode)}/revoke`,
        REISSUE: (shortCode: string) => `/api/verify/${encodeURIComponent(shortCode)}/reissue`
    },
    MENTORSHIP: '/api/mentorship',
    AUTH: {
        LOGIN: '/api/auth/login',
        REGISTER: '/api/auth/register',
        VERIFY_EMAIL: '/api/auth/verify-email',
        RESEND_OTP: '/api/auth/resend-otp',
        STATUS: '/api/auth/status',
        PROVIDERS: '/api/auth/providers',
        // 7.13: step-up (re-verify by emailed OTP before a guarded action). 37.1w: any signed-in user, voters included
        STEP_UP_REQUEST: '/api/auth/step-up/request',
        STEP_UP_VERIFY: '/api/auth/step-up/verify',
        // 95.6: authenticator app step-up. Setup, new recovery codes and removal need a step-up first.
        AUTHENTICATOR: '/api/auth/authenticator',
        AUTHENTICATOR_SETUP: '/api/auth/authenticator/setup',
        AUTHENTICATOR_SETUP_WITH_PASSWORD: '/api/auth/authenticator/setup-with-password',
        AUTHENTICATOR_CONFIRM: '/api/auth/authenticator/confirm',
        AUTHENTICATOR_RECOVERY_CODES: '/api/auth/authenticator/recovery-codes',
        GOOGLE: '/api/auth/google',
        FACEBOOK: '/api/auth/facebook',
        REFRESH: '/api/auth/refresh',
        ME: '/api/auth/me',
        LOGOUT: '/api/auth/logout',
        RESET_PASSWORD: '/api/auth/reset-password',
        FORGOT_PASSWORD: '/api/auth/forgot-password'
    },
    ROLES: '/api/roles',
    ACTIVITY: {
        ADMIN_GLOBAL: '/api/activity/admin/global'
    },
    EVENTS: '/api/events',
    GALLERY: '/api/gallery',
    NEWS: '/api/news',
    SITE_CONTENT: '/api/site-content',
    JOBS: '/api/jobs',
    PROFILE: '/api/profile',
    UNSUBSCRIBE: {
        ROOT: '/api/unsubscribe',
        UNDO: '/api/unsubscribe/undo'
    },
    FINANCIALS: '/api/financials',
    CAMPAIGNS: '/api/campaigns',
    SCHOLARSHIPS: '/api/scholarships',
    ARCHIVE: '/api/archive',
    MESSAGING: {
        RECENT: '/api/messaging/recent',
        HISTORY: '/api/messaging/history',
        SEND: '/api/messaging/send'
    },
    HUBS: {
        CHAT: '/api/hubs/chat',
        NOTIFICATIONS: '/api/hubs/notifications'
    },
    NOTIFICATIONS: {
        BASE: '/api/notifications',
        READ_ALL: '/api/notifications/read-all'
    },
    NETWORKING: {
        BASE: '/api/networking',
        COMMITTEE: '/api/networking/committee',
        COMMITTEE_PERIODS: '/api/networking/periods',
        SEARCH: '/api/networking/search',
        ORGANIZATIONS: '/api/networking/organizations',
        ORGANIZATIONS_PUBLIC: '/api/networking/organizations/public',
        UPDATES: '/api/networking/updates'
    },
    // Public governance surface. Distinct from ADMIN.GOVERNANCE ('/api/admin/governance') —
    // all are [AllowAnonymous] on GovernanceController except AMENDMENTS and VOTE, which need a member login.
    GOVERNANCE: {
        CONSTITUTION: '/api/governance/constitution',
        CONSTITUTION_HISTORY: '/api/governance/constitution/history',
        AMENDMENTS: '/api/governance/amendments',
        CONSTITUTION_VOTE: (id: number) => `/api/governance/constitution/${id}/vote`,
        POSITIONS: '/api/governance/positions'
    },
    LOOKUPS: '/api/lookups',
    LEDGER: '/api/ledger',
    CONTACT: '/api/contact',
    ASSISTANT: '/api/assistant/ask',
    THEMES: '/api/theme',
    SECURE_FILES: '/api/secure-files',
    PAYMENT_CONFIG: {
        BASE: '/api/payment-config',
        PUBLIC: '/api/payment-config/active'
    },
    POLLS: {
        BASE: '/api/polls',
        ACTIVE: '/api/polls/active'
    },
    // Work Package 37.1 election routes.
    ELECTIONS: {
        BASE: '/api/elections',
        CURRENT: '/api/elections/current',
        LATEST_DECLARED: '/api/elections/latest-declared',
        NOMINATIONS: (id: number) => `/api/elections/${id}/nominations`,
        SCRUTINY: (id: number) => `/api/elections/nominations/${id}/scrutiny`,
        WITHDRAW: (id: number) => `/api/elections/nominations/${id}/withdraw`,
        NOMINATION_PHOTO: (id: number, nominationId: number) => `/api/elections/${id}/nominations/${nominationId}/photo`,
        NOMINATION_PHOTO_APPROVE: (nominationId: number) => `/api/elections/nominations/${nominationId}/photo/approve`,
        NOMINATION_PHOTO_REJECT: (nominationId: number) => `/api/elections/nominations/${nominationId}/photo/reject`,
        VOTE: (id: number) => `/api/elections/${id}/vote`,
        BALLOT: (id: number) => `/api/elections/${id}/ballot`,
        SEATS: (id: number) => `/api/elections/${id}/seats`,
        BOARD: (id: number) => `/api/elections/${id}/board`,
        CANDIDATE_LIST: (id: number) => `/api/elections/${id}/candidate-list`,
        RESULTS: (id: number) => `/api/elections/${id}/results`,
        OPENED_BALLOTS: (id: number) => `/api/elections/${id}/opened-ballots`,
        AUDIT_VERIFY: (id: number) => `/api/elections/${id}/audit/verify`,
        AUDIT: (id: number) => `/api/elections/${id}/audit`,
        TRACKING_CODES: (id: number) => `/api/elections/${id}/tracking-codes`,
        PHASE: (id: number) => `/api/elections/${id}/phase`,
        FREEZE_VOTER_ROLL: (id: number) => `/api/elections/${id}/voter-roll/freeze`,
        UNFREEZE_VOTER_ROLL: (id: number) => `/api/elections/${id}/voter-roll/unfreeze`,
        VOTER_ROLL: (id: number) => `/api/elections/${id}/voter-roll`,
        COUNT: (id: number) => `/api/elections/${id}/count`,
        DECLARE: (id: number) => `/api/elections/${id}/declare`,
        KEY_DESTROYED: (id: number) => `/api/elections/${id}/key-destroyed`,
        KEY_COPIES: (id: number) => `/api/elections/${id}/key-copies`,
        CONFIRM_KEY_COPY: (id: number) => `/api/elections/${id}/key-copy/confirm`,
        PAPER_COUNT: (id: number) => `/api/elections/${id}/paper-count`,
        PAPER_COUNT_APPROVE: (id: number) => `/api/elections/${id}/paper-count/approve`,
        READINESS: (id: number) => `/api/elections/${id}/readiness`,
        READINESS_ATTEST: (id: number) => `/api/elections/${id}/readiness/attest`,
        DOCUMENT: (id: number, formCode: string) => `/api/elections/${id}/documents/${formCode}`,
        VERIFY_DOCUMENT: (id: number, formCode: string) => `/api/elections/${id}/documents/${encodeURIComponent(formCode)}/verification`,
        VERIFY_PRINT: (printId: string) => `/api/elections/print-records/${encodeURIComponent(printId)}/verification`,
        PRINT_RECORDS: (id: number) => `/api/elections/${id}/print-records`,
        REVOKE_PRINT: (id: number, printId: string) => `/api/elections/${id}/print-records/${encodeURIComponent(printId)}/revoke`,
        BLANK_FORM: (formCode: string) => `/api/elections/forms/${encodeURIComponent(formCode)}/blank`,
        APPROVALS: (id: number) => `/api/elections/${id}/approvals`,
        APPROVE: (approvalId: number) => `/api/elections/approvals/${approvalId}/approve`,
        REJECT: (approvalId: number) => `/api/elections/approvals/${approvalId}/reject`,
        PICK_UP_TO: (places: number) => `Pick up to ${places}`
    },
    ADMIN_ELECTIONS: {
        BASE: '/api/admin/elections',
        NOMINATION_OPENS_ON_LABEL: 'Nominations open',
        NOMINATION_CLOSES_ON_LABEL: 'Nominations close',
        POLLING_OPENS_ON_LABEL: 'Polling opens',
        POLLING_CLOSES_ON_LABEL: 'Polling closes',
        DATES_MISSING: 'Set the dates nominations open and close and polling opens and closes.',
        TIE_RULE_LABEL: 'If the vote is tied',
        SCRUTINY_ON_LABEL: 'Scrutiny date',
        WITHDRAWAL_CLOSES_ON_LABEL: 'Withdrawals close',
        NOMINATION_OPENS_ON_HINT: 'First day nominations can be sent in.',
        NOMINATION_CLOSES_ON_HINT: 'Last day nominations can be sent in. It must not be before the day they open.',
        SCRUTINY_ON_HINT: 'Optional. The day nominations are checked. It must fall after nominations close and before polling opens.',
        WITHDRAWAL_CLOSES_ON_HINT: 'Optional. The last day a candidate can withdraw. It must fall after nominations close and before polling opens.',
        POLLING_OPENS_ON_HINT: 'First day members can vote. Voting cannot open until the returning officer key is set.',
        POLLING_CLOSES_ON_HINT: 'Last day members can vote. The governance period must start on or after this day, unless this is a test run.',
        LIMIT_EXTENSIONS_LABEL: 'Polling extensions allowed',
        LIMIT_EXTENSION_HOURS_LABEL: 'Hours per polling extension',
        LIMIT_REOPEN_DAYS_LABEL: 'Days nominations reopen for',
        LIMIT_HINT: (fallback: number) => `Leave empty to use the organisation default of ${fallback}. A higher number is refused.`,
        TEST_RUN_LABEL: 'Test run',
        TEST_RUN_HINT: 'Hidden from members and the public. Puts nobody on the committee.',
        SEATS_HINT: 'How many people win this position. It cannot be changed once nominations open.',
        UNFREEZE_REASON_HINT: 'Unfreezing deletes the frozen voter roll so it can be frozen again. It is refused once a nomination is in or the cutoff before nominations close has passed. The reason is logged.',
        KEY_HOLDERS_HINT: (count: number) => `Choose ${count} officials to keep a copy of the key file. Each one confirms it has their copy before polling can open.`,
        KEY_HOLDERS_TOO_FEW: 'There are not enough accepted officials yet. Appoint them and have them accept first.',
        KEY_COPIES_TITLE: 'Key copies',
        KEY_COPY_CONFIRM_BUTTON: 'Confirm my copy',
        KEY_COPY_CONFIRM_TITLE: 'Confirm your key copy',
        KEY_COPY_CONFIRM_MESSAGE: 'Confirm only if you have the key file and it is stored safely. This goes in the audit log and cannot be undone.',
        KEY_COPIES_NONE: 'No key holders are named yet.',
        KEY_COPIES_WAITING: (names: string[]) => `Waiting for ${names.join(', ')}.`,
        EXTENSION_TITLE: 'Extend polling',
        EXTENSION_BUTTON: 'Ask to extend',
        EXTENSION_CONFIRM: (hours: number) => `Ask for ${hours} more hours of polling? A second person must approve it.`,
        EXTENSION_PENDING: 'Saved. A second person must approve the extension.',
        PAPER_COUNT_TITLE: 'Paper ballot count',
        PAPER_COUNT_SAVE_BUTTON: 'Save count',
        PAPER_COUNT_APPROVE_BUTTON: 'Approve count',
        PAPER_COUNT_LOAD_FAILED: 'The paper count could not be loaded.',
        PAPER_COUNT_RETRY_BUTTON: 'Try again',
        PAPER_COUNT_APPROVE_CONFIRM: 'Approve these figures? They cannot be changed afterwards.',
        PAPER_COUNT_INVALID: 'Enter three whole numbers. Unused and spoiled together cannot be more than issued.',
        KEY_DESTROYED_HINT: 'Tick this only after the key file is deleted. It is logged once and cannot be taken back.',
        TIE_RULES: [
            { value: 'DrawingLots', label: 'Drawing lots', description: 'A tie is settled by drawing lots in front of the candidates.' },
            { value: 'RunOff', label: 'Run-off poll', description: 'A tie goes to a second poll between the tied candidates.' },
            { value: 'ChairCastingVote', label: 'Casting vote', description: "The returning officer's casting vote settles a tie." }
        ] as const,
        PUBLISH: (id: number) => `/api/admin/elections/${id}/publish`,
        CLOSE: (id: number) => `/api/admin/elections/${id}/close`,
        DECLARE_BUTTON: 'Declare results',
        DECLARE_CONFIRM_TITLE: 'Declare results',
        DECLARE_CONFIRMATION: (title: string) => `Declare results for "${title}"? This publishes the results.`,
        DECLARE_COMPLETE: 'Election results declared.',
        DECLARE_FAILED: 'Failed to declare election results.',
        BALLOT_KEY: (id: number) => `/api/admin/elections/${id}/ballot-key`,
        CANDIDATES: (id: number) => `/api/admin/elections/${id}/candidates`,
        POLLING_EXTENSION: (id: number) => `/api/admin/elections/${id}/polling-extension`,
        // 37.14m. Records the printed forms read.
        FORM_DETAILS: (id: number) => `/api/admin/elections/${id}/form-details`,
        NOMINATIONS: (id: number) => `/api/admin/elections/${id}/nominations`,
        CONSENT: (id: number, nominationId: number) => `/api/admin/elections/${id}/nominations/${nominationId}/consent`,
        SCRUTINY_CHECKS: (id: number, nominationId: number) => `/api/admin/elections/${id}/nominations/${nominationId}/scrutiny-checks`,
        RECOUNTS: (id: number) => `/api/admin/elections/${id}/recounts`,
        RECOUNT_DECISION: (id: number, recountId: number) => `/api/admin/elections/${id}/recounts/${recountId}/decision`,
        RECOUNT_FIGURES: (id: number, recountId: number) => `/api/admin/elections/${id}/recounts/${recountId}/figures`,
        FORM_RECORDS_TITLE: 'Form records',
        FINAL_LIST_ON_LABEL: 'Final candidate list published',
        CAMPAIGN_OPENS_ON_LABEL: 'Campaign opens',
        CAMPAIGN_CLOSES_ON_LABEL: 'Campaign closes',
        SILENCE_STARTS_AT_LABEL: 'Campaign silence starts',
        VENUE_LABEL: 'Polling venue',
        NOTICE_REFERENCE_LABEL: 'Notice reference',
        RECOUNT_WINDOW_ENDS_ON_LABEL: 'Recount requests close',
        FORM_DETAILS_HINT: 'Shown on the printed notices. A field left empty is cleared and the form prints a blank line.',
        FORM_DETAILS_SAVED: 'Form details saved.',
        CONSENT_LABEL: 'Consent signed',
        CONSENT_HINT: 'The time written on the signed consent form, in local time.',
        CONSENT_SAVED: 'Consent time saved.',
        CONSENT_MISSING: 'No consent recorded',
        SCRUTINY_CHECKS_TITLE: 'Scrutiny checklist',
        SCRUTINY_FAILED: 'Failed to record the scrutiny decision.',
        SCRUTINY_REFUSALS: {
            'consent-missing': 'The nominee has not recorded consent yet.',
            'founding-check-missing': 'This position is reserved for Founding Members. Tick the Founding member item on the checklist if the rule is met.'
        } as Partial<Record<string, string>>,
        RECOUNTS_TITLE: 'Recount requests',
        RECOUNTS_EMPTY: 'No recount requests.',
        RECOUNT_SEAT_LABEL: 'Position',
        RECOUNT_APPLICANT_LABEL: 'Applicant name',
        RECOUNT_APPLICANT_MEMBER_LABEL: 'Applicant member ID',
        RECOUNT_GROUNDS_LABEL: 'Grounds',
        RECOUNT_EXPLANATION_LABEL: 'Explanation',
        RECOUNT_RECEIVED_AT_LABEL: 'Received',
        RECOUNT_RECORDED: 'Recount request recorded.',
        RECOUNT_REFUSE_REASON_LABEL: 'Reason',
        RECOUNT_REFUSE_REASON_REQUIRED: 'Give a reason when refusing a recount.',
        RECOUNT_DECIDED: 'Decision recorded.',
        RECOUNT_WAITING_SECOND: 'Waiting for a second approver.',
        RECOUNT_PENDING: 'Waiting for a decision',
        RECOUNT_ALLOWED: 'Allowed',
        RECOUNT_REFUSED: 'Refused',
        RECOUNT_FIGURES_TITLE: 'Recount figures',
        RECOUNT_FIGURES_SAVED: 'Recount figures saved.',
        RECOUNT_NO_RESULT: 'This position has no declared result to recount.',
        PRINT_RECORDS_TITLE: 'Print records',
        PRINT_RECORDS_HIDE: 'Hide print records',
        PRINT_RECORDS_EMPTY: 'No filled forms have been printed yet.',
        PRINT_RECORDS_LOAD_FAILED: 'Could not load the print records. Try again.',
        PRINT_REVOKE_BUTTON: 'Revoke',
        PRINT_REVOKE_REASON_LABEL: 'Reason for revoking',
        PRINT_REVOKE_REASON_HINT: 'At least 3 letters or digits, spaces not counted. The QR check will show this print as revoked.',
        PRINT_REVOKE_CONFIRM_TITLE: 'Revoke print',
        PRINT_REVOKE_CONFIRMATION: (formCode: string) => `Revoke this ${formCode} print? Its QR code will show it as revoked. This cannot be undone.`,
        PRINT_REVOKED: 'Print revoked.',
        PRINT_REVOKE_REASON_MIN: 3
    },
    // Work Package 37.12b election persona routes.
    ADMIN_ELECTION_PERSONAS: {
        BASE: '/api/admin/election-personas',
        BY_ID: (id: number) => `/api/admin/election-personas/${id}`,
        ACTIVE: (id: number) => `/api/admin/election-personas/${id}/active`
    },
    ELECTION_PERSONAS: '/api/election-personas',
    // 37.14s. Election pages and form layouts, read by everyone and edited by admins.
    ELECTION_CONTENT: {
        BASE: '/api/election-content',
        BY_KEY: (kind: string, key: string) => `/api/election-content/${kind}/${encodeURIComponent(key)}`,
        BY_ID: (id: number) => `/api/election-content/${id}`,
        ADMIN: '/api/election-content/admin',
        ADMIN_BY_ID: (id: number) => `/api/election-content/admin/${id}`
    },
    // Work Package 37.12d appointment routes.
    ELECTION_APPOINTMENTS: {
        FOR_ELECTION: (electionId: number) => `/api/elections/${electionId}/appointments`,
        REVOKE: (id: number) => `/api/elections/appointments/${id}/revoke`,
        EMERGENCY_REVOKE: (id: number) => `/api/elections/appointments/${id}/emergency-revoke`,
        MINE: '/api/me/election-appointments',
        ACCEPT: (id: number) => `/api/me/election-appointments/${id}/accept`,
        DECLINE: (id: number) => `/api/me/election-appointments/${id}/decline`
    },
    // Work Package 37.13v SuperAdmin unlock of the frozen election rules.
    ELECTION_RULES_UNLOCK: {
        BASE: '/api/admin/elections/rules-unlock',
        CLOSE: '/api/admin/elections/rules-unlock/close',
        WHAT_HINT: 'While an unlock is open, frozen election rules can be changed and every change is logged with the reason. It closes by itself when the time is up, or sooner with Close now, and the rules lock again. Revoking an appointment stays locked.',
        REASON_HINT: 'Say what went wrong. It is logged and shown while the unlock is open.',
        MINUTES_HINT: (defaultMinutes: number, maxMinutes: number) =>
            `How long the unlock stays open. The default is ${defaultMinutes} minutes and the most is ${maxMinutes}. It is short on purpose, so the rules are not left open by mistake.`
    },
    CONFIG: '/api/config',
    FORUM: '/api/forum',
    HEALTH: '/health'
} as const;
