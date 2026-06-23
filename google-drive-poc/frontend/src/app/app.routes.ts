import { Routes } from '@angular/router';
import { authGuard } from './guards/auth-guard';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  {
    path: 'login',
    loadComponent: () => import('./pages/login/login').then((m) => m.Login)
  },
  {
    path: 'connect',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/connect/connect').then((m) => m.Connect)
  },
  {
    path: 'connected',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/connected/connected').then((m) => m.Connected)
  },
  { path: '**', redirectTo: 'login' }
];
