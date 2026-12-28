import { httpResource } from '@angular/common/http';
import { Component } from '@angular/core';
import { PageResult } from '../../../../shared/api/page-result';
import { ClubDto } from '../../api/social-api-types';
import { ClubCard } from '../club-card/club-card';
import { ClubsHeader } from '../clubs-header/clubs-header';

@Component({
  imports: [ClubCard, ClubsHeader],
  selector: 'app-joined-clubs',
  styleUrl: './joined-clubs.scss',
  templateUrl: './joined-clubs.html',
})
export class JoinedClubs {
  protected readonly clubs = httpResource<PageResult<ClubDto>>(
    () => '/api/social/clubs/joined?page=1&pageSize=20',
  );
}
