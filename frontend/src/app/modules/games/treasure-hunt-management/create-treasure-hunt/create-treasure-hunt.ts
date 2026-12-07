import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { ImageUpload } from '../../../../shared/image-upload/image-upload';
import { Images } from '../../../../shared/images/images';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { QuizLocationFields } from '../../quiz-management/quiz-location-fields/quiz-location-fields';
import { TreasureHuntManagement } from '../treasure-hunt-management';
import {
  HuntPlace,
  TreasureHuntFormModel,
  addAnswer,
  addLocationChallenge,
  addPoint,
  addQuestion,
  emptyTreasureHunt,
  moveItem,
  moveLocationChallenge,
  otherPlaces,
  pickQuizLocation,
  pickedPlaces,
  placeName,
  removeAnswer,
  removeLocationChallenge,
  removePoint,
  removeQuestion,
  removeQuizLocation,
  setPlace,
  setPointImage,
  toTreasureHuntDto,
  treasureHuntFormSchema,
} from '../treasure-hunt-form-schema';

@Component({
  imports: [FormField, ImageUpload, MapView, QuizLocationFields, RouterLink],
  selector: 'app-create-treasure-hunt',
  styleUrl: './create-treasure-hunt.scss',
  templateUrl: './create-treasure-hunt.html',
})
export class CreateTreasureHunt {
  private readonly management = inject(TreasureHuntManagement);
  private readonly images = inject(Images);
  private readonly router = inject(Router);

  private readonly model = signal<TreasureHuntFormModel>(emptyTreasureHunt());

  protected readonly form = form(this.model, treasureHuntFormSchema);

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // The place a click on a location challenge's map sets, or null when nothing is being set.
  protected readonly picking = signal<HuntPlace | null>(null);
  protected readonly pickingName = computed(() => {
    const place = this.picking();
    return place === null ? null : placeName(place.place);
  });
  protected readonly otherPlaces = computed(() => otherPlaces(this.model(), this.picking()));
  protected readonly pickedPlaces = computed(() => pickedPlaces(this.model(), this.picking()));

  // The upload state of each hidden point, in the same order as the challenges and their points.
  protected readonly uploads = signal<{ pending: boolean; error: string | null }[][]>(
    this.model().locationChallenges.map(() => [{ pending: false, error: null }]),
  );
  protected readonly uploading = computed(() =>
    this.uploads().some((points) => points.some((upload) => upload.pending)),
  );

  protected pickQuizLocation(location: MapLocation): void {
    this.model.update((hunt) => pickQuizLocation(hunt, location));
  }

  protected removeQuizLocation(): void {
    this.model.update((hunt) => removeQuizLocation(hunt));
  }

  protected addQuestion(): void {
    this.model.update((hunt) => addQuestion(hunt));
  }

  protected removeQuestion(questionIndex: number): void {
    this.model.update((hunt) => removeQuestion(hunt, questionIndex));
  }

  protected addAnswer(questionIndex: number): void {
    this.model.update((hunt) => addAnswer(hunt, questionIndex));
  }

  protected removeAnswer(questionIndex: number, answerIndex: number): void {
    this.model.update((hunt) => removeAnswer(hunt, questionIndex, answerIndex));
  }

  protected addLocationChallenge(): void {
    this.model.update((hunt) => addLocationChallenge(hunt));
    this.uploads.update((uploads) => [...uploads, [{ pending: false, error: null }]]);
    // A new challenge has no start yet, so it is the place the next click on its map sets.
    this.picking.set({ challengeIndex: this.model().locationChallenges.length - 1, place: 'start' });
  }

  // Moving and removing a challenge are disabled while an upload runs, so the indexes of a
  // running upload still name the same point. They stop picking, because the picked place moves.
  protected removeLocationChallenge(challengeIndex: number): void {
    this.model.update((hunt) => removeLocationChallenge(hunt, challengeIndex));
    this.uploads.update((uploads) => uploads.filter((_, index) => index !== challengeIndex));
    this.picking.set(null);
  }

  protected moveLocationChallenge(challengeIndex: number, offset: number): void {
    this.model.update((hunt) => moveLocationChallenge(hunt, challengeIndex, offset));
    this.uploads.update((uploads) => moveItem(uploads, challengeIndex, offset));
    this.picking.set(null);
  }

  protected isPicking(challengeIndex: number, place: 'start' | number): boolean {
    const picking = this.picking();
    return picking?.challengeIndex === challengeIndex && picking.place === place;
  }

  protected pick(challengeIndex: number, place: 'start' | number): void {
    this.picking.set({ challengeIndex, place });
  }

  protected cancelPicking(): void {
    this.picking.set(null);
  }

  // One click places exactly one place, then nothing is being set, so a later click cannot
  // move a place by accident.
  protected placePicked(challengeIndex: number, location: MapLocation): void {
    const place = this.picking();
    if (place === null || place.challengeIndex !== challengeIndex) {
      return;
    }
    this.model.update((hunt) => setPlace(hunt, place, location));
    this.picking.set(null);
  }

  protected addPoint(challengeIndex: number): void {
    this.model.update((hunt) => addPoint(hunt, challengeIndex));
    this.uploads.update((uploads) =>
      uploads.map((points, index) =>
        index === challengeIndex ? [...points, { pending: false, error: null }] : points,
      ),
    );
    // A new point has no place yet, so it is the one the next click sets.
    const pointCount = this.model().locationChallenges[challengeIndex].hiddenPoints.length;
    this.picking.set({ challengeIndex, place: pointCount - 1 });
  }

  // The place being picked stays the same place: a point after the removed one moves up by
  // one, and removing the point being picked stops picking.
  protected removePoint(challengeIndex: number, pointIndex: number): void {
    this.model.update((hunt) => removePoint(hunt, challengeIndex, pointIndex));
    this.uploads.update((uploads) =>
      uploads.map((points, index) =>
        index === challengeIndex ? points.filter((_, point) => point !== pointIndex) : points,
      ),
    );
    const picking = this.picking();
    if (picking?.challengeIndex !== challengeIndex || typeof picking.place !== 'number') {
      return;
    }
    if (picking.place === pointIndex) {
      this.picking.set(null);
    } else if (picking.place > pointIndex) {
      this.picking.set({ challengeIndex, place: picking.place - 1 });
    }
  }

  // Removing a point or a challenge is disabled while an upload runs, so the indexes still
  // name the same point.
  protected async upload(challengeIndex: number, pointIndex: number, file: File): Promise<void> {
    this.setUpload(challengeIndex, pointIndex, { pending: true, error: null });
    try {
      const uploaded = await this.images.upload(file);
      this.model.update((hunt) => setPointImage(hunt, challengeIndex, pointIndex, uploaded.url));
      this.setUpload(challengeIndex, pointIndex, { pending: false, error: null });
    } catch (failure) {
      this.setUpload(challengeIndex, pointIndex, {
        pending: false,
        error: serverMessage(failure, 'Could not upload the image.'),
      });
    }
  }

  protected async submit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.error.set(null);
    try {
      const id = await this.management.create(toTreasureHuntDto(this.model()));
      await this.router.navigate(['/games/treasure-hunts', id]);
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not create the treasure hunt.'));
    } finally {
      this.pending.set(false);
    }
  }

  private setUpload(
    challengeIndex: number,
    pointIndex: number,
    upload: { pending: boolean; error: string | null },
  ): void {
    this.uploads.update((uploads) =>
      uploads.map((points, index) =>
        index === challengeIndex
          ? points.map((current, point) => (point === pointIndex ? upload : current))
          : points,
      ),
    );
  }
}
