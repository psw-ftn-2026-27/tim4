import { Routes } from '@angular/router';
import { requireRole } from './auth/require-role';
import { Home } from './home/home';
import { Login } from './auth/login/login';
import { Register } from './auth/register/register';
import { JobList } from './jobs/job-list/job-list';
import { NotFound } from './not-found/not-found';
import { NotificationList } from './notifications/notification-list/notification-list';
import { Settings } from './notifications/settings/settings';

export const routes: Routes = [
  { path: '', component: Home },
  { path: 'login', component: Login },
  { path: 'register', component: Register },
  {
    path: 'exploration',
    loadChildren: () =>
      import('../modules/exploration/exploration.routes').then((m) => m.explorationRoutes),
  },
  {
    path: 'games',
    loadChildren: () => import('../modules/games/games.routes').then((m) => m.gamesRoutes),
  },
  {
    path: 'social',
    loadChildren: () => import('../modules/social/social.routes').then((m) => m.socialRoutes),
  },
  {
    path: 'payment',
    loadChildren: () => import('../modules/payment/payment.routes').then((m) => m.paymentRoutes),
  },
  // The jobs of every module; its endpoints are administrator-only.
  { path: 'jobs', component: JobList, canActivate: [requireRole('administrator')] },
  // The signed-in user's notifications from every module; open to every role.
  { path: 'notifications', component: NotificationList, canActivate: [requireRole()] },
  // The signed-in user's own notification settings; open to every role.
  { path: 'notifications/settings', component: Settings, canActivate: [requireRole()] },
  {
    path: 'design-preview',
    loadChildren: () =>
      import('./design-preview/design-preview.routes').then((m) => m.designPreviewRoutes),
  },
  { path: 'nema-pristupa', component: NotFound, data: { kind: 'forbidden' } },
  // Last: any address no route above matched.
  { path: '**', component: NotFound },
];
