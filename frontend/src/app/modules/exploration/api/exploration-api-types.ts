export type TourDifficulty = 'Easy' | 'Moderate' | 'Hard';

export type TourStatus = 'Draft' | 'Published' | 'Archived';

export type TransportMode = 'Walking' | 'Bicycle' | 'Car';

export interface TransportTimeDto {
  transport: TransportMode;
  minutes: number;
}

export interface RecommendedGroupSizeDto {
  min: number;
  max: number;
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
  transportTimes: TransportTimeDto[];
  recommendedGroupSize: RecommendedGroupSizeDto | null;
  price: number;
  archivedAt: string | null;
  lengthKm: number | null;
  discountPercent: number | null;
  discountedPrice: number | null;
}

export interface AuthoredTourDto {
  id: string;
  authorId: string;
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  status: TourStatus;
  publishedAt: string | null;
  transportTimes: TransportTimeDto[];
  recommendedGroupSize: RecommendedGroupSizeDto | null;
  price: number;
  archivedAt: string | null;
  lengthKm: number | null;
  totalSessions: number | null;
  completionRate: number | null;
  averageRating: number | null;
}

export type SortDirection = 'None' | 'Ascending' | 'Descending';

export interface TourSearchDto {
  name: string | null;
  difficulties: TourDifficulty[] | null;
  tags: string[] | null;
  transportModes: TransportMode[] | null;
  minPrice: number | null;
  maxPrice: number | null;
  minLengthKm: number | null;
  maxLengthKm: number | null;
  difficultySort: SortDirection;
  priceSort: SortDirection;
}

export interface TourLocationSearchDto {
  latitude: number;
  longitude: number;
  radiusKm: number;
  name: string | null;
  difficulties: TourDifficulty[] | null;
  tags: string[] | null;
  transportModes: TransportMode[] | null;
  minPrice: number | null;
  maxPrice: number | null;
  minLengthKm: number | null;
  maxLengthKm: number | null;
}

export interface LocationSearchRecordDto {
  latitude: number;
  longitude: number;
  radiusKm: number;
  name: string | null;
  difficulties: TourDifficulty[] | null;
  tags: string[] | null;
  transportModes: TransportMode[] | null;
  minPrice: number | null;
  maxPrice: number | null;
  minLengthKm: number | null;
  maxLengthKm: number | null;
  resultCount: number;
}

export interface LocatedTourDto {
  id: string;
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  price: number;
  markerLatitude: number;
  markerLongitude: number;
  lengthKm: number | null;
  discountPercent: number | null;
  discountedPrice: number | null;
}

export interface CreateTourDto {
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  recommendedGroupSize: RecommendedGroupSizeDto | null;
  price: number;
  sourceSurveyId: string | null;
  sourceZone: SourceZoneDto | null;
}

export interface SourceZoneDto {
  row: number;
  column: number;
}

export interface TourPriceDto {
  price: number;
}

export interface TourPreferenceDto {
  difficulties: TourDifficulty[];
  transportModes: TransportMode[];
  tags: string[];
  applicableInSearch: boolean;
}

export interface KeyPointDto {
  id: string;
  order: number;
  name: string;
  description: string;
  imageUrl: string;
  latitude: number;
  longitude: number;
  secret: string | null;
  isVisibleBeforePurchase: boolean;
}

export interface TourKeyPointsDto {
  name: string;
  status: TourStatus;
  keyPoints: KeyPointDto[];
  lengthKm: number | null;
  sourceZone: TourSourceZoneDto | null;
}

export interface TourSourceZoneDto {
  row: number;
  column: number;
  southLatitude: number;
  northLatitude: number;
  westLongitude: number;
  eastLongitude: number;
}

export interface KeyPointDataDto {
  name: string;
  description: string;
  imageUrl: string;
  latitude: number;
  longitude: number;
  secret: string | null;
  isVisibleBeforePurchase: boolean;
}

export type KeyPointMoveDirection = 'Up' | 'Down';

export interface MoveKeyPointDto {
  direction: KeyPointMoveDirection;
}

export interface TourLengthDto {
  lengthKm: number;
}

export interface TourDetailsKeyPointDto {
  order: number;
  name: string;
  description: string;
  imageUrl: string;
  latitude: number;
  longitude: number;
}

export interface TourDetailsDto {
  id: string;
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  price: number;
  lengthKm: number | null;
  recommendedGroupSize: RecommendedGroupSizeDto | null;
  transportTimes: TransportTimeDto[];
  keyPoints: TourDetailsKeyPointDto[];
  isPurchased: boolean;
  isOwnTour: boolean;
  discountPercent: number | null;
  discountedPrice: number | null;
  resumableSessionId: string | null;
}

export type TourSessionStatus = 'Active' | 'Completed' | 'Abandoned';

export interface TourProgressKeyPointDto {
  name: string;
  latitude: number;
  longitude: number;
}

export interface CompletedKeyPointDto {
  name: string;
  secret: string | null;
}

export interface TourProgressDto {
  tourName: string;
  status: TourSessionStatus;
  nextKeyPoint: TourProgressKeyPointDto | null;
  completedKeyPoints: CompletedKeyPointDto[];
}

export interface TourStatisticsKeyPointDto {
  id: string;
  order: number;
  name: string;
  latitude: number;
  longitude: number;
  arrivalCount: number;
  arrivalPercentage: number | null;
  averageSecondsFromPreviousKeyPoint: number | null;
  isMostCommonAbandonmentPoint: boolean;
}

export interface TourStatisticsMonthlyRatingDto {
  year: number;
  month: number;
  averageRating: number | null;
}

export interface TourStatisticsDto {
  tourName: string;
  startedCount: number;
  completedCount: number;
  abandonedCount: number;
  activeCount: number;
  averageCompletionSeconds: number | null;
  abandonedBeforeFirstKeyPointCount: number;
  keyPoints: TourStatisticsKeyPointDto[];
  averageRating: number | null;
  monthlyRatings: TourStatisticsMonthlyRatingDto[];
}

export interface TourSessionSummaryDto {
  id: string;
  tourName: string;
  status: TourSessionStatus;
  startedAt: string;
  durationSeconds: number;
  completedPercentage: number;
}

export interface TourSessionStatisticsDto {
  completedCount: number;
  abandonedCount: number;
  completionPercentage: number;
  traveledKilometers: number;
  averageCompletionSeconds: number | null;
  favoriteTags: string[];
}

export type TourSessionKeyPointState = 'Reached' | 'Missed' | 'NotReached';

export interface TourSessionKeyPointDto {
  id: string;
  name: string;
  latitude: number;
  longitude: number;
  state: TourSessionKeyPointState;
  reachedAt: string | null;
}

export interface RecordedPositionDto {
  latitude: number;
  longitude: number;
  recordedAt: string;
}

export interface TourSessionDetailsDto {
  id: string;
  tourId: string;
  tourName: string;
  status: TourSessionStatus;
  startedAt: string;
  durationSeconds: number;
  completedPercentage: number;
  traveledMeters: number;
  keyPoints: TourSessionKeyPointDto[];
  recordedPositions: RecordedPositionDto[];
  canResume: boolean;
}

export type SurveyStatus = 'Draft' | 'Published' | 'Closed';

export interface SurveyDto {
  id: string;
  name: string;
  description: string;
  status: SurveyStatus;
}

export interface CreateSurveyDto {
  name: string;
  description: string;
}

export interface PublishedSurveyDto {
  id: string;
  name: string;
  description: string;
  isAnswered: boolean;
}

export interface SurveyAnswerDto {
  difficulties: TourDifficulty[];
  tags: string[];
  latitude: number;
  longitude: number;
  transport: TransportMode | null;
}

export interface DifficultyVoteDto {
  difficulty: TourDifficulty;
  voteCount: number;
}

export interface TagVoteDto {
  tag: string;
  voteCount: number;
}

export interface TransportCountDto {
  transport: TransportMode;
  answerCount: number;
}

export interface MostWantedAreaDto {
  latitude: number;
  longitude: number;
  radiusInMeters: number;
  answerCount: number;
}

export interface SurveyResultsDto {
  name: string;
  answerCount: number;
  difficultyVotes: DifficultyVoteDto[];
  tagVotes: TagVoteDto[];
  transportCounts: TransportCountDto[];
  withoutTransportCount: number;
  mostWantedArea: MostWantedAreaDto | null;
  answers: SurveyAnswerDto[];
  tourSuggestion: TourSuggestionDto | null;
}

export interface TourSuggestionDto {
  difficulty: TourDifficulty;
  tiedDifficulties: TourDifficulty[];
  tags: string[];
  area: MostWantedAreaDto;
}

export interface TourReviewDataDto {
  rating: number;
  comment: string;
  imageUrls: string[];
}

export interface TourReviewDto {
  id: string;
  rating: number;
  comment: string;
  imageUrls: string[];
  createdAt: string;
  lastModifiedAt: string | null;
  completionPercentage: number;
  reviewNumber: number;
}

export type TourReviewSortField = 'CreatedAt' | 'Rating';

export interface TourReviewSortDto {
  sortBy: TourReviewSortField;
  direction: SortDirection;
}

export interface TourRatingCountDto {
  rating: number;
  count: number;
}

export interface TourReviewStatisticsDto {
  averageRating: number | null;
  totalCount: number;
  ratingCounts: TourRatingCountDto[];
}

export interface DifficultyCountDto {
  difficulty: TourDifficulty;
  searchCount: number;
}

export interface TagCountDto {
  tag: string;
  searchCount: number;
}

export interface PriceRangeCountDto {
  minPrice: number | null;
  maxPrice: number | null;
  searchCount: number;
}

export interface SearchZoneDto {
  row: number;
  column: number;
  southLatitude: number;
  northLatitude: number;
  westLongitude: number;
  eastLongitude: number;
  searchCount: number;
  averageResultCount: number;
  isHighlighted: boolean;
  isCovered: boolean;
}

export interface LocationSearchAnalyticsDto {
  searchCount: number;
  averageResultCount: number | null;
  mostCommonDifficulties: DifficultyCountDto[];
  mostCommonTags: TagCountDto[];
  mostCommonPriceRanges: PriceRangeCountDto[];
  zones: SearchZoneDto[];
}

export interface WeeklySearchCountDto {
  weekStart: string;
  searchCount: number;
}

export interface ZoneDetailsDto {
  searchCount: number;
  mostCommonDifficulties: DifficultyCountDto[];
  mostCommonTags: TagCountDto[];
  weeks: WeeklySearchCountDto[];
  coverage: ZoneCoverageDto | null;
}

export interface ZoneCoverageDto {
  firstPublishedAt: string;
  searchCountBeforePublication: number;
  searchCountAfterPublication: number;
}

export interface PreferredRegionDto {
  id: string;
  name: string;
  latitude: number;
  longitude: number;
  radiusKm: number;
}

export interface PreferredRegionDataDto {
  name: string;
  latitude: number;
  longitude: number;
  radiusKm: number;
}

export interface TourInRegionDto {
  id: string;
  name: string;
  firstKeyPointLatitude: number | null;
  firstKeyPointLongitude: number | null;
}

export type PreferenceCriterion = 'Difficulty' | 'Transport' | 'Tag';

export interface AverageTransportTimeDto {
  transport: TransportMode;
  minutes: number | null;
}

export interface NearestTourDto {
  id: string;
  name: string;
  distanceKm: number;
}

export interface RegionOfferDto {
  tourCount: number;
  lowestPrice: number | null;
  highestPrice: number | null;
  averageLengthKm: number | null;
  recentTourCount: number;
  matchingTourCount: number | null;
  missingCriteria: PreferenceCriterion[];
  averageTimes: AverageTransportTimeDto[];
  nearestTour: NearestTourDto | null;
}
