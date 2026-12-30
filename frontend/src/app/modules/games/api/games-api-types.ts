export type QuizStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export interface ChallengeDto {
  id: string;
  name: string;
  status: QuizStatus;
  totalXp: number;
}

export interface AnswerOptionDto {
  text: string;
  isCorrect: boolean;
}

export interface QuestionDto {
  id: string;
  text: string;
  xpReward: number;
  options: AnswerOptionDto[];
}

export interface QuizDto {
  id: string;
  name: string;
  instructions: string;
  status: QuizStatus;
  questions: QuestionDto[];
  latitude: number;
  longitude: number;
  rangeInMeters: number;
}

export interface QuestionContentDto {
  text: string;
  xpReward: number;
  options: AnswerOptionDto[];
}

export interface QuizContentDto {
  name: string;
  instructions: string;
  questions: QuestionContentDto[];
  latitude: number;
  longitude: number;
  rangeInMeters: number;
}

export type SocialChallengeStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export interface SocialChallengeDetailsDto {
  name: string;
  start: string;
  end: string;
  requiredParticipants: number;
  rangeInMeters: number;
  xpReward: number;
  completionMessage: string;
  latitude: number | null;
  longitude: number | null;
}

export interface SocialChallengeDto extends SocialChallengeDetailsDto {
  id: string;
  status: SocialChallengeStatus;
}

export interface LocationChallengeDto {
  status: SocialChallengeStatus;
  id: string;
  name: string;
  startLatitude: number;
  startLongitude: number;
  xpReward: number;
  pointCount: number;
  started: boolean;
  earnedXp: number | null;
}

export interface LocationChallengeDetailsDto {
  challenge: LocationChallengeDto;
  points: HiddenLocationDto[];
}

export interface HiddenLocationDto {
  id: string;
  latitude: number;
  longitude: number;
  imageAddress: string;
}

export interface LocationChallengeContentDto {
  name: string;
  startLatitude: number;
  startLongitude: number;
  xpReward: number;
  points: HiddenLocationContentDto[];
}

export interface HiddenLocationContentDto {
  latitude: number | null;
  longitude: number | null;
  image: File;
}

export interface CheckLocationDto {
  latitude: number | null;
  longitude: number | null;
}

export type TreasureHuntStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export interface TreasureHuntDto {
  id: string;
  name: string;
  status: TreasureHuntStatus;
  xpReward: number;
}

export interface TreasureHuntDetailsDto {
  id: string;
  name: string;
  description: string;
  xpReward: number;
  status: TreasureHuntStatus;
  quiz: HuntQuizDto;
  locationChallenges: HuntLocationChallengeDto[];
}

export interface HuntQuizDto {
  questions: HuntQuestionDto[];
  latitude: number;
  longitude: number;
  rangeInMeters: number;
}

export interface HuntQuestionDto {
  id: string;
  text: string;
  options: HuntAnswerOptionDto[];
}

export interface HuntAnswerOptionDto {
  text: string;
  isCorrect: boolean;
}

export interface HuntLocationChallengeDto {
  orderNumber: number;
  startLatitude: number;
  startLongitude: number;
  hiddenLocations: HuntHiddenLocationDto[];
}

export interface HuntHiddenLocationDto {
  pointId: string;
  latitude: number;
  longitude: number;
  imageAddress: string;
}

export interface TreasureHuntContentDto {
  name: string;
  description: string;
  xpReward: number;
  quiz: HuntQuizContentDto;
  locationChallenges: HuntLocationChallengeContentDto[] | null;
}

export interface HuntQuizContentDto {
  questions: HuntQuestionContentDto[] | null;
  latitude: number;
  longitude: number;
  rangeInMeters: number;
}

export interface HuntQuestionContentDto {
  text: string;
  options: HuntAnswerOptionDto[] | null;
}

export interface HuntLocationChallengeContentDto {
  startLatitude: number | null;
  startLongitude: number | null;
  hiddenLocations: HuntHiddenLocationContentDto[] | null;
}

export interface HuntHiddenLocationContentDto {
  latitude: number | null;
  longitude: number | null;
  image: File | null;
  pointId: string | null;
}

export type HuntPricingType = 'Free' | 'Paid';

export interface PublishTreasureHuntDto {
  pricingType: HuntPricingType | null;
  pricingAmount: number | null;
}

export interface ArchivedHuntDto {
  awardedBadgeCount: number;
}

export interface LocationChallengePlayDto {
  challenge: LocationChallengeDto;
  attempt: LocationChallengeProgressDto | null;
}

export interface LocationChallengeProgressDto {
  radiusInMeters: number;
  completedAt: string | null;
  awardedXp: number;
  points: LocationChallengePointProgressDto[];
}

export interface LocationChallengePointProgressDto {
  id: string;
  discovered: boolean;
  imageAddress: string;
}

export type QuizProgress = 'NotStarted' | 'Started' | 'Solved';

export interface QuizMapItemDto {
  id: string;
  name: string;
  instructions: string;
  latitude: number;
  longitude: number;
  progress: QuizProgress;
  earnedXp: number | null;
}

export interface QuizAttemptDto {
  quizId: string;
  name: string;
  instructions: string;
  answeredCount: number;
  questionCount: number;
  currentQuestion: CurrentQuestionDto | null;
  result: QuizResultDto | null;
}

export interface CurrentQuestionDto {
  id: string;
  text: string;
  options: string[];
}

export interface QuizResultDto {
  earnedXp: number;
  totalXp: number;
  percentage: number;
}

export interface QuizPositionDto {
  latitude: number;
  longitude: number;
}

export interface AnswerDto {
  selectedOptions: number[];
}

export interface SocialChallengeMapItemDto {
  id: string;
  name: string;
  latitude: number;
  longitude: number;
  xpReward: number;
  solved: boolean;
  awardedXp: number | null;
}

export interface SocialChallengeRunDto {
  isParticipant: boolean;
  activeParticipantCount: number;
  requiredParticipants: number;
  completionMessage: string | null;
  awardedXp: number | null;
}

export interface SocialChallengePositionDto {
  latitude: number;
  longitude: number;
}

export interface TotalXpDto {
  totalXp: number;
}

export type XpSource = 'Location' | 'Quiz' | 'Social' | 'TreasureHunt' | 'Relay' | 'SummitConquest';
export type PlayerTitle = 'Beginner' | 'Explorer' | 'Adventurer' | 'Champion';

export interface XpAwardDto {
  id: string;
  source: XpSource;
  sourceId: string;
  xp: number;
  earnedAt: string;
  sourceName: string | null;
}

export interface ReachedTitleDto {
  title: PlayerTitle;
  reachedAt: string;
}

export interface TitleThresholdDto {
  title: PlayerTitle;
  requiredXp: number;
}

export interface TitleProgressDto {
  totalXp: number;
  currentTitle: PlayerTitle;
  currentTitleXp: number;
  nextTitle: PlayerTitle | null;
  nextTitleXp: number | null;
  history: ReachedTitleDto[];
  thresholds: TitleThresholdDto[];
}

export interface BadgeDto {
  id: string;
  name: string;
  imageUrl: string;
  place: number;
  huntId: string;
  huntName: string;
  awardedAt: string;
}

export type GoalType =
  'Experience' | 'SocialChallenges' | 'Quizzes' | 'LocationChallenges' | 'TreasureHunts';
export type GoalStatus = 'Active' | 'Fulfilled' | 'Expired';

export interface PersonalGoalDto {
  id: string;
  type: GoalType;
  status: GoalStatus;
  target: number;
  progress: number;
  createdAt: string;
  deadline: string;
  fulfilledAt: string | null;
}

export interface GoalStatisticsDto {
  type: GoalType;
  fulfilled: number;
  expired: number;
  fulfilledPercentage: number;
  averageMinutesToFulfill: number | null;
}

export interface CreateGoalDto {
  type: GoalType;
  target: number;
  deadline: string;
}

export interface UpdateGoalDto {
  target: number;
  deadline: string;
}

export interface PublishedTreasureHuntDto {
  id: string;
  name: string;
  description: string;
  xpReward: number;
  challengeCount: number;
  price: number | null;
  isPurchased: boolean;
}

export interface TreasureHuntPlayDto {
  id: string;
  name: string;
  description: string;
  xpReward: number;
  challengeCount: number;
  price: number | null;
  isPurchased: boolean;
  isRetired: boolean;
  startPoint: HuntStartPointDto | null;
  attempt: HuntAttemptDto | null;
}

export interface HuntStartPointDto {
  latitude: number;
  longitude: number;
  rangeInMeters: number;
}

export type TreasureHuntAttemptStatus = 'InProgress' | 'Completed' | 'Abandoned';

export interface HuntAttemptDto {
  status: TreasureHuntAttemptStatus;
  deadline: string;
  startedAt: string;
  currentOrder: number;
  quiz: HuntQuizPlayDto | null;
  locationChallenges: HuntLocationChallengePlayDto[];
  completion: HuntCompletionDto | null;
}

export interface HuntQuizPlayDto {
  questions: HuntQuizQuestionDto[];
  answeredCount: number;
  correctAnswerCount: number;
  isRoundFailed: boolean;
}

export interface HuntQuizQuestionDto {
  id: string;
  text: string;
  options: string[];
}

export interface HuntLocationChallengePlayDto {
  orderNumber: number;
  isSolved: boolean;
  points: HuntPointPlayDto[];
}

export interface HuntPointPlayDto {
  pointId: string;
  imageAddress: string;
  isFound: boolean;
}

// duration is a TimeSpan, which the server writes as "[d.]hh:mm:ss[.fffffff]".
export interface HuntCompletionDto {
  completedAt: string;
  duration: string;
  earnedXp: number;
  newTitle: PlayerTitle | null;
}

export interface LeaderboardEntryDto {
  userId: string;
  email: string | null;
  duration: string;
  completedAt: string;
}

export interface HuntPositionDto {
  latitude: number;
  longitude: number;
}

export interface HuntQuestionAnswerDto {
  selectedOptions: number[] | null;
}

// Neither Expired nor Finished is stored on the server: Expired is an open duel whose join period
// has passed, and Finished a duel in progress whose last round has ended or in which a player
// surrendered.
export type DuelState = 'Open' | 'InProgress' | 'Cancelled' | 'Expired' | 'Finished';

export interface DuelDto {
  id: string;
  code: string;
  state: DuelState;
  quizName: string;
  creatorId: string;
  creatorEmail: string | null;
  opponentId: string | null;
  opponentEmail: string | null;
  roundCount: number;
  creatorScore: number;
  opponentScore: number;
  round: DuelRoundDto | null;
  winnerId: string | null;
  surrenderedBy: string | null;
}

export interface DuelRoundDto {
  number: number;
  question: string;
  options: string[];
  hasEnded: boolean;
  deadline: string | null;
  playerSelection: number[] | null;
  otherPlayerAnswered: boolean;
  otherPlayerSelection: number[] | null;
  correctOptions: number[] | null;
  winnerId: string | null;
}

export interface AnswerDuelDto {
  selectedOptions: number[];
}

export interface OpenDuelDto {
  quizId: string;
  latitude: number;
  longitude: number;
}

export interface JoinDuelDto {
  code: string;
  latitude: number;
  longitude: number;
}

// Result and WonBy are from the side of the signed-in explorer.
export type DuelResult = 'Win' | 'Loss' | 'Draw';

export type RoundWonBy = 'Player' | 'Opponent' | 'Nobody';

export interface RivalDto {
  opponentId: string;
  opponentEmail: string | null;
  wins: number;
  losses: number;
  draws: number;
}

export interface RivalryDto {
  opponentId: string;
  opponentEmail: string | null;
  player: RivalryScoreDto;
  opponent: RivalryScoreDto;
  recentDuels: RivalryDuelDto[];
}

export interface RivalryScoreDto {
  wins: number;
  losses: number;
  draws: number;
  correctAnswerPercentage: number | null;
  averageAnswerSeconds: number | null;
  longestStreak: number;
}

export interface RivalryDuelDto {
  duelId: string;
  playedAt: string;
  quizName: string | null;
  result: DuelResult;
  rounds: RivalryRoundDto[];
}

export interface RivalryRoundDto {
  wonBy: RoundWonBy;
  winnerAnswerSeconds: number | null;
}
