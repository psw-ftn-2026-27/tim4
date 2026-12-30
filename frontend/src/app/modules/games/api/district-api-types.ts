import { PageResult } from '../../../shared/api/page-result';

export interface DistrictPointDto {
  latitude: number;
  longitude: number;
}

export interface DistrictChallengeOptionDto extends DistrictPointDto {
  id: string;
  name: string;
  kind: DistrictChallengeKind;
}

export type DistrictChallengeKind = 'quiz' | 'location' | 'social';

export interface DistrictContentDto {
  name: string;
  description: string;
  boundary: DistrictPointDto[];
  challengeIds: string[];
}

export type DistrictStatus = 'unowned' | 'owned' | 'other' | 'atRisk';

export interface DistrictMapItemDto {
  id: string;
  name: string;
  boundary: DistrictPointDto[];
  ownerId: string | null;
  ownerName: string | null;
  defenseDueAtUtc: string | null;
  status: DistrictStatus;
}

export interface DistrictMapDto {
  today: string;
  historyDays: number;
  myNickname: string | null;
  districts: DistrictMapItemDto[];
}

export interface SetDistrictNicknameDto {
  nickname: string;
}

export interface DistrictDetailsDto {
  id: string;
  name: string;
  description: string;
  ownerName: string | null;
  challenges: DistrictChallengeProgressDto[];
  statistics: DistrictStatisticsDto;
  overallRank: number | null;
  weeklyRank: number | null;
  ranking: PageResult<DistrictRankingDto>;
}

export interface DistrictChallengeProgressDto {
  id: string;
  name: string;
  kind: DistrictChallengeKind | null;
  solved: boolean;
}

export interface DistrictStatisticsDto {
  participants: number;
  leadingScore: number;
  tiedAtTop: number;
  behindLeader: number;
  rankChange: number | null;
  ownershipChanges: number;
}

export interface DistrictRankingDto {
  rank: number;
  name: string | null;
  score: number;
  reachedAtUtc: string;
  isCurrentPlayer: boolean;
}
