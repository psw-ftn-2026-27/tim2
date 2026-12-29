import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

export type ClubsTab = 'all' | 'joined' | 'mine';

@Component({
  imports: [RouterLink],
  selector: 'app-clubs-header',
  styleUrl: './clubs-header.scss',
  templateUrl: './clubs-header.html',
})
export class ClubsHeader {
  readonly active = input.required<ClubsTab>();
  readonly loggedIn = input.required<boolean>();
}
