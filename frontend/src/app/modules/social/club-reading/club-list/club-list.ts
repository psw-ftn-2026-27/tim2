import { httpResource } from '@angular/common/http';
import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PageResult } from '../../../../shared/api/page-result';
import { ClubDto } from '../../api/social-api-types';
import { ClubCard } from '../club-card/club-card';

type ClubTab = 'all' | 'joined';

@Component({
  imports: [ClubCard, RouterLink],
  selector: 'app-club-list',
  styleUrl: './club-list.scss',
  templateUrl: './club-list.html',
})
export class ClubList {
  protected readonly activeTab = signal<ClubTab>('all');

  protected readonly clubs = httpResource<PageResult<ClubDto>>(() =>
    this.activeTab() === 'all'
      ? '/api/social/clubs?page=1&pageSize=20'
      : '/api/social/clubs/joined?page=1&pageSize=20',
  );

  protected selectTab(tab: ClubTab): void {
    this.activeTab.set(tab);
  }
}
