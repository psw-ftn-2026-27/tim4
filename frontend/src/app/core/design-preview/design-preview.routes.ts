import { Routes } from '@angular/router';
import { requireRole } from '../auth/require-role';
import { AdminChallenges } from './admin-challenges/admin-challenges';
import { AdminWallet } from './admin-wallet/admin-wallet';
import { AudioView } from './audio-view/audio-view';
import { JobsView } from './jobs-view/jobs-view';
import { MailView } from './mail-view/mail-view';
import { MapView } from './map-view/map-view';
import { Overview } from './overview/overview';
import { TourEditing } from './tour-editing/tour-editing';
import { TourPreferences } from './tour-preferences/tour-preferences';
import { TourSearch } from './tour-search/tour-search';
import { UserWallet } from './user-wallet/user-wallet';

// Design sketches with mock data. Not linked from the header; open /design-preview by hand.
export const designPreviewRoutes: Routes = [
  { path: '', component: Overview },
  { path: 'user-wallet', component: UserWallet },
  { path: 'admin-wallet', component: AdminWallet },
  { path: 'tour-search', component: TourSearch },
  { path: 'tour-editing', component: TourEditing },
  { path: 'tour-preferences', component: TourPreferences },
  { path: 'admin-challenges', component: AdminChallenges },
  { path: 'map', component: MapView },
  { path: 'audio', component: AudioView },
  // The probe page of scheduled jobs calls the server; its endpoints are administrator-only.
  { path: 'jobs', component: JobsView, canActivate: [requireRole('administrator')] },
  // The probe page of mail calls the server; its endpoint is administrator-only.
  { path: 'mail', component: MailView, canActivate: [requireRole('administrator')] },
  {
    path: 'prototype',
    loadChildren: () => import('./prototype/prototype.routes').then((m) => m.prototypeRoutes),
  },
];
