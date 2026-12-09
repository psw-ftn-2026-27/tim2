import { httpResource } from '@angular/common/http';
import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MapCircle, MapLocation, MapView } from '../../../../shared/map/map';
import { SurveyResultsDto } from '../../api/exploration-api-types';

@Component({
  imports: [MapView, RouterLink],
  selector: 'app-survey-results',
  styleUrl: './survey-results.scss',
  templateUrl: './survey-results.html',
})
export class SurveyResults {
  readonly id = input.required<string>();

  protected readonly results = httpResource<SurveyResultsDto>(
    () => `/api/exploration/surveys/${this.id()}/results`,
  );

  // One pin for the location of each answer.
  protected readonly answerLocations = computed<MapLocation[]>(() =>
    this.results.hasValue()
      ? this.results.value().answers.map((answer) => ({
          latitude: answer.latitude,
          longitude: answer.longitude,
        }))
      : [],
  );

  protected readonly mostWantedArea = computed<MapCircle | null>(() => {
    const area = this.results.hasValue() ? this.results.value().mostWantedArea : null;
    return area === null
      ? null
      : { latitude: area.latitude, longitude: area.longitude, radiusMeters: area.radiusInMeters };
  });
}
