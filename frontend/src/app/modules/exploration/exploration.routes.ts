import { Routes } from '@angular/router';
import { ChallengeAnalytics } from './tour-authoring/challenge-analytics/challenge-analytics';
import { CreateTour } from './tour-authoring/create-tour/create-tour';
import { DetailMarking } from './tour-authoring/detail-marking/detail-marking';
import { KeyPointAlternatives } from './tour-authoring/key-point-alternatives/key-point-alternatives';
import { ListeningAnalytics } from './tour-authoring/listening-analytics/listening-analytics';
import { MyTours } from './tour-authoring/my-tours/my-tours';
import { NarrationCompare } from './tour-authoring/narration-compare/narration-compare';
import { NarrationStudio } from './tour-authoring/narration-studio/narration-studio';
import { NarrationTakes } from './tour-authoring/narration-takes/narration-takes';
import { NarrationTrim } from './tour-authoring/narration-trim/narration-trim';
import { SearchAnalytics } from './tour-authoring/search-analytics/search-analytics';
import { TourAvailability } from './tour-authoring/tour-availability/tour-availability';
import { TourEditor } from './tour-authoring/tour-editor/tour-editor';
import { TourKeyPoints } from './tour-authoring/tour-key-points/tour-key-points';
import { TourPublish } from './tour-authoring/tour-publish/tour-publish';
import { TourTimes } from './tour-authoring/tour-times/tour-times';
import { TourDetails } from './tour-browsing/tour-details/tour-details';
import { TourList } from './tour-browsing/tour-list/tour-list';
import { ActiveTour } from './tour-executions/active-tour/active-tour';
import { JourneyReview } from './tour-executions/journey-review/journey-review';
import { MyDetails } from './tour-executions/my-details/my-details';
import { MyJourneys } from './tour-executions/my-journeys/my-journeys';
import { TourPlan } from './tour-planning/tour-plan/tour-plan';
import { Preferences } from './tour-preferences/preferences/preferences';
import { requireRole } from '../../core/auth/require-role';

export const explorationRoutes: Routes = [
  { path: '', component: TourList, canActivate: [requireRole()] },
  { path: 'mine', component: MyTours, canActivate: [requireRole('explorer')] },
  { path: 'mine/:id', component: TourEditor, canActivate: [requireRole('explorer')] },
  { path: 'mine/:id/key-points', component: TourKeyPoints, canActivate: [requireRole('explorer')] },
  {
    path: 'mine/:id/key-points/:keyPointId/details',
    component: DetailMarking,
    canActivate: [requireRole('explorer')],
  },
  {
    path: 'mine/:id/key-points/:keyPointId/narration',
    component: NarrationTakes,
    canActivate: [requireRole('explorer')],
  },
  {
    path: 'mine/:id/key-points/:keyPointId/narration/studio',
    component: NarrationStudio,
    canActivate: [requireRole('explorer')],
  },
  {
    path: 'mine/:id/key-points/:keyPointId/narration/compare',
    component: NarrationCompare,
    canActivate: [requireRole('explorer')],
  },
  {
    path: 'mine/:id/key-points/:keyPointId/narration/takes/:takeId/trim',
    component: NarrationTrim,
    canActivate: [requireRole('explorer')],
  },
  {
    path: 'mine/:id/key-points/:keyPointId/alternatives',
    component: KeyPointAlternatives,
    canActivate: [requireRole('explorer')],
  },
  {
    path: 'mine/:id/listening',
    component: ListeningAnalytics,
    canActivate: [requireRole('explorer')],
  },
  { path: 'mine/:id/times', component: TourTimes, canActivate: [requireRole('explorer')] },
  {
    path: 'mine/:id/availability',
    component: TourAvailability,
    canActivate: [requireRole('explorer')],
  },
  { path: 'mine/:id/publish', component: TourPublish, canActivate: [requireRole('explorer')] },
  {
    path: 'mine/:id/analytics',
    component: ChallengeAnalytics,
    canActivate: [requireRole('explorer')],
  },
  { path: 'create', component: CreateTour, canActivate: [requireRole('explorer')] },
  {
    path: 'search-analytics',
    component: SearchAnalytics,
    canActivate: [requireRole('explorer')],
  },
  { path: 'preferences', component: Preferences, canActivate: [requireRole('explorer')] },
  { path: 'journeys', component: MyJourneys, canActivate: [requireRole('explorer')] },
  {
    path: 'journeys/:executionId',
    component: JourneyReview,
    canActivate: [requireRole('explorer')],
  },
  { path: 'my-details', component: MyDetails, canActivate: [requireRole('explorer')] },
  { path: 'active', component: ActiveTour, canActivate: [requireRole('explorer')] },
  { path: 'tours/:id', component: TourDetails, canActivate: [requireRole()] },
  { path: 'tours/:id/plan', component: TourPlan, canActivate: [requireRole('explorer')] },
];
