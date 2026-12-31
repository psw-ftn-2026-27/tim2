import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PreferenceCriterion, RegionOfferDto } from '../../api/exploration-api-types';

const criterionNames: Record<PreferenceCriterion, string> = {
  Difficulty: 'difficulty',
  Transport: 'transport',
  Tag: 'tags',
};

// The offer of all tours in one region; the page loads it apart from the paged tour list.
@Component({
  imports: [RouterLink],
  selector: 'app-region-offer',
  styleUrl: './region-offer.scss',
  templateUrl: './region-offer.html',
})
export class RegionOffer {
  readonly offer = input.required<RegionOfferDto>();

  protected readonly priceRange = computed(() => {
    const { lowestPrice, highestPrice } = this.offer();
    return lowestPrice === highestPrice
      ? `${lowestPrice} EC`
      : `${lowestPrice} to ${highestPrice} EC`;
  });

  // The server reports all three criteria as missing when the tourist has not set any preferences.
  protected readonly hasNoPreferences = computed(() => this.offer().missingCriteria.length === 3);

  protected readonly missingCriteria = computed(() =>
    this.offer()
      .missingCriteria.map((criterion) => criterionNames[criterion])
      .join(' and '),
  );

  protected readonly isTransportMissing = computed(() =>
    this.offer().missingCriteria.includes('Transport'),
  );
}
