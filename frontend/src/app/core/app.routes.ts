import { Routes } from '@angular/router';
import { Home } from './home/home';
import { Login } from './auth/login/login';
import { Register } from './auth/register/register';

export const routes: Routes = [
  { path: '', component: Home },
  { path: 'login', component: Login },
  { path: 'register', component: Register },
  {
    path: 'map-demo',
    loadChildren: () => import('./map-demo/map-demo.routes').then((m) => m.mapDemoRoutes),
  },
  {
    path: 'my-position',
    loadChildren: () =>
      import('./my-position/my-position.routes').then((m) => m.myPositionRoutes),
  },
  {
    path: 'notifications',
    loadChildren: () =>
      import('./notifications/notifications.routes').then((m) => m.notificationsRoutes),
  },
  {
    path: 'chat',
    loadChildren: () => import('../modules/chat/chat.routes').then((m) => m.chatRoutes),
  },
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
];
