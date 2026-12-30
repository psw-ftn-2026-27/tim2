import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { PageResult } from '../../../../shared/api/page-result';
import {
  ClubBadgeDto,
  OwnedClubDto,
  PublishedPeakConquestSummaryDto,
} from '../../api/games-api-types';
import { ClubBadgeImage } from '../club-badge-image/club-badge-image';

const pageSize = 20;

@Component({
  imports: [ClubBadgeImage, FormField, LoginRequired, RouterLink],
  selector: 'app-published-peak-conquest-list',
  styleUrl: './published-peak-conquest-list.scss',
  templateUrl: './published-peak-conquest-list.html',
})
export class PublishedPeakConquestList {
  protected readonly auth = inject(Auth);
  protected readonly page = signal(1);

  protected readonly ownedClubs = httpResource<OwnedClubDto[]>(
    () => '/api/games/peak-conquest-registrations/clubs',
  );

  // An empty club ID means the first club, so that club is chosen as soon as the clubs load.
  private readonly choice = signal({ clubId: '', onlyAvailable: false, order: 'Name' });
  protected readonly choiceForm = form(this.choice);

  // Null for a user without a club, and also when the clubs could not be loaded.
  protected readonly club = computed<OwnedClubDto | null>(() => {
    const clubs = this.ownedClubs.hasValue() ? this.ownedClubs.value() : [];
    return clubs.find((club) => club.id === this.choice().clubId) ?? clubs[0] ?? null;
  });

  // Waits for the clubs, so the table is not loaded first without the status and then again with it.
  protected readonly conquests = httpResource<PageResult<PublishedPeakConquestSummaryDto>>(() => {
    if (this.ownedClubs.isLoading()) {
      return undefined;
    }
    const { onlyAvailable, order } = this.choice();
    const club = this.club();
    const clubParams = club === null ? '' : `&clubId=${club.id}&onlyAvailable=${onlyAvailable}`;
    return `/api/games/published-peak-conquests?page=${this.page()}&pageSize=${pageSize}&order=${order}${clubParams}`;
  });

  protected readonly badges = httpResource<ClubBadgeDto[]>(() => {
    const club = this.club();
    return club === null
      ? undefined
      : `/api/games/published-peak-conquests/clubs/${club.id}/badges`;
  });

  // The paging buttons stay on screen when loading fails, and value() throws in that state.
  protected readonly hasNextPage = computed(
    () => this.conquests.hasValue() && this.page() * pageSize < this.conquests.value().totalCount,
  );

  // The server gives the same answer for a missing club and for one the user does not own.
  protected isNotFound(error: Error | undefined): boolean {
    return error instanceof HttpErrorResponse && error.status === 404;
  }

  protected statusText(conquest: PublishedPeakConquestSummaryDto): string {
    const missing = conquest.missingBadges;
    if (missing === null) {
      return conquest.clubState ?? '';
    }
    const noun = missing.count === 1 ? 'badge' : 'badges';
    return `Needs ${missing.count} more ${missing.difficulty.toLowerCase()} ${noun}`;
  }

  protected formatDate(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  protected backToFirstPage(): void {
    this.page.set(1);
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
