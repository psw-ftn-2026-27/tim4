export type TourDifficulty = 'Easy' | 'Moderate' | 'Hard';

export type TourStatus = 'Draft' | 'Published' | 'Archived';

export type TransportMode = 'Walking' | 'Bicycle' | 'Car';

export interface TransportTimeDto {
  transport: TransportMode;
  minutes: number;
}

export interface TourDto {
  id: string;
  authorId: string;
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  status: TourStatus;
  publishedAt: string | null;
  archivedAt: string | null;
  recommendedGroupSizeMin: number;
  recommendedGroupSizeMax: number;
  transportTimes: TransportTimeDto[];
  lengthInKm: number;
}

export interface AuthoredTourDto {
  tour: TourDto;
  hasReportedPlaces: boolean;
}

export interface KeyPointDto {
  id: string;
  name: string;
  description: string;
  imageAddress: string;
  secret: string | null;
  latitude: number;
  longitude: number;
  isVisibleWithoutPurchase: boolean;
  isSecondary: boolean;
  detailCount: number;
  challenge: KeyPointChallengeDto | null;
}

export type DayOfWeek =
  'Sunday' | 'Monday' | 'Tuesday' | 'Wednesday' | 'Thursday' | 'Friday' | 'Saturday';

export interface SeasonDto {
  startMonth: number;
  startDay: number;
  endMonth: number;
  endDay: number;
}

export interface OpeningHoursDto {
  day: DayOfWeek;
  start: string;
  end: string;
}

export interface AvailabilityDto {
  seasons: SeasonDto[];
  openingHours: OpeningHoursDto[];
  isTemporarilyClosed: boolean;
}

export interface AlternativeAvailabilityDto {
  id: string;
  name: string;
  availability: AvailabilityDto;
  reportCount: number;
  lastReportedAt: string | null;
}

export interface KeyPointAvailabilityDto {
  id: string;
  name: string;
  isSecondary: boolean;
  availability: AvailabilityDto;
  alternatives: AlternativeAvailabilityDto[];
  reportCount: number;
  lastReportedAt: string | null;
}

export interface AlternativeDto {
  id: string;
  name: string;
  latitude: number;
  longitude: number;
  story: string;
}

export interface SaveAlternativeDto {
  name: string;
  latitude: number;
  longitude: number;
  story: string;
}

export interface MoveAlternativeDto {
  position: number;
}

export type ChallengeKind = 'Quiz' | 'LocationChallenge';

export interface KeyPointChallengeDto {
  kind: ChallengeKind;
  challengeId: string;
  name: string | null;
  isAvailable: boolean;
}

export interface ChallengeSuggestionDto {
  kind: ChallengeKind;
  challengeId: string;
  name: string;
  distanceInMeters: number;
}

export interface AttachChallengeDto {
  kind: ChallengeKind;
  challengeId: string;
}

export interface KeyPointDetailDto {
  id: string;
  name: string;
  story: string;
  left: number;
  top: number;
  width: number;
  height: number;
}

export interface KeyPointWithDetailsDto {
  keyPointName: string;
  imageAddress: string;
  tourStatus: TourStatus;
  details: KeyPointDetailDto[];
}

export interface SaveKeyPointDetailDto {
  name: string;
  story: string;
  left: number;
  top: number;
  width: number;
  height: number;
}

export interface TourKeyPointDto {
  id: string;
  name: string;
  description: string;
  imageAddress: string;
  secret: string | null;
  latitude: number;
  longitude: number;
  isVisibleWithoutPurchase: boolean;
}

export interface TourDetailsDto {
  id: string;
  authorId: string;
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  lengthInKm: number;
  transportTimes: TransportTimeDto[];
  keyPoints: TourKeyPointDto[];
  price: number | null;
  regularPrice: number | null;
  discountPercent: number | null;
  isPurchased: boolean;
  isInProgress: boolean;
}

export interface KeyPointDetailsDto {
  name: string;
  description: string;
  secret: string | null;
  latitude: number;
  longitude: number;
  isVisibleWithoutPurchase: boolean;
  tourLengthInKm: number;
}

export type StoryRating = 'Complete' | 'Shortened' | 'Incomplete';

export type PlannedStopOutcome = 'Kept' | 'Replaced' | 'Dropped';

export type UnavailabilityReason =
  | 'TemporarilyClosed'
  | 'OutOfSeason'
  | 'OutsideOpeningHours'
  | 'ClosesBeforeStayEnds'
  | 'ReportedClosed';

export interface TourPlanRequestDto {
  departure: string;
  transport: TransportMode;
  omittedPlaceIds: string[] | null;
}

export interface MissingKeyPointsDto {
  names: string[];
  hiddenCount: number;
}

export interface TourPlanDto {
  rating: StoryRating;
  missingKeyPoints: MissingKeyPointsDto;
  details: TourPlanDetailsDto | null;
}

export interface TourPlanDetailsDto {
  departure: string;
  transport: TransportMode;
  durationInMinutes: number;
  stops: PlannedStopDto[];
  reports: PlaceReportDto[];
}

export interface PlaceReportDto {
  placeId: string;
  placeName: string;
  reportedAt: string;
}

export interface PlannedStopDto {
  keyPointId: string;
  keyPointName: string;
  isSecondary: boolean;
  arrival: string;
  keyPointArrival: string;
  outcome: PlannedStopOutcome;
  reason: UnavailabilityReason | null;
  alternativeName: string | null;
  location: LocationDto | null;
}

export interface CreateTourDto {
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  recommendedGroupSizeMin: number;
  recommendedGroupSizeMax: number;
  // Only when the tour is created from a zone of the search analytics.
  sourceZoneRow?: number | null;
  sourceZoneColumn?: number | null;
}

export type TourPricingType = 'Free' | 'Paid';

export interface PublishTourDto {
  pricingType: TourPricingType | null;
  pricingAmount: number | null;
}

export interface TourPreferenceDto {
  difficulties: TourDifficulty[];
  transport: TransportMode | null;
  tags: string[];
  openSearchWithPreferences: boolean;
}

export type TourSort =
  | 'DifficultyAscending'
  | 'DifficultyDescending'
  | 'PriceAscending'
  | 'PriceDescending'
  | 'HighestDiscount';

export interface PublishedTourSearchDto {
  name: string | null;
  difficulties: TourDifficulty[] | null;
  tags: string[] | null;
  transport: TransportMode | null;
  priceFrom: number | null;
  priceTo: number | null;
  lengthFrom: number | null;
  lengthTo: number | null;
  onlyDiscounted: boolean;
  sort: TourSort | null;
  latitude: number | null;
  longitude: number | null;
  radiusInKm: number | null;
  departure: string | null;
}

export interface LocationDto {
  latitude: number;
  longitude: number;
}

export interface PublishedTourDto {
  tour: TourDto;
  price: number | null;
  regularPrice: number | null;
  discountPercent: number | null;
  pinLocation: LocationDto | null;
  isInProgress: boolean;
  isPurchased: boolean;
  storyRating: StoryRating | null;
  missingKeyPoints: MissingKeyPointsDto | null;
}

export interface PurchasedTourDto {
  tour: TourDto;
  pinLocation: LocationDto;
  isInProgress: boolean;
  lastCompletedExecutionId: string | null;
}

export interface RecordLocationSearchDto {
  latitude: number;
  longitude: number;
  radiusInKm: number;
  name: string | null;
  difficulties: TourDifficulty[] | null;
  tags: string[] | null;
  transport: TransportMode | null;
  priceFrom: number | null;
  priceTo: number | null;
  lengthFrom: number | null;
  lengthTo: number | null;
  departure: string | null;
}

export interface StartTourDto {
  tourId: string;
  latitude: number;
  longitude: number;
  transport: TransportMode | null;
  moment: string;
  omittedPlaceIds: string[] | null;
  keptPlaceIds: string[] | null;
}

export type StoryState = 'NotReached' | 'NoChallenge' | 'Locked' | 'Unlocked';

export interface ActiveKeyPointDto {
  id: string;
  placeId: string;
  name: string;
  latitude: number;
  longitude: number;
  storyState: StoryState;
  challenge: KeyPointChallengeDto | null;
}

export interface ActiveTourDto {
  executionId: string;
  tourId: string;
  tourName: string;
  keyPoints: ActiveKeyPointDto[];
  nextKeyPointId: string;
  reachedKeyPointCount: number;
  reachedKeyPoints: ReachedKeyPointDto[];
  plan: ActivePlanDto | null;
  warnings: PlanWarningDto[];
}

export interface ActivePlanDto {
  rating: StoryRating;
  remainingMinutes: number;
  stops: ActiveStopDto[];
}

export interface ActiveStopDto {
  keyPointId: string;
  keyPointName: string;
  isSecondary: boolean;
  outcome: PlannedStopOutcome;
  reason: UnavailabilityReason | null;
  alternativeName: string | null;
  arrival: string;
  isReached: boolean;
}

export type PlanChangeCause = 'AuthorChange' | 'TouristReport';

export interface PlanWarningDto {
  placeId: string;
  placeName: string;
  cause: PlanChangeCause;
  reason: UnavailabilityReason;
  reportedAt: string | null;
}

export interface ReportClosedDto {
  placeId: string;
  moment: string;
}

export interface PlanChangeDto {
  placeIds: string[];
  moment: string;
}

export interface ReplanningResultDto {
  status: TourExecutionStatus;
}

export interface ReachedKeyPointDto {
  id: string;
  name: string;
  secret: string | null;
  imageAddress: string | null;
  details: ReachedKeyPointDetailDto[];
}

export interface ReachedKeyPointDetailDto {
  id: string;
  name: string;
  left: number;
  top: number;
  width: number;
  height: number;
  isFound: boolean;
  story: string | null;
}

export interface FindDetailDto {
  keyPointId: string;
  detailId: string;
}

export interface UnlockStoryDto {
  keyPointId: string;
}

export interface CheckPositionDto {
  latitude: number;
  longitude: number;
}

export type PositionCheckOutcome = 'NotNear' | 'ReachedKeyPoint' | 'CompletedTour';

export interface PositionCheckResultDto {
  outcome: PositionCheckOutcome;
}

export type TourExecutionStatus = 'InProgress' | 'Completed' | 'Abandoned';

export interface TourExecutionDto {
  executionId: string;
  tourName: string;
  status: TourExecutionStatus;
  reachedKeyPoints: ReachedKeyPointDto[];
  startedAt: string;
  durationInMinutes: number;
  walkedKm: number;
  plannedKeyPoints: PlannedKeyPointDto[];
  walkedPath: LocationDto[][];
  leftOutKeyPoints: LeftOutKeyPointDto[];
}

export interface LeftOutKeyPointDto {
  id: string;
  name: string;
  reason: UnavailabilityReason;
}

export interface PlannedKeyPointDto {
  id: string;
  name: string;
  latitude: number;
  longitude: number;
  reachedAt: string | null;
}

export interface PastExecutionDto {
  executionId: string;
  tourId: string;
  tourName: string;
  status: TourExecutionStatus;
  startedAt: string;
  durationInMinutes: number;
  reachedPercent: number;
  walkedKm: number;
  canResume: boolean;
}

export interface ExecutionHistoryDto {
  executions: PastExecutionDto[];
  completedCount: number;
  abandonedCount: number;
  completionPercent: number;
  walkedKm: number;
  averageCompletedMinutes: number | null;
  favoriteTags: string[];
}

export type NarrationSource = 'Recorded' | 'Uploaded' | 'Generated';

export interface NarrationTakeDto {
  id: string;
  source: NarrationSource;
  audioFileName: string;
  durationInSeconds: number;
  trimStartInSeconds: number | null;
  trimEndInSeconds: number | null;
  transcript: string;
  voice: string | null;
  speed: number | null;
  createdAt: string;
}

export interface KeyPointNarrationDto {
  id: string;
  keyPointId: string;
  activeTakeId: string | null;
  takes: NarrationTakeDto[];
}

export interface AddNarrationTakeDto {
  isRecorded: boolean;
  durationInSeconds: number;
  transcript: string;
}

export interface TrimNarrationTakeDto {
  startInSeconds: number;
  endInSeconds: number;
}

export interface GenerateNarrationTakeDto {
  transcript: string;
  voice: string;
  speed: number;
}

export type NarrationStatus = 'NoStory' | 'Unreached' | 'NotListened' | 'Listened';

export interface RecordListeningDto {
  keyPointId: string;
  listenedSeconds: number;
}

export interface PlayableNarrationDto {
  audioFileName: string;
  durationInSeconds: number;
  trimStartInSeconds: number | null;
  trimEndInSeconds: number | null;
  transcript: string;
}

export interface ExecutionNarrationDto {
  keyPointId: string;
  keyPointName: string;
  status: NarrationStatus;
  story: PlayableNarrationDto | null;
}

export interface KeyPointListeningAnalyticsDto {
  keyPointId: string;
  keyPointName: string;
  source: NarrationSource;
  audioFileName: string;
  durationInSeconds: number;
  trimStartInSeconds: number | null;
  trimEndInSeconds: number | null;
  reachedCount: number;
  playCount: number;
  completionRate: number | null;
  averageListenedShare: number | null;
  averageStopSecond: number | null;
  replayCount: number;
  stopHeatmap: number[];
}

export interface TourListeningAnalyticsDto {
  tourId: string;
  tourName: string;
  keyPoints: KeyPointListeningAnalyticsDto[];
  authorVoiceCompletionRate: number | null;
  generatedCompletionRate: number | null;
  weakestKeyPointId: string | null;
}

export interface TourFindingDto {
  tourId: string;
  tourName: string;
  executionId: string;
  foundCount: number;
  detailCount: number;
  foundPercent: number;
}

export interface MostMissedTourDto {
  tourId: string;
  tourName: string;
  executionId: string;
  missedCount: number;
}

export interface LastFindDto {
  detailName: string;
  tourName: string;
  foundAt: string;
}

export interface MyDetailsDto {
  visitedTourCount: number;
  foundCount: number;
  detailCount: number;
  foundPercent: number;
  tours: TourFindingDto[];
  averageMinutesToFind: number | null;
  mostMissedTour: MostMissedTourDto | null;
  lastFind: LastFindDto | null;
}

export interface ChallengeFunnelStepDto {
  keyPointId: string;
  keyPointName: string;
  reachedCount: number;
  unlockedCount: number;
  unlockRate: number | null;
  averageMinutesToUnlock: number | null;
  abandonedWhileLockedCount: number;
  isHardest: boolean;
}

export interface ChallengeFunnelDto {
  tourId: string;
  tourName: string;
  steps: ChallengeFunnelStepDto[];
}

// Search analytics (E41): the searches tourists ran in an area of the map and a period.

export interface SearchZoneDto {
  row: number;
  column: number;
  south: number;
  west: number;
  north: number;
  east: number;
  centerLatitude: number;
  centerLongitude: number;
}

export interface DifficultyUsageDto {
  difficulty: TourDifficulty;
  count: number;
}

export interface TagUsageDto {
  tag: string;
  count: number;
}

export interface PriceRangeUsageDto {
  priceFrom: number | null;
  priceTo: number | null;
  count: number;
}

export interface WeeklySearchCountDto {
  // A date without time, e.g. "2026-12-21", the Monday of the week.
  weekStart: string;
  count: number;
}

export interface ZoneCoverageDto {
  tourId: string;
  tourName: string;
  publishedAt: string;
  searchesBefore: number;
  searchesAfter: number;
}

export interface SearchZoneStatsDto {
  zone: SearchZoneDto;
  searchCount: number;
  averageResultCount: number | null;
  isUnderserved: boolean;
  // From 1 to 4, by the number of searches.
  level: number;
  coverage: ZoneCoverageDto | null;
}

export interface SearchAreaAnalyticsDto {
  searchCount: number;
  averageResultCount: number | null;
  topDifficulties: DifficultyUsageDto[];
  topTags: TagUsageDto[];
  topPriceRanges: PriceRangeUsageDto[];
  zones: SearchZoneStatsDto[];
}

export interface SearchZoneDetailsDto {
  zone: SearchZoneDto;
  searchCount: number;
  averageResultCount: number | null;
  topTags: TagUsageDto[];
  topDifficulties: DifficultyUsageDto[];
  weeklyTrend: WeeklySearchCountDto[];
}
