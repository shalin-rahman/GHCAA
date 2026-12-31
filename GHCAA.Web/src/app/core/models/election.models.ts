export type ElectionPhase = 'Announced' | 'Nomination' | 'Scrutiny' | 'Withdrawal' | 'CandidateList' | 'Campaign' | 'Polling' | 'Counting' | 'Declared' | 'Archived';
export type NominationStatus = 'Submitted' | 'UnderScrutiny' | 'Accepted' | 'Rejected' | 'Withdrawn';

export const ELECTION_PHASE_LABELS: Record<ElectionPhase, string> = {
    Announced: 'Announced',
    Nomination: 'Nominations open',
    Scrutiny: 'Under scrutiny',
    Withdrawal: 'Withdrawal open',
    CandidateList: 'Candidate list',
    Campaign: 'Campaign',
    Polling: 'Voting open',
    Counting: 'Counting',
    Declared: 'Declared',
    Archived: 'Archived'
};

// The labels above are listed in phase order, the same order the server steps through.
export const ELECTION_PHASE_ORDER = Object.keys(ELECTION_PHASE_LABELS) as ElectionPhase[];

export type NominationPhotoStatus = 'None' | 'Pending' | 'Approved' | 'Rejected';

export const NOMINATION_PHOTO_STATUS_LABELS: Record<NominationPhotoStatus, string> = {
    None: 'No photo',
    Pending: 'Waiting for an official',
    Approved: 'Approved',
    Rejected: 'Rejected'
};

// Matches Elections.NominationPhotoMaxBytes on the server.
export const NOMINATION_PHOTO_MAX_BYTES = 5 * 1024 * 1024;

export const NOMINATION_STATUS_LABELS: Record<NominationStatus, string> = {
    Submitted: 'Submitted',
    UnderScrutiny: 'Under scrutiny',
    Accepted: 'Accepted',
    Rejected: 'Rejected',
    Withdrawn: 'Withdrawn'
};

// Spec 023 (37.12a). Names match the backend ElectionApprovalAction and ElectionCandidateOrder enums.
export type ElectionApprovalAction = 'Publish' | 'OpenPolling' | 'ReplaceBallotKey' | 'ClosePolling' | 'Declare' | 'Archive' | 'Count' | 'EmergencyRevoke' | 'DecideRecount' | 'ExtendPolling' | 'DeclareUncontested';
export const ELECTION_APPROVAL_ACTION_LABELS: Record<ElectionApprovalAction, string> = {
    Publish: 'Publish the election',
    OpenPolling: 'Open polling',
    ReplaceBallotKey: 'Replace the ballot key',
    ClosePolling: 'Close polling',
    Declare: 'Declare results',
    Archive: 'Archive',
    Count: 'Count the ballots',
    EmergencyRevoke: 'Remove an official in an emergency',
    DecideRecount: 'Decide a recount',
    ExtendPolling: 'Extend polling',
    DeclareUncontested: 'Declare the unopposed candidates elected'
};
// These always need two people on the server, so an admin cannot switch them.
const ALWAYS_TWO_PERSON: ElectionApprovalAction[] = ['EmergencyRevoke', 'DecideRecount', 'ExtendPolling', 'DeclareUncontested'];
export const ELECTION_APPROVAL_ACTIONS = (Object.keys(ELECTION_APPROVAL_ACTION_LABELS) as ElectionApprovalAction[])
    .filter(a => !ALWAYS_TWO_PERSON.includes(a));

export type ElectionCandidateOrder = 'Random' | 'Alphabetical';
export const ELECTION_CANDIDATE_ORDERS: ElectionCandidateOrder[] = ['Random', 'Alphabetical'];
// 37.14s. Matches the backend ElectionPrintMode enum.
export type ElectionPrintMode = 'Blank' | 'Filled';
export const ELECTION_PRINT_MODES: ElectionPrintMode[] = ['Blank', 'Filled'];

// 37.14s. Matches the backend ElectionContentKind and ElectionPageFormat enums.
export type ElectionContentKind = 'Page' | 'Form';
export type ElectionPageFormat = 'Prose' | 'FormsHandbook' | 'Form';
export const ELECTION_PAGE_FORMATS: ElectionPageFormat[] = ['Prose', 'FormsHandbook', 'Form'];

// A list leaves body null. One page or form, or an admin read by id, carries it.
export interface ElectionContentDto {
    id: number;
    key: string;
    kind: ElectionContentKind;
    format: ElectionPageFormat | null;
    group: string | null;
    title: string;
    summary: string | null;
    body: string | null;
    displayOrder: number;
    isPublished: boolean;
    lastModified: string | null;
}

// A page needs a format and a form has none. Kind and key cannot change after create.
export interface UpsertElectionContentDto {
    key: string;
    kind: ElectionContentKind;
    format: ElectionPageFormat | null;
    group: string | null;
    title: string;
    summary: string | null;
    body: string;
    displayOrder: number;
    isPublished: boolean;
}

export interface ElectionSettings {
    adminKeepsControlAfterHandover: boolean;
    twoPersonActions: ElectionApprovalAction[];
    superAdminActsAlone: boolean;
    approvalExpiryHours: number;
    accessEndsDaysAfterDeclare: number;
    inviteLinkHours: number;
    candidateOrder: ElectionCandidateOrder;
    showTurnoutDuringPolling: boolean;
    publishPerSeatBallots: boolean;
    countRequesterOnly: boolean;
    unfreezeCutoffDaysBeforeNominationClose: number;
    defaultPrintMode: ElectionPrintMode;
    printVerifyLimit: number;
    printVerifyWindowMinutes: number;
    keyCopyCount: number;
    maxExtensionHours: number;
    maxPollingExtensions: number;
    nominationReopenDays: number;
}

export interface ElectionKeyCopyDto {
    appointmentId: number;
    holderName: string;
    recordedAt: string;
    confirmedAt?: string | null;
    destroyedAt?: string | null;
    isMine: boolean;
}

export interface PaperCountFigures {
    issued: number;
    unused: number;
    spoiled: number;
}

export interface PaperCountDto extends PaperCountFigures {
    enteredByUserId: number;
    enteredAt: string;
    approvedByUserId?: number | null;
    approvedAt?: string | null;
}

// Null means the OrgConfig default applies. A value may lower it, never raise it.
export interface ElectionLimits {
    maxPollingExtensions?: number | null;
    maxExtensionHours?: number | null;
    nominationReopenDays?: number | null;
}

// Same values as ElectionSettingsDto. Used when a stored config or the build fallback has no section.
export const DEFAULT_ELECTION_SETTINGS: ElectionSettings = {
    adminKeepsControlAfterHandover: false,
    twoPersonActions: [...ELECTION_APPROVAL_ACTIONS],
    superAdminActsAlone: false,
    approvalExpiryHours: 48,
    accessEndsDaysAfterDeclare: 21,
    inviteLinkHours: 72,
    candidateOrder: 'Random',
    showTurnoutDuringPolling: false,
    publishPerSeatBallots: true,
    countRequesterOnly: false,
    unfreezeCutoffDaysBeforeNominationClose: 2,
    defaultPrintMode: 'Blank',
    printVerifyLimit: 60,
    printVerifyWindowMinutes: 15,
    keyCopyCount: 2,
    maxExtensionHours: 24,
    maxPollingExtensions: 2,
    nominationReopenDays: 3
};

export interface AdminElectionPositionDto {
    id: number;
    title: string;
    description?: string;
    seats: number;
}

export interface AdminElectionCandidateDto {
    id: number;
    memberId: number;
    name: string;
    photoUrl?: string;
    statement?: string;
    positionId: number;
    positionTitle: string;
}

export type ElectionTieRule = 'DrawingLots' | 'RunOff' | 'ChairCastingVote';

export interface AdminElectionDto {
    id: number;
    title: string;
    description?: string;
    phase: ElectionPhase;
    announcedOn?: string;
    nominationOpensOn?: string;
    nominationClosesOn?: string;
    scrutinyOn?: string;
    withdrawalClosesOn?: string;
    tieRule?: ElectionTieRule;
    pollingOpensOn?: string;
    pollingClosesOn?: string;
    declaredOn?: string;
    isActive: boolean;
    positions: AdminElectionPositionDto[];
    candidates: AdminElectionCandidateDto[];
    eligibleVoterCount?: number;
    hasVoted: boolean;
    // Spec 023 FR-001. Set once the returning officer's public key is stored. Polling cannot open without it.
    ballotKeyFingerprint?: string | null;
    // Spec 023 (37.12e). ElectionPermission flag names the caller holds on this election.
    myPermissions?: string[] | null;
    // True once a live appointment to a persona that takes over from the admin exists.
    adminHandedOver?: boolean;
    // 37.13t. Fewer live officials with Approve than an emergency revocation needs.
    tooFewApprovers?: boolean;
    // Spec 023 FR-047. A rehearsal run: hidden from public reads, and declaring it writes no committee.
    isTest?: boolean;
    // 37.14m. Details the printed forms need that the setup form does not ask for.
    formDetails?: ElectionFormDetailsDto | null;
    pollingExtensionCount?: number;
    maxPollingExtensions?: number | null;
    maxExtensionHours?: number | null;
    nominationReopenDays?: number | null;
}

// Times come back in UTC with no zone mark. Silence and the recount window end are moments, the rest are days.
export interface ElectionFormDetailsDto {
    finalListOn?: string | null;
    campaignOpensOn?: string | null;
    campaignClosesOn?: string | null;
    silenceStartsAt?: string | null;
    venue?: string | null;
    noticeReference?: string | null;
    recountWindowEndsOn?: string | null;
}

// The whole set is sent each time. A field left null is cleared.
export type UpdateElectionFormDetailsRequest = { [K in keyof ElectionFormDetailsDto]-?: string | null } & Required<ElectionLimits>;

// Names match the backend ScrutinyCheckItem enum, in the order the checklist shows them.
export const SCRUTINY_CHECK_LABELS = {
    MembershipVerified: 'Membership verified',
    VotingMember: 'Is a voting member',
    MinimumMembershipPeriod: 'Minimum membership period met',
    FoundingMemberRequirement: 'Founding member rule met, where the seat needs it',
    DocumentsComplete: 'Documents complete',
    NominationFeePaid: 'Nomination fee paid',
    DeclarationSigned: 'Declaration signed'
} as const;
export type ScrutinyCheckItem = keyof typeof SCRUTINY_CHECK_LABELS;
export const SCRUTINY_CHECK_ITEMS = Object.keys(SCRUTINY_CHECK_LABELS) as ScrutinyCheckItem[];

export interface ScrutinyCheckDto {
    item: ScrutinyCheckItem;
    isChecked: boolean;
    setByUserId: number;
    setAt: string;
}

export interface RecountFigureDto {
    nominationId: number;
    voteCount: number;
}

// ER-11. allowed is null until the returning officer decides.
export interface ElectionRecountDto {
    id: number;
    electionSeatId: number;
    positionTitle: string;
    applicantName: string;
    applicantMemberId?: number | null;
    grounds: string;
    explanation?: string | null;
    receivedAt: string;
    allowed?: boolean | null;
    decisionReason?: string | null;
    decidedAt?: string | null;
    recountedAt?: string | null;
    figures: RecountFigureDto[];
}

export interface RecordRecountRequest {
    electionSeatId: number;
    applicantName: string;
    applicantMemberId: number | null;
    grounds: string;
    explanation: string | null;
    receivedAt: string;
}

export interface DecideRecountRequest {
    allowed: boolean;
    reason: string | null;
}

// 37.13t. Shown when polling is asked for and the server says too few officials can approve.
export const ELECTION_TOO_FEW_APPROVERS_WARNING =
    'Fewer than two officials can approve on this election. Once polling opens nobody can be appointed, so if an official has to be removed in an emergency there may be nobody left to approve it until the result is declared.';

// 37.12w. Advisory items warn but do not hold polling shut. Attestation items are ticked by hand.
export interface ElectionReadinessItemDto {
    key: string;
    met: boolean;
    attestation: boolean;
    advisory: boolean;
}

export interface ElectionReadinessDto {
    ready: boolean;
    items: ElectionReadinessItemDto[];
}

// Keys match Constants.Elections.Readiness on the server. An unknown key shows as itself.
export const ELECTION_READINESS_LABELS: Record<string, string> = {
    'roll-frozen': 'The voter roll is frozen',
    'candidate-list': 'Every candidate has a place on the ballot',
    'ballot-key': 'The ballot key is set',
    'appointments': 'Every appointed official has signed the declaration',
    'polling-window': 'The polling window has not closed',
    'mock-election': 'A mock election was run',
    'technical-audit': 'The technical audit is done',
    'appeals-decided': 'Every nomination appeal is decided',
    'paper-stock': 'Paper stock is ready',
    'approvers': 'At least two officials can approve on this election',
    'key-copies': 'Every key holder has confirmed their copy'
};

// The approvers item shows the long warning only while it is unmet. Mobile has the same rule in electionReadinessLabel.
export function electionReadinessLabel(item: ElectionReadinessItemDto): string {
    if (item.key === 'approvers' && !item.met) return ELECTION_TOO_FEW_APPROVERS_WARNING;
    return ELECTION_READINESS_LABELS[item.key] ?? item.key;
}

export interface CreateElectionRequest extends ElectionLimits {
    title: string;
    ecPeriodId: number;
    nominationOpensOn: string;
    nominationClosesOn: string;
    pollingOpensOn: string;
    pollingClosesOn: string;
    tieRule?: ElectionTieRule;
    scrutinyOn?: string | null;
    withdrawalClosesOn?: string | null;
    description?: string;
    positions?: Array<Pick<AdminElectionPositionDto, 'title' | 'description' | 'seats'>>;
    isTest?: boolean;
}

export interface SaveCandidateRequest {
    memberId: number;
    positionId: number;
    statement?: string;
    proposerMemberId: number;
    seconderMemberId: number;
}

// One frozen roll row. It never says whether the member voted.
export interface VoterRollEntryDto {
    membershipNumber?: string | null;
    fullName: string;
    isEligible: boolean;
    ineligibilityReason?: string | null;
    frozenAt: string;
}

export interface ElectionSummaryDto {
    id: number;
    title: string;
    phase: ElectionPhase;
    ecPeriodId: number;
    voterCount: number;
    eligibleVoterCount: number;
    // Spec 023 FR-001. Voters can check this against the one the returning officer announces.
    ballotKeyFingerprint?: string | null;
}

// Spec 023 FR-033 (37.12i). The public board carries no contact details.
export interface ElectionBoardMemberDto {
    personaName: string;
    displayName: string;
    acceptedAt: string;
}

export interface ElectionBoardGroupDto {
    groupName: string;
    members: ElectionBoardMemberDto[];
}

export interface ElectionBoardTurnoutDto {
    ballotsCast: number;
    rollSize: number;
}

export interface ElectionBoardDto {
    id: number;
    title: string;
    phase: ElectionPhase;
    isTest: boolean;
    announcedOn?: string | null;
    nominationOpensOn?: string | null;
    nominationClosesOn?: string | null;
    scrutinyOn?: string | null;
    withdrawalClosesOn?: string | null;
    pollingOpensOn?: string | null;
    pollingClosesOn?: string | null;
    declaredOn?: string | null;
    groups: ElectionBoardGroupDto[];
    turnout: ElectionBoardTurnoutDto | null;
    keyFingerprint?: string | null;
    auditHeadHash?: string | null;
}

// Spec 023 (37.12f). A step waiting for a second person.
export interface ElectionApprovalDto {
    id: number;
    electionId: number;
    action: ElectionApprovalAction;
    requestedByUserId: number;
    requestedBy: string;
    requestedAt: string;
    expiresAt: string;
    keyFingerprint?: string | null;
    // 37.13h. Set on a Count that a second person approved. It still runs only when the requester
    // brings the key file, because the key is never stored.
    approvedAt?: string | null;
    // 37.13m. Who ran an approved count.
    executedByUserId?: number | null;
    // FR-050. True when the caller made the request, so the screen hides Approve on it.
    requestedByMe?: boolean;
}

// A count either ran and sent back the results, or was stored for a second person.
export type ElectionCountStepResult =
    | { results: ElectionResultDto[]; pending: null }
    | { results: null; pending: ElectionApprovalDto };

// A two-person step either ran and sent back the election, or was stored and sent back the request.
export type AdminElectionStepResult =
    | { election: AdminElectionDto; pending: null }
    | { election: null; pending: ElectionApprovalDto };

export interface NominationDto {
    electionSeatId: number;
    candidateMemberId: number;
    proposerMemberId: number;
    seconderMemberId: number;
    statement: string;
    photoPath?: string;
}

export interface NominationViewDto {
    id: number;
    electionSeatId: number;
    candidateMemberId: number;
    status: NominationStatus;
    statement: string;
    // ER-10. When the candidate signed consent, in UTC. Null until it is recorded.
    consentAt?: string | null;
    // Sent on the admin list only. The public list leaves them null.
    candidateName?: string | null;
    positionTitle?: string | null;
    // 37.16h. The nominee's photo and where it stands. Voters see it only once it is Approved.
    photoPath?: string | null;
    photoStatus?: NominationPhotoStatus;
}

export interface NominationPhotoResultDto {
    photoPath: string;
    photoStatus: NominationPhotoStatus;
}

// The official sends back the path they looked at, so a newer upload is never decided by mistake.
export interface NominationPhotoDecisionDto {
    photoPath: string;
    reason?: string;
}

export interface ScrutinyDto {
    accepted: boolean;
    reason?: string;
}

// One entry per seat on the election. An empty nominationIds is an abstention on that seat.
export interface BallotSeatChoiceDto {
    electionSeatId: number;
    nominationIds: number[];
}

export interface CastBallotDto {
    seats: BallotSeatChoiceDto[];
}

export interface CastBallotResultDto {
    trackingCode: string;
    // Server-made PDF with the code, title and cast time, no choices. Null when it could not be made.
    receiptPdfBase64?: string | null;
}

// 37.1l. The paper the member votes on, from GET /elections/{id}/ballot.
export interface BallotCandidateDto {
    nominationId: number;
    name: string;
    photoUrl: string | null;
    statement: string;
}

// The seats a member can be nominated for. The ballot has none until CandidateList.
export interface ElectionSeatViewDto {
    seatId: number;
    positionTitle: string;
    places: number;
}

export interface PublicCandidateSeatDto {
    seatId: number;
    positionTitle: string;
    places: number;
    candidates: BallotCandidateDto[];
}

export interface BallotSeatDto {
    seatId: number;
    positionTitle: string;
    places: number;
    candidates: BallotCandidateDto[];
}

export interface BallotViewDto {
    electionId: number;
    title: string;
    phase: ElectionPhase;
    hasVoted: boolean;
    ballotKeyFingerprint: string | null;
    seats: BallotSeatDto[];
    // Null until the voter roll is frozen. It only warns early; the server checks the roll again on cast.
    isEligible: boolean | null;
    ineligibilityReason: string | null;
}

// 37.1n. The declared result, from the anonymous GET /elections/{id}/results.
export interface PublicResultCandidateDto {
    nominationId: number;
    name: string;
    voteCount: number;
    isElected: boolean;
    isTie: boolean;
}

export interface PublicResultSeatDto {
    seatId: number;
    positionTitle: string;
    places: number;
    abstentions: number;
    candidates: PublicResultCandidateDto[];
}

export interface ElectionAuditVerifyDto {
    ok: boolean;
    entries: number;
    firstBrokenSeq: number | null;
}

// 37.14n. What the QR code on a printed form confirms.
export interface ElectionDocumentVerifyDto {
    reference: string;
    electionId: number;
    electionTitle: string;
    phase: ElectionPhase;
    formCode: string;
    formTitle: string;
}

// 37.14t. The record behind the QR code on one filled print. The hash is of the printed content.
export interface ElectionFormPrintVerifyDto {
    id: string;
    reference: string;
    electionTitle: string;
    formCode: string;
    formTitle: string;
    printedAt: string;
    printedByRole: string;
    phaseAtPrint: ElectionPhase;
    contentHash: string;
    revoked: boolean;
    revokedAt: string | null;
}

// 37.16i. One row of the officials' print-record list.
export interface ElectionFormPrintRowDto {
    id: string;
    formCode: string;
    printedAt: string;
    printedByRole: string;
    phaseAtPrint: ElectionPhase;
    revokedAt: string | null;
    revokeReason: string | null;
}

export interface ElectionAuditEntryDto {
    seq: number;
    at: string;
    actorUserId: number | null;
    action: string;
    detailJson: string;
    hash: string;
}

export interface OpenedSeatBallotsDto {
    electionSeatId: number;
    ballots: number[][];
}

export interface OpenedBallotsDto {
    electionId: number;
    seats: OpenedSeatBallotsDto[];
}

export interface PublicElectionResultsDto {
    electionId: number;
    title: string;
    phase: ElectionPhase;
    declaredOn: string | null;
    eligibleVoters: number;
    ballotsCast: number;
    spoiledBallots: number;
    seats: PublicResultSeatDto[];
}

export interface ElectionResultDto {
    electionSeatId: number;
    nominationId: number;
    voteCount: number;
    isElected: boolean;
    isTie: boolean;
}

// Spec 023 (37.12b). Matches the backend ElectionPermission flags enum. Values are bit flags,
// summed to store a persona's full permission set as one number.
export const ELECTION_PERMISSION_FLAGS: Record<string, number> = {
    ViewDashboard: 1,
    ViewAudit: 2,
    ManageSetup: 4,
    ManageVoterRoll: 8,
    DecideNominations: 16,
    AppointOfficials: 32,
    SetBallotKey: 64,
    ChangePhase: 128,
    Count: 256,
    Declare: 512,
    DecideAppeals: 1024,
    Approve: 2048
};

export type ElectionPermissionName = keyof typeof ELECTION_PERMISSION_FLAGS;

export const ELECTION_PERMISSION_NAMES = Object.keys(ELECTION_PERMISSION_FLAGS) as ElectionPermissionName[];

// Matches Constants.Elections.PersonaGroups. The API refuses a group outside this list.
export const ELECTION_PERSONA_GROUPS: readonly string[] = [
    'Search Committee',
    'Election Commission',
    'Officials',
    'Observers',
    'Appeal Tribunal'
];

export interface ElectionPersonaDto {
    id: number;
    name: string;
    groupName: string;
    description: string;
    permissions: number;
    minCount: number;
    maxCount: number | null;
    showOnPublicBoard: boolean;
    takesOverFromAdmin: boolean;
    declarationText: string;
    sortOrder: number;
    isActive: boolean;
}

export interface SaveElectionPersonaDto {
    name: string;
    groupName: string;
    description: string;
    permissions: number;
    minCount: number;
    maxCount: number | null;
    showOnPublicBoard: boolean;
    takesOverFromAdmin: boolean;
    declarationText: string;
    sortOrder: number;
}

/** One row of `ElectionAppointmentDto` (37.12d). `isLive` means accepted, signed, not revoked, not expired. */
export interface ElectionAppointmentDto {
    id: number;
    electionId: number;
    electionTitle: string;
    personaId: number;
    personaName: string;
    declarationText: string;
    userId: number;
    memberId: number | null;
    displayName: string;
    email: string;
    phone: string | null;
    appointedAt: string;
    acceptedAt: string | null;
    declarationSignedAt: string | null;
    revokedAt: string | null;
    revokedReason: string | null;
    expiresAt: string | null;
    isLive: boolean;
    /** 37.13s. At most one live appointment per election has this set. */
    isReturningOfficer: boolean;
}

/** Body of POST /api/elections/{id}/appointments. Give a member, or a name and email, never both. */
export interface AppointRequest {
    personaId: number;
    memberId: number | null;
    displayName: string | null;
    email: string | null;
    phone: string | null;
    isReturningOfficer: boolean;
}

/** 37.13v. The open SuperAdmin unlock of the frozen rules. */
export interface ElectionRulesUnlockDto {
    id: number;
    openedByUserId: number;
    openedBy: string;
    reason: string;
    openedAt: string;
    expiresAt: string;
}
