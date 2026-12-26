import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { ToastContainerComponent } from './shared/toast-container.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive, ToastContainerComponent],
  template: `
    <app-toast-container />
    <div class="shell">
      <header class="topbar">
        <div class="brand">
          <span class="logo">FinOpsCore</span>
          <span class="subtitle">Multi-Cloud Cost Governance Engine</span>
        </div>
        <nav class="nav">
          <a routerLink="/dashboard" routerLinkActive="active">Dashboard</a>
          <a routerLink="/recommendations" routerLinkActive="active">Recommendations</a>
          <a routerLink="/budgets" routerLinkActive="active">Budgets & Alerts</a>
          <a routerLink="/commitments" routerLinkActive="active">Commitments</a>
          <a routerLink="/line-items" routerLinkActive="active">Cost Explorer</a>
          <a routerLink="/import" routerLinkActive="active">FOCUS Import</a>
        </nav>
      </header>
      <main class="content">
        <router-outlet />
      </main>
    </div>
  `,
  styles: [`
    .shell { min-height: 100vh; display: flex; flex-direction: column; }
    .topbar {
      display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between;
      gap: 1rem; padding: 1rem 2rem; background: var(--surface); border-bottom: 1px solid var(--border);
    }
    .brand { display: flex; align-items: baseline; gap: 0.75rem; }
    .logo { font-size: 1.25rem; font-weight: 700; color: var(--accent); letter-spacing: -0.02em; }
    .subtitle { font-size: 0.85rem; color: var(--muted); }
    .nav { display: flex; gap: 0.5rem; flex-wrap: wrap; }
    .nav a {
      color: var(--muted); text-decoration: none; padding: 0.45rem 0.85rem;
      border-radius: 8px; font-weight: 500; font-size: 0.9rem;
    }
    .nav a.active, .nav a:hover { background: var(--surface-alt); color: var(--text); }
    .content { padding: 1.5rem 2rem; max-width: 1320px; width: 100%; margin: 0 auto; }
  `],
})
export class AppComponent {}
