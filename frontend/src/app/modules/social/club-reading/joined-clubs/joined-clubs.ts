import { httpResource } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { PageResult } from '../../../../shared/api/page-result';
import { ClubDto } from '../../api/social-api-types';
import { ClubCard } from '../club-card/club-card';
import { ClubsHeader } from '../clubs-header/clubs-header';

@Component({
  imports: [ClubCard, ClubsHeader, LoginRequired],
  selector: 'app-joined-clubs',
  styleUrl: './joined-clubs.scss',
  templateUrl: './joined-clubs.html',
})
export class JoinedClubs {
  protected readonly auth = inject(Auth);

  protected readonly clubs = httpResource<PageResult<ClubDto>>(
    () => '/api/social/clubs/joined?page=1&pageSize=20',
  );
}
