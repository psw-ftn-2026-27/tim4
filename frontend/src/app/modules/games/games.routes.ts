import { Routes } from '@angular/router';
import { CreateDistrict } from './district-authoring/create-district/create-district';
import { DistrictMap } from './district-browsing/district-map/district-map';
import { DuelPlay } from './duel-playing/duel-play/duel-play';
import { RivalList } from './duel-rivalry/rival-list/rival-list';
import { RivalryScore } from './duel-rivalry/rivalry-score/rivalry-score';
import { MyProgress } from './goals/my-progress/my-progress';
import { LocationChallengeCreate } from './location-challenges/location-challenge-create/location-challenge-create';
import { LocationChallengeDetails } from './location-challenges/location-challenge-details/location-challenge-details';
import { LocationChallengeList } from './location-challenges/location-challenge-list/location-challenge-list';
import { LocationChallengePlay } from './location-challenges/location-challenge-play/location-challenge-play';
import { ChallengeList } from './quiz-authoring/challenge-list/challenge-list';
import { CreateQuiz } from './quiz-authoring/create-quiz/create-quiz';
import { QuizDetail } from './quiz-authoring/quiz-detail/quiz-detail';
import { QuizMap } from './quiz-solving/quiz-map/quiz-map';
import { QuizSolve } from './quiz-solving/quiz-solve/quiz-solve';
import { SocialChallengeList } from './social-challenge-preparation/social-challenge-list/social-challenge-list';
import { SocialChallengeEditor } from './social-challenge-preparation/social-challenge-editor/social-challenge-editor';
import { CreateTreasureHunt } from './treasure-hunt-authoring/create-treasure-hunt/create-treasure-hunt';
import { TreasureHuntDetails } from './treasure-hunt-authoring/treasure-hunt-details/treasure-hunt-details';
import { TreasureHuntList } from './treasure-hunt-authoring/treasure-hunt-list/treasure-hunt-list';
import { PublishedTreasureHunts } from './treasure-hunt-playing/published-treasure-hunts/published-treasure-hunts';
import { TreasureHuntPlay } from './treasure-hunt-playing/treasure-hunt-play/treasure-hunt-play';
import { requireRole } from '../../core/auth/require-role';

export const gamesRoutes: Routes = [
  { path: 'districts', component: DistrictMap, canActivate: [requireRole('explorer')] },
  { path: 'admin/districts', component: CreateDistrict, canActivate: [requireRole('administrator')] },
  { path: 'progress', component: MyProgress, canActivate: [requireRole('explorer')] },
  { path: '', component: QuizMap, canActivate: [requireRole('explorer')] },
  { path: 'admin', component: ChallengeList, canActivate: [requireRole('administrator')] },
  // The old address of the challenges map, kept so saved links still work.
  { path: 'map', redirectTo: '', pathMatch: 'full' },
  { path: 'quizzes/create', component: CreateQuiz, canActivate: [requireRole('administrator')] },
  { path: 'quizzes/:id/solve', component: QuizSolve, canActivate: [requireRole('explorer')] },
  { path: 'quizzes/:quizId/map', component: QuizMap, canActivate: [requireRole('explorer')] },
  { path: 'quizzes/:id', component: QuizDetail, canActivate: [requireRole('administrator')] },
  {
    path: 'admin/social',
    component: SocialChallengeList,
    canActivate: [requireRole('administrator')],
  },
  {
    path: 'social-challenges/create',
    component: SocialChallengeEditor,
    canActivate: [requireRole('administrator')],
  },
  {
    path: 'social-challenges/:id/edit',
    component: SocialChallengeEditor,
    canActivate: [requireRole('administrator')],
  },
  {
    path: 'social-challenges/:socialChallengeId',
    component: QuizMap,
    canActivate: [requireRole('explorer')],
  },
  {
    path: 'admin/location',
    component: LocationChallengeList,
    canActivate: [requireRole('administrator')],
  },
  {
    path: 'location-challenges/create',
    component: LocationChallengeCreate,
    canActivate: [requireRole('administrator')],
  },
  {
    path: 'location-challenges/:id/play',
    component: LocationChallengePlay,
    canActivate: [requireRole('explorer')],
  },
  {
    path: 'location-challenges/:id',
    component: LocationChallengeDetails,
    canActivate: [requireRole('administrator')],
  },
  {
    path: 'admin/treasure-hunts',
    component: TreasureHuntList,
    canActivate: [requireRole('administrator')],
  },
  {
    path: 'admin/treasure-hunts/create',
    component: CreateTreasureHunt,
    canActivate: [requireRole('administrator')],
  },
  {
    path: 'admin/treasure-hunts/:id',
    component: TreasureHuntDetails,
    canActivate: [requireRole('administrator')],
  },
  {
    path: 'treasure-hunts',
    component: PublishedTreasureHunts,
    canActivate: [requireRole('explorer')],
  },
  {
    path: 'treasure-hunts/:id',
    component: TreasureHuntPlay,
    canActivate: [requireRole('explorer')],
  },
  { path: 'duels/:id', component: DuelPlay, canActivate: [requireRole('explorer')] },
  { path: 'rivals', component: RivalList, canActivate: [requireRole('explorer')] },
  {
    path: 'rivals/:opponentId',
    component: RivalryScore,
    canActivate: [requireRole('explorer')],
  },
];
