import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  {
    path: 'dashboard',
    loadComponent: () => import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
  },
  {
    path: 'recommendations',
    loadComponent: () =>
      import('./features/recommendations/recommendations.component').then((m) => m.RecommendationsComponent),
  },
  {
    path: 'budgets',
    loadComponent: () => import('./features/budgets/budgets.component').then((m) => m.BudgetsComponent),
  },
  {
    path: 'import',
    loadComponent: () => import('./features/import/import.component').then((m) => m.ImportComponent),
  },
  { path: '**', redirectTo: 'dashboard' },
];
