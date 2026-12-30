import { Routes } from '@angular/router';
import { requireRole } from './auth/require-role';
import { ImpactSearch } from './code-map/impact-search/impact-search';
import { MethodImpact } from './code-map/method-impact/method-impact';
import { ModuleMap } from './code-map/module-map/module-map';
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
  // How the modules depend on each other (CodeMap); it shows the structure of the code, so its
  // endpoints are administrator-only.
  { path: 'code-map', component: ModuleMap, canActivate: [requireRole('administrator')] },
  { path: 'code-map/impact', component: ImpactSearch, canActivate: [requireRole('administrator')] },
  {
    path: 'code-map/impact/details',
    component: MethodImpact,
    canActivate: [requireRole('administrator')],
  },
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
