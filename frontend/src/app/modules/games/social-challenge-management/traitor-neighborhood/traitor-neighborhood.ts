import { Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TraitorNeighborhoodDto } from '../../api/games-api-types';

// The count of quizzes a Traitor game would use around the picked place, shown under the map of the
// create page and of the edit form. The pages load the neighborhood; this component only shows it.
@Component({
  imports: [RouterLink],
  selector: 'app-traitor-neighborhood',
  styleUrl: './traitor-neighborhood.scss',
  templateUrl: './traitor-neighborhood.html',
})
export class TraitorNeighborhood {
  // null while it loads or after loading failed.
  readonly neighborhood = input<TraitorNeighborhoodDto | null>(null);
  readonly failed = input(false);

  readonly refresh = output<void>();
}
