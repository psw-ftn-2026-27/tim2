import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { TreasureHuntSummaryDto } from '../../api/games-api-types';
import { TreasureHuntManagement } from '../treasure-hunt-management';

const pageSize = 20;

@Component({
  imports: [RouterLink],
  selector: 'app-treasure-hunt-list',
  styleUrl: './treasure-hunt-list.scss',
  templateUrl: './treasure-hunt-list.html',
})
export class TreasureHuntList {
  private readonly management = inject(TreasureHuntManagement);

  protected readonly page = signal(1);

  protected readonly hunts = httpResource<PageResult<TreasureHuntSummaryDto>>(
    () => `/api/games/treasure-hunts?page=${this.page()}&pageSize=${pageSize}`,
  );

  protected readonly hasNextPage = computed(
    () => this.page() * pageSize < (this.hunts.value()?.totalCount ?? 0),
  );

  protected readonly confirmingId = signal<string | null>(null);
  protected readonly confirmingAction = signal<'delete' | 'publish' | 'retire' | 'archive'>('delete');
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected askToConfirm(huntId: string, action: 'delete' | 'publish' | 'retire' | 'archive'): void {
    this.error.set(null);
    this.confirmingAction.set(action);
    this.confirmingId.set(huntId);
  }

  protected cancelConfirm(): void {
    this.confirmingId.set(null);
  }

  // The list reloads after a rejection too, so the row shows the current status and buttons
  // next to the server message.
  protected async confirm(huntId: string): Promise<void> {
    const action = this.confirmingAction();
    this.pending.set(true);
    this.error.set(null);
    try {
      if (action === 'delete') {
        await this.management.delete(huntId);
      } else if (action === 'publish') {
        await this.management.publish(huntId);
      } else if (action === 'retire') {
        await this.management.retire(huntId);
      } else {
        await this.management.archive(huntId);
      }
    } catch (failure) {
      this.error.set(serverMessage(failure, `Could not ${action} the treasure hunt.`));
    } finally {
      this.hunts.reload();
      this.confirmingId.set(null);
      this.pending.set(false);
    }
  }

  protected previousPage(): void {
    this.page.update((page) => page - 1);
  }

  protected nextPage(): void {
    this.page.update((page) => page + 1);
  }
}
