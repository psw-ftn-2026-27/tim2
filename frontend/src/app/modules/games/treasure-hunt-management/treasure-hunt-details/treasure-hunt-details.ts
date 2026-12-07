import { httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { ImageUpload } from '../../../../shared/image-upload/image-upload';
import { Images } from '../../../../shared/images/images';
import { MapLocation, MapView } from '../../../../shared/map/map';
import { serverMessage } from '../../../../shared/util/server-message';
import { TreasureHuntDto } from '../../api/games-api-types';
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
  toTreasureHuntFormModel,
  treasureHuntFormSchema,
} from '../treasure-hunt-form-schema';

@Component({
  imports: [FormField, ImageUpload, MapView, QuizLocationFields, RouterLink],
  selector: 'app-treasure-hunt-details',
  styleUrl: './treasure-hunt-details.scss',
  templateUrl: './treasure-hunt-details.html',
})
export class TreasureHuntDetails {
  private readonly management = inject(TreasureHuntManagement);
  private readonly images = inject(Images);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly hunt = httpResource<TreasureHuntDto>(
    () => `/api/games/treasure-hunts/${this.id()}`,
  );

  // The quiz location as the only pin of the read-only quiz map.
  protected readonly quizLocation = computed<MapLocation[]>(() => {
    if (!this.hunt.hasValue()) {
      return [];
    }
    const location = this.hunt.value().quiz.location;
    return [{ latitude: location.latitude, longitude: location.longitude }];
  });

  // For each location challenge, its start and hidden points, named, for its read-only map.
  protected readonly challengePlaces = computed<MapLocation[][]>(() => {
    if (!this.hunt.hasValue()) {
      return [];
    }
    return this.hunt.value().locationChallenges.map((challenge) => [
      { ...challenge.startLocation, name: 'Start' },
      ...challenge.hiddenPoints.map((point, index) => ({
        ...point.location,
        name: `Point ${index + 1}`,
      })),
    ]);
  });

  protected readonly confirmingAction = signal<'delete' | 'publish' | 'retire' | 'archive' | null>(
    null,
  );
  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly editing = signal(false);
  protected readonly editError = signal<string | null>(null);

  // The form stays open only while the treasure hunt is a draft: when a rejected save reloads
  // it in another state, or it no longer exists, the read view comes back.
  protected readonly editOpen = computed(
    () => this.editing() && this.hunt.hasValue() && this.hunt.value().status === 'Draft',
  );

  // The message above the data: a rejected action, or a rejected save whose form has closed.
  // A save rejected for its data keeps the form open and shows its message in the form.
  protected readonly message = computed(
    () => this.error() ?? (this.editing() && !this.editOpen() ? this.editError() : null),
  );

  private readonly model = signal<TreasureHuntFormModel>(emptyTreasureHunt());

  protected readonly form = form(this.model, treasureHuntFormSchema);

  // The place a click on a location challenge's map sets, or null when nothing is being set.
  protected readonly picking = signal<HuntPlace | null>(null);
  protected readonly pickingName = computed(() => {
    const place = this.picking();
    return place === null ? null : placeName(place.place);
  });
  protected readonly otherPlaces = computed(() => otherPlaces(this.model(), this.picking()));
  protected readonly pickedPlaces = computed(() => pickedPlaces(this.model(), this.picking()));

  // The upload state of each hidden point, in the same order as the challenges and their points.
  protected readonly uploads = signal<{ pending: boolean; error: string | null }[][]>([]);
  protected readonly uploading = computed(() =>
    this.uploads().some((points) => points.some((upload) => upload.pending)),
  );

  // Edit is shown only after the treasure hunt has loaded, so the form is filled with it.
  protected startEdit(hunt: TreasureHuntDto): void {
    this.error.set(null);
    this.editError.set(null);
    this.confirmingAction.set(null);
    this.form().reset(toTreasureHuntFormModel(hunt));
    this.uploads.set(
      hunt.locationChallenges.map((challenge) =>
        challenge.hiddenPoints.map(() => ({ pending: false, error: null })),
      ),
    );
    this.picking.set(null);
    this.editing.set(true);
  }

  protected cancelEdit(): void {
    this.editing.set(false);
    this.hunt.reload();
  }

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

  protected async saveEdit(event: Event): Promise<void> {
    event.preventDefault();
    this.pending.set(true);
    this.editError.set(null);
    try {
      await this.management.update(this.id(), toTreasureHuntDto(this.model()));
      this.editing.set(false);
      this.hunt.reload();
    } catch (failure) {
      this.editError.set(serverMessage(failure, 'Could not update the treasure hunt.'));
      this.hunt.reload();
    } finally {
      this.pending.set(false);
    }
  }

  protected askToConfirm(action: 'delete' | 'publish' | 'retire' | 'archive'): void {
    this.error.set(null);
    this.editing.set(false);
    this.confirmingAction.set(action);
  }

  protected cancelConfirm(): void {
    this.confirmingAction.set(null);
  }

  // After a rejection the treasure hunt reloads, so the page shows its current status and
  // buttons next to the server message.
  protected async confirm(): Promise<void> {
    const action = this.confirmingAction();
    this.pending.set(true);
    this.error.set(null);
    try {
      if (action === 'delete') {
        await this.management.delete(this.id());
        await this.router.navigate(['/games/treasure-hunts']);
        return;
      }
      if (action === 'publish') {
        await this.management.publish(this.id());
      } else if (action === 'retire') {
        await this.management.retire(this.id());
      } else {
        await this.management.archive(this.id());
      }
      this.hunt.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, `Could not ${action} the treasure hunt.`));
      this.hunt.reload();
    } finally {
      this.confirmingAction.set(null);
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
