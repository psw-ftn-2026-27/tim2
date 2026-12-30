import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../core/auth/auth';
import { LoginRequired } from '../../../core/auth/login-required/login-required';

@Component({
  imports: [LoginRequired, RouterLink],
  selector: 'app-games-home',
  template: `
    <div class="stack">
      <h1>Games</h1>

      @if (isExplorer()) {
        <p><a routerLink="/games/play">Play</a></p>
        <p><a routerLink="/games/play/peak-conquests">Peak conquests</a></p>
        <p><a routerLink="/games/xp-history">XP history</a></p>
        <p><a routerLink="/games/goals">Goals</a></p>
        <p><a routerLink="/games/badges">Badges</a></p>
      }

      @if (isAdministrator()) {
        <p><a routerLink="/games/challenges">Challenges</a></p>
        <p><a routerLink="/games/treasure-hunts">Treasure hunts</a></p>
        <p><a routerLink="/games/peak-conquests">Peak conquests</a></p>
        <p><a routerLink="/games/traitor-statistics">Traitor statistics</a></p>
      }

      @if (!auth.isLoggedIn()) {
        <app-login-required />
      }
    </div>
  `,
})
export class GamesHome {
  protected readonly auth = inject(Auth);

  protected readonly isAdministrator = computed(
    () => this.auth.user()?.roles.includes('administrator') ?? false,
  );

  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );
}
