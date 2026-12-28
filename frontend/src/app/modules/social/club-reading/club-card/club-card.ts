import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ClubDto } from '../../api/social-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-club-card',
  styleUrl: './club-card.scss',
  templateUrl: './club-card.html',
})
export class ClubCard {
  readonly club = input.required<ClubDto>();

  // Only the page with the user's own clubs turns this on.
  readonly editable = input(false);
  readonly confirmingDelete = input(false);
  readonly pending = input(false);

  readonly edit = output<void>();
  readonly startDelete = output<void>();
  readonly confirmDelete = output<void>();
  readonly cancelDelete = output<void>();
}
