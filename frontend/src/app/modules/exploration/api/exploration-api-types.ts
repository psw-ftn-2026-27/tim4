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

export interface KeyPointDto {
  id: string;
  name: string;
  description: string;
  imageAddress: string;
  secret: string | null;
  latitude: number;
  longitude: number;
  isVisibleWithoutPurchase: boolean;
  detailCount: number;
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

export interface CreateTourDto {
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  recommendedGroupSizeMin: number;
  recommendedGroupSizeMax: number;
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
  | 'PriceDescending';

export interface PublishedTourSearchDto {
  name: string | null;
  difficulties: TourDifficulty[] | null;
  tags: string[] | null;
  transport: TransportMode | null;
  priceFrom: number | null;
  priceTo: number | null;
  lengthFrom: number | null;
  lengthTo: number | null;
  sort: TourSort | null;
  latitude: number | null;
  longitude: number | null;
  radiusInKm: number | null;
}

export interface LocationDto {
  latitude: number;
  longitude: number;
}

export interface PublishedTourDto {
  tour: TourDto;
  price: number | null;
  pinLocation: LocationDto | null;
  isInProgress: boolean;
  isPurchased: boolean;
}

export interface PurchasedTourDto {
  tour: TourDto;
  pinLocation: LocationDto;
  isInProgress: boolean;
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
}

export interface StartTourDto {
  tourId: string;
  latitude: number;
  longitude: number;
}

export interface ActiveKeyPointDto {
  id: string;
  name: string;
  latitude: number;
  longitude: number;
}

export interface ActiveTourDto {
  executionId: string;
  tourId: string;
  tourName: string;
  keyPoints: ActiveKeyPointDto[];
  nextKeyPointId: string;
  reachedKeyPointCount: number;
  reachedKeyPoints: ReachedKeyPointDto[];
}

export interface ReachedKeyPointDto {
  id: string;
  name: string;
  secret: string | null;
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
}

export type NarrationSource = 'Recorded' | 'Uploaded' | 'Generated';

export interface NarrationTakeDto {
  id: string;
  source: NarrationSource;
  audioFileName: string;
  durationInSeconds: number;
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

export type NarrationStatus = 'NoStory' | 'Unreached' | 'NotListened' | 'Listened';

export interface RecordListeningDto {
  keyPointId: string;
  listenedSeconds: number;
}

export interface PlayableNarrationDto {
  audioFileName: string;
  durationInSeconds: number;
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
