import { PageResult } from '../../../shared/api/page-result';

export interface CreateSocialChallengeDto {
  name: string;
  start: string;
  duration: string;
  requiredParticipants: number;
  offersTraitor: boolean;
  rangeInMeters: number;
  xp: number;
  completionMessage: string;
  location: LocationDto | null;
}

export interface UpdateSocialChallengeDto {
  name: string;
  start: string;
  duration: string;
  requiredParticipants: number;
  offersTraitor: boolean;
  rangeInMeters: number;
  xp: number;
  completionMessage: string;
  location: LocationDto | null;
}

export type SocialChallengeStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export interface SocialChallengeDto {
  id: string;
  name: string;
  start: string;
  duration: string;
  end: string;
  requiredParticipants: number;
  offersTraitor: boolean;
  rangeInMeters: number;
  xp: number;
  completionMessage: string;
  status: SocialChallengeStatus;
  location: LocationDto | null;
}

export interface TraitorNeighborhoodQuizDto {
  id: string;
  name: string;
  location: LocationDto;
}

export interface TraitorNeighborhoodDto {
  radiusInMeters: number;
  requiredQuizCount: number;
  quizzes: TraitorNeighborhoodQuizDto[];
}

export type ChallengeType = 'SocialChallenge' | 'Quiz' | 'LocationChallenge' | 'TreasureHunt';

export interface ChallengeDto {
  id: string;
  type: ChallengeType;
  name: string;
  xp: number;
  status: string;
  location: LocationDto | null;
}

export type QuizStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export interface AnswerOptionDto {
  text: string;
  isCorrect: boolean;
}

export interface QuestionDto {
  text: string;
  options: AnswerOptionDto[];
}

export interface QuizLocationDto {
  latitude: number;
  longitude: number;
  rangeInMeters: number;
}

export interface CreateQuizDto {
  name: string;
  instructions: string;
  xp: number;
  questions: QuestionDto[];
  location: QuizLocationDto | null;
}

export interface UpdateQuizDto {
  name: string;
  instructions: string;
  xp: number;
  questions: QuestionDto[];
  location: QuizLocationDto | null;
}

export interface QuizDto {
  id: string;
  name: string;
  instructions: string;
  xp: number;
  status: QuizStatus;
  questions: QuestionDto[];
  location: QuizLocationDto | null;
}

export type LocationChallengeStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export interface LocationDto {
  latitude: number;
  longitude: number;
}

export interface HiddenPointDto {
  imageUrl: string;
  location: LocationDto;
}

export interface CreateLocationChallengeDto {
  name: string;
  xp: number;
  startLocation: LocationDto;
  hiddenPoints: HiddenPointDto[];
}

export interface UpdateLocationChallengeDto {
  name: string;
  xp: number;
  startLocation: LocationDto;
  hiddenPoints: HiddenPointDto[];
}

export interface LocationChallengeDto {
  id: string;
  name: string;
  xp: number;
  status: LocationChallengeStatus;
  startLocation: LocationDto;
  hiddenPoints: HiddenPointDto[];
}

export interface NearbyChallengeDto {
  id: string;
  type: ChallengeType;
  name: string;
  xp: number;
  latitude: number;
  longitude: number;
  distanceInMeters: number;
  metersToRange: number;
  isStarted: boolean;
  isSolved: boolean;
  earnedXp: number | null;
  social: NearbySocialChallengeDto | null;
  treasureHunt: NearbyTreasureHuntDto | null;
}

export interface NearbySocialChallengeDto {
  requiredParticipants: number;
  windowStart: string;
  isWindowOpen: boolean;
}

export interface NearbyTreasureHuntDto {
  description: string;
  challengeCount: number;
  solvedChallengeCount: number | null;
  deadlineAt: string | null;
}

export interface AnswerQuizDto {
  questionIndex: number;
  optionIndex: number;
}

export interface CurrentQuestionDto {
  index: number;
  text: string;
  options: string[];
}

export interface QuizProgressDto {
  quizId: string;
  questionCount: number;
  correctCount: number;
  lastAnswerCorrect: boolean | null;
  currentQuestion: CurrentQuestionDto | null;
  percentage: number | null;
  earnedXp: number | null;
  solvedAt: string | null;
}

export type LocationChallengeProgressState = 'Unavailable' | 'NotActivated' | 'Active' | 'Solved';

export interface HiddenPointProgressDto {
  number: number;
  imageUrl: string;
  location: LocationDto | null;
}

export interface LocationChallengeProgressDto {
  challengeId: string;
  state: LocationChallengeProgressState;
  name: string | null;
  center: LocationDto | null;
  searchRadiusInMeters: number | null;
  hiddenPoints: HiddenPointProgressDto[] | null;
  solvedAt: string | null;
  earnedXp: number | null;
}

export type SocialChallengeProgressState = 'InRun' | 'NotInRun' | 'Expired' | 'Solved';

export interface SocialChallengeProgressDto {
  challengeId: string;
  name: string;
  location: LocationDto | null;
  rangeInMeters: number;
  requiredParticipants: number;
  participantCount: number;
  lastCheckedAt: string | null;
  state: SocialChallengeProgressState;
  completionMessage: string | null;
  earnedXp: number | null;
  solvedAt: string | null;
}

export type TreasureHuntStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export interface HuntQuizDto {
  name: string;
  instructions: string;
  questions: QuestionDto[];
  location: QuizLocationDto;
}

export interface HuntLocationChallengeDto {
  name: string;
  startLocation: LocationDto;
  hiddenPoints: HiddenPointDto[];
}

export interface CreateTreasureHuntDto {
  name: string;
  description: string;
  xp: number;
  quiz: HuntQuizDto;
  locationChallenges: HuntLocationChallengeDto[];
}

export interface UpdateTreasureHuntDto {
  name: string;
  description: string;
  xp: number;
  quiz: HuntQuizDto;
  locationChallenges: HuntLocationChallengeDto[];
}

export interface TreasureHuntDto {
  id: string;
  name: string;
  description: string;
  xp: number;
  status: TreasureHuntStatus;
  quiz: HuntQuizDto;
  locationChallenges: HuntLocationChallengeDto[];
}

export interface TreasureHuntSummaryDto {
  id: string;
  name: string;
  status: TreasureHuntStatus;
  challengeCount: number;
}

export type PeakConquestDifficulty = 'Easy' | 'Medium' | 'Hard';

export type PeakConquestStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export interface CreatePeakConquestDto {
  name: string;
  description: string;
  difficulty: PeakConquestDifficulty;
}

export interface UpdatePeakConquestDto {
  name: string;
  description: string;
  difficulty: PeakConquestDifficulty;
}

export interface PeakConquestSummaryDto {
  id: string;
  name: string;
  difficulty: PeakConquestDifficulty;
  status: PeakConquestStatus;
  challengeCount: number;
  challengeWithoutLocationCount: number;
}

export interface PeakChallengeDto {
  id: string;
  number: number;
  name: string;
  start: string;
  duration: string;
  end: string;
  requiredParticipants: number;
  rangeInMeters: number;
  xp: number;
  completionMessage: string;
  location: LocationDto | null;
}

export interface PeakConquestDto {
  id: string;
  name: string;
  description: string;
  difficulty: PeakConquestDifficulty;
  status: PeakConquestStatus;
  lastChangedAt: string;
  challenges: PeakChallengeDto[];
}

export interface PublishPeakConquestDto {
  lastSeenChangeAt: string;
}

export interface PeakChallengeContentDto {
  name: string;
  start: string;
  duration: string;
  requiredParticipants: number;
  rangeInMeters: number;
  xp: number;
  completionMessage: string;
  location: LocationDto | null;
}

export type ClubConquestState = 'Available' | 'Registered' | 'Completed' | 'MissingBadges';

export interface PublishedPeakConquestSummaryDto {
  id: string;
  name: string;
  difficulty: PeakConquestDifficulty;
  challengeCount: number;
  solvedByClubCount: number;
  clubState: ClubConquestState | null;
  missingBadges: MissingBadgesDto | null;
}

export interface PlayerPeakChallengeDto {
  id: string;
  number: number;
  name: string;
  start: string;
  duration: string;
  end: string;
  requiredParticipants: number;
  rangeInMeters: number;
  xp: number;
  location: LocationDto;
}

export interface PublishedPeakConquestDto {
  id: string;
  name: string;
  description: string;
  difficulty: PeakConquestDifficulty;
  minimumTeamSize: number;
  challenges: PlayerPeakChallengeDto[];
}

export interface OwnedClubDto {
  id: string;
  name: string;
}

export interface ClubMemberDto {
  userId: string;
  email: string;
}

export interface MissingBadgesDto {
  count: number;
  difficulty: PeakConquestDifficulty;
}

export interface ClubForRegistrationDto {
  members: ClubMemberDto[];
  activeRegistrationId: string | null;
  hasCompletedConquest: boolean;
  missingBadges: MissingBadgesDto | null;
}

export interface RegisterClubDto {
  conquestId: string;
  clubId: string;
  participantIds: string[];
}

export interface WithdrawRegistrationDto {
  lastSeenConquestStatus: PeakConquestStatus;
  lastSeenSolvedChallengeCount: number;
}

export type PeakConquestRegistrationState = 'Active' | 'Withdrawn' | 'Completed' | 'Archived';

export interface RegistrationSummaryDto {
  id: string;
  conquestName: string;
  clubName: string;
  state: PeakConquestRegistrationState;
  registeredAt: string;
}

export interface RegistrationParticipantDto {
  userId: string;
  email: string;
  isMember: boolean;
}

export interface RegistrationAttemptDto {
  joinedUserIds: string[];
  endsAt: string;
}

export type RegistrationChallengeState = 'Solved' | 'Current' | 'Upcoming';

export interface RegistrationChallengeDto {
  challenge: PlayerPeakChallengeDto;
  state: RegistrationChallengeState;
  hasTakenPart: boolean;
  earnedXp: number | null;
  isAlreadyAwarded: boolean;
  completionMessage: string | null;
}

export interface ClubBadgeDto {
  conquestName: string;
  difficulty: PeakConquestDifficulty;
  awardedAt: string;
}

export interface RegistrationDto {
  id: string;
  conquestId: string;
  conquestName: string;
  conquestStatus: PeakConquestStatus;
  clubName: string;
  state: PeakConquestRegistrationState;
  registeredAt: string;
  minimumTeamSize: number;
  hasTooFewMembers: boolean;
  isOwner: boolean;
  isParticipant: boolean;
  solvedChallengeCount: number;
  completedAt: string | null;
  badge: ClubBadgeDto | null;
  currentAttempt: RegistrationAttemptDto | null;
  participants: RegistrationParticipantDto[];
  challenges: RegistrationChallengeDto[];
}

export type TreasureHuntProgressPhase = 'NotStarted' | 'InProgress' | 'Completed' | 'Expired';

export type TreasureHuntStepState = 'Solved' | 'Active' | 'Locked';

export interface TreasureHuntStepDto {
  index: number;
  name: string;
  state: TreasureHuntStepState;
  imageUrls: string[] | null;
}

export interface HuntQuizProgressDto {
  name: string;
  instructions: string;
  questionCount: number;
  currentQuestion: CurrentQuestionDto | null;
  correctCount: number | null;
  percentage: number | null;
  isSolved: boolean | null;
}

export interface ActiveLocationChallengeDto {
  index: number;
  startLocation: LocationDto;
  searchRadiusInMeters: number | null;
  discoveredPointNumbers: number[];
}

export interface TreasureHuntProgressDto {
  treasureHuntId: string;
  name: string;
  description: string;
  xp: number;
  challengeCount: number;
  phase: TreasureHuntProgressPhase;
  metersToRange: number | null;
  startedAt: string | null;
  deadlineAt: string | null;
  elapsedMinutes: number | null;
  completedAt: string | null;
  awardedXp: number | null;
  steps: TreasureHuntStepDto[];
  quiz: HuntQuizProgressDto | null;
  activeLocationChallenge: ActiveLocationChallengeDto | null;
}

export interface TreasureHuntStatisticsDto {
  startedCount: number;
  completedCount: number;
  abandonedCount: number;
  completedPercentage: number | null;
  fastestDurationInSeconds: number | null;
  averageDurationInSeconds: number | null;
}

export interface LeaderboardEntryDto {
  place: number;
  player: string;
  durationInSeconds: number;
  completedAt: string;
  isCurrentPlayer: boolean;
}

export interface TreasureHuntLeaderboardDto {
  id: string;
  name: string;
  isLocked: boolean;
  statistics: TreasureHuntStatisticsDto;
  entries: PageResult<LeaderboardEntryDto>;
}

export interface XpGainDto {
  source: ChallengeType;
  challengeName: string | null;
  xp: number;
  earnedAt: string;
}

export interface XpHistoryDto {
  totalXp: number;
  gains: PageResult<XpGainDto>;
}

export type GoalType =
  | 'CollectXp'
  | 'SolveQuizzes'
  | 'SolveLocationChallenges'
  | 'SolveSocialChallenges'
  | 'CompleteTreasureHunts';

export interface CreatePersonalGoalDto {
  type: GoalType;
  targetValue: number;
  deadline: string;
}

export interface UpdatePersonalGoalDto {
  targetValue: number;
  deadline: string;
}

export interface PersonalGoalDto {
  id: string;
  type: GoalType;
  targetValue: number;
  progress: number;
  deadline: string;
}

export interface ActivePersonalGoalsDto {
  goals: PersonalGoalDto[];
  canSetGoal: boolean;
}

export type GoalState = 'Active' | 'Completed' | 'Expired';

export interface GoalTypeStatisticsDto {
  type: GoalType;
  completionRate: number | null;
  averageCompletionDuration: string | null;
}

export interface EndedPersonalGoalDto {
  id: string;
  type: GoalType;
  targetValue: number;
  progress: number;
  deadline: string;
  state: GoalState;
  completedAt: string | null;
}

export interface PersonalGoalHistoryDto {
  statistics: GoalTypeStatisticsDto[];
  goals: PageResult<EndedPersonalGoalDto>;
}

export interface TreasureHuntBadgeDto {
  name: string;
  imageKey: string;
  place: number;
  treasureHuntName: string;
  awardedAt: string;
  treasureHuntId: string;
  treasureHuntExists: boolean;
}

export type TraitorGameStatus = 'Offered' | 'InProgress' | 'Voting' | 'Finished' | 'Failed' | 'Cancelled';

export type TraitorGameResponse = 'Pending' | 'Accepted' | 'Declined';

export type TraitorGameFailureReason = 'NotEnoughPlayers' | 'NotEnoughQuizzes' | 'StartedTooLate';

export interface TraitorOfferDto {
  gameId: string;
  status: TraitorGameStatus;
  response: TraitorGameResponse;
  offerEndsAt: string;
  gameDurationInMinutes: number;
  traitorAbsenceLimitInMinutes: number;
  acceptedPlayers: string[];
  missingPlayers: number;
  failureReason: TraitorGameFailureReason | null;
  hasLeft: boolean;
}

export interface TraitorTaskDto {
  quizId: string;
  name: string | null;
  location: QuizLocationDto | null;
  isCorrect: boolean | null;
  metersToRange: number | null;
}

export interface TraitorPlayerDto {
  playerId: string;
  name: string;
  hasLeft: boolean;
}

export interface TraitorVotingDto {
  endsAt: string;
  votedCount: number;
  playerCount: number;
  votedForPlayerId: string | null;
}

export interface TraitorGameDto {
  gameId: string;
  challengeId: string;
  status: TraitorGameStatus;
  hasLeft: boolean;
  traitorName: string | null;
  isTraitor: boolean | null;
  tasks: TraitorTaskDto[];
  players: TraitorPlayerDto[];
  tasksEndAt: string | null;
  isInTaskPhase: boolean;
  traitorAbsenceLimitInMinutes: number | null;
  voting: TraitorVotingDto | null;
  startedLocks: TraitorStartedLockDto[];
}

export interface TraitorStartedLockDto {
  quizId: string;
  name: string | null;
  location: QuizLocationDto | null;
  startsAt: string;
  endsAt: string;
  isActive: boolean;
}

export interface CastTraitorVoteDto {
  votedForPlayerId: string;
}

export type TraitorGameWinner = 'Team' | 'Traitor';

export interface TraitorRevealedVoteDto {
  playerId: string;
  votedForPlayerId: string | null;
}

export interface TraitorRevealDto {
  winner: TraitorGameWinner;
  traitorId: string;
  isTraitorFound: boolean;
  solvedTeamTaskCount: number;
  teamTaskCount: number;
  votes: TraitorRevealedVoteDto[];
  locks: TraitorRevealedLockDto[];
}

export interface TraitorRevealedLockDto {
  pointName: string | null;
  startsAt: string;
  playersInRangeIds: string[];
  playersInRangeAtStartIds: string[] | null;
}

export interface AnswerTraitorTaskDto {
  optionIndex: number;
}

export interface TraitorTaskQuestionDto {
  text: string;
  options: string[];
}

export interface TraitorGameStatisticsDto {
  traitorWinRate: number | null;
  traitorFoundRate: number | null;
  averageSolvedTeamTaskRate: number | null;
  averageTraitorVoteRate: number | null;
  averagePlayerCount: number | null;
  traitorAloneInRangeLockRate: number | null;
  cancelledGameRate: number | null;
}

export interface TraitorChallengeStatisticsDto {
  challengeId: string;
  challengeName: string;
  statistics: TraitorGameStatisticsDto;
}

export interface TraitorStatisticsOverviewDto {
  challenges: TraitorChallengeStatisticsDto[];
  allChallenges: TraitorGameStatisticsDto;
}

export interface TraitorLockOptionsDto {
  remainingLocks: number;
  points: TraitorLockPointDto[];
}

export interface TraitorLockPointDto {
  quizId: string;
  name: string | null;
  location: QuizLocationDto | null;
  metersToRange: number | null;
  lockStartsAt: string | null;
  lockEndsAt: string | null;
  isLocked: boolean;
  refusalReason: string | null;
}
