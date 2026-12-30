import { httpResource } from '@angular/common/http';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TraitorGameStatisticsDto } from '../../api/games-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-traitor-game-statistics',
  styleUrl: './traitor-game-statistics.scss',
  templateUrl: './traitor-game-statistics.html',
})
export class TraitorGameStatistics {
  protected readonly statistics = httpResource<TraitorGameStatisticsDto>(
    () => '/api/games/traitor-games/statistics',
  );

  // The server sends a fraction from 0 to 1, or null when there are no games to count.
  protected formatRate(rate: number | null): string {
    return rate === null ? 'No data' : `${Math.round(rate * 100)} %`;
  }

  // The server sends a plain number, or null when there are no finished games.
  protected formatCount(count: number | null): string {
    return count === null ? 'No data' : count.toFixed(1);
  }
}
