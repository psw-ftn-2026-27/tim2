import {
  SchemaPathTree,
  applyEach,
  max,
  maxLength,
  min,
  minLength,
  required,
} from '@angular/forms/signals';
import { MapLocation } from '../../../shared/map/map';
import { CreateTreasureHuntDto, LocationDto, TreasureHuntDto } from '../api/games-api-types';

// A pin placed while the range is empty gets this range, so a picked location is valid at once.
const DEFAULT_RANGE_IN_METERS = 50;

// The same bounds as on the server; the server domain still enforces them.
const MIN_RANGE_IN_METERS = 10;
const MAX_RANGE_IN_METERS = 1000;

// The client-only model of the treasure hunt form, used by the create page and the details
// page. The quiz is challenge 1; the location challenges are challenges 2 to N, numbered by
// their position in the list, so the form cannot repeat or skip a number.
export interface TreasureHuntFormModel {
  name: string;
  description: string;
  xp: number;
  quiz: HuntQuizFormModel;
  locationChallenges: HuntLocationChallengeFormModel[];
}

export interface HuntQuizFormModel {
  name: string;
  instructions: string;
  questions: HuntQuizFormQuestion[];
  // The pin on the map and the range are kept apart, so the form can show that one is missing.
  location: MapLocation | null;
  rangeInMeters: number | null;
}

export interface HuntQuizFormQuestion {
  text: string;
  answers: HuntQuizFormAnswer[];
  // The index of the correct answer as text ('0', '1', ...), because a radio input's value
  // is always text. An empty string means that no answer is marked as correct yet.
  correct: string;
}

export interface HuntQuizFormAnswer {
  text: string;
}

// A place that is not picked on the map yet is null.
export interface HuntLocationChallengeFormModel {
  name: string;
  startLocation: LocationDto | null;
  hiddenPoints: HuntFormPoint[];
}

export interface HuntFormPoint {
  // An empty string means that no image is uploaded for the point yet.
  imageUrl: string;
  location: LocationDto | null;
}

// The place a click on a location challenge's map sets: its start or one of its hidden points.
export interface HuntPlace {
  challengeIndex: number;
  place: 'start' | number;
}

// The upload state of one hidden point's photo. The pages keep one per point, in the same
// order as the challenges and their points.
export interface HuntPointUpload {
  pending: boolean;
  error: string | null;
}

export function treasureHuntFormSchema(path: SchemaPathTree<TreasureHuntFormModel>): void {
  required(path.name, { message: 'Name is required.' });
  minLength(path.name, 3, { message: 'Name must have at least 3 characters.' });
  maxLength(path.name, 60, { message: 'Name can have at most 60 characters.' });
  required(path.description, { message: 'Description is required.' });
  maxLength(path.description, 1000, { message: 'Description can have at most 1000 characters.' });
  required(path.xp, { message: 'XP is required.' });
  min(path.xp, 1, { message: 'XP must be at least 1.' });
  max(path.xp, 1000, { message: 'XP can be at most 1000.' });

  required(path.quiz.name, { message: 'Name is required.' });
  minLength(path.quiz.name, 3, { message: 'Name must have at least 3 characters.' });
  maxLength(path.quiz.name, 60, { message: 'Name can have at most 60 characters.' });
  required(path.quiz.instructions, { message: 'Instructions are required.' });
  maxLength(path.quiz.instructions, 1000, {
    message: 'Instructions can have at most 1000 characters.',
  });
  // P4: the quiz of a treasure hunt always has a location and a range.
  required(path.quiz.location, { message: 'Click the map to set the quiz location.' });
  required(path.quiz.rangeInMeters, { message: 'Range is required.' });
  min(path.quiz.rangeInMeters, MIN_RANGE_IN_METERS, {
    message: `Range must be at least ${MIN_RANGE_IN_METERS} m.`,
  });
  max(path.quiz.rangeInMeters, MAX_RANGE_IN_METERS, {
    message: `Range can be at most ${MAX_RANGE_IN_METERS} m.`,
  });

  applyEach(path.quiz.questions, (question) => {
    required(question.text, { message: 'Question text is required.' });
    maxLength(question.text, 200, { message: 'Question text can have at most 200 characters.' });
    required(question.correct, { message: 'Select the correct answer.' });

    applyEach(question.answers, (answer) => {
      required(answer.text, { message: 'Answer text is required.' });
      maxLength(answer.text, 100, { message: 'Answer text can have at most 100 characters.' });
    });
  });

  applyEach(path.locationChallenges, (challenge) => {
    required(challenge.name, { message: 'Name is required.' });
    minLength(challenge.name, 3, { message: 'Name must have at least 3 characters.' });
    maxLength(challenge.name, 60, { message: 'Name can have at most 60 characters.' });
    required(challenge.startLocation, { message: 'Pick the start location on the map.' });

    applyEach(challenge.hiddenPoints, (point) => {
      required(point.imageUrl, { message: 'Upload a photo of the point.' });
      required(point.location, { message: 'Pick the location of the point on the map.' });
    });
  });
}

export function emptyQuestion(): HuntQuizFormQuestion {
  return { text: '', answers: [{ text: '' }, { text: '' }], correct: '' };
}

export function emptyPoint(): HuntFormPoint {
  return { imageUrl: '', location: null };
}

export function emptyLocationChallenge(): HuntLocationChallengeFormModel {
  return { name: '', startLocation: null, hiddenPoints: [emptyPoint()] };
}

// A new treasure hunt starts with the fewest challenges it may have: the quiz and two
// location challenges.
export function emptyTreasureHunt(): TreasureHuntFormModel {
  return {
    name: '',
    description: '',
    xp: 10,
    quiz: {
      name: '',
      instructions: '',
      questions: [emptyQuestion()],
      location: null,
      rangeInMeters: null,
    },
    locationChallenges: [emptyLocationChallenge(), emptyLocationChallenge()],
  };
}

// Moves one item of a list by offset places (-1 up, 1 down); the other items keep their order.
export function moveItem<T>(items: T[], index: number, offset: number): T[] {
  const moved = [...items];
  const [item] = moved.splice(index, 1);
  moved.splice(index + offset, 0, item);
  return moved;
}

// A click on the quiz map places or moves the pin; an existing range stays as it is.
export function pickQuizLocation(
  hunt: TreasureHuntFormModel,
  location: MapLocation,
): TreasureHuntFormModel {
  return changeQuiz(hunt, (quiz) => ({
    ...quiz,
    location,
    rangeInMeters: quiz.rangeInMeters ?? DEFAULT_RANGE_IN_METERS,
  }));
}

export function removeQuizLocation(hunt: TreasureHuntFormModel): TreasureHuntFormModel {
  return changeQuiz(hunt, (quiz) => ({ ...quiz, location: null, rangeInMeters: null }));
}

export function addQuestion(hunt: TreasureHuntFormModel): TreasureHuntFormModel {
  return changeQuiz(hunt, (quiz) => ({ ...quiz, questions: [...quiz.questions, emptyQuestion()] }));
}

export function removeQuestion(
  hunt: TreasureHuntFormModel,
  questionIndex: number,
): TreasureHuntFormModel {
  return changeQuiz(hunt, (quiz) => ({
    ...quiz,
    questions: quiz.questions.filter((_, index) => index !== questionIndex),
  }));
}

export function addAnswer(
  hunt: TreasureHuntFormModel,
  questionIndex: number,
): TreasureHuntFormModel {
  return changeQuestion(hunt, questionIndex, (question) => ({
    ...question,
    answers: [...question.answers, { text: '' }],
  }));
}

// Removing an answer keeps `correct` pointing at the same answer: an answer before the
// correct one shifts the index down by one, removing the correct answer itself clears the
// selection, and an answer after it leaves the index unchanged.
export function removeAnswer(
  hunt: TreasureHuntFormModel,
  questionIndex: number,
  answerIndex: number,
): TreasureHuntFormModel {
  return changeQuestion(hunt, questionIndex, (question) => {
    let correct = question.correct;
    if (correct !== '') {
      const correctIndex = Number(correct);
      if (answerIndex < correctIndex) {
        correct = String(correctIndex - 1);
      } else if (answerIndex === correctIndex) {
        correct = '';
      }
    }
    return {
      ...question,
      answers: question.answers.filter((_, index) => index !== answerIndex),
      correct,
    };
  });
}

export function addLocationChallenge(hunt: TreasureHuntFormModel): TreasureHuntFormModel {
  return { ...hunt, locationChallenges: [...hunt.locationChallenges, emptyLocationChallenge()] };
}

export function removeLocationChallenge(
  hunt: TreasureHuntFormModel,
  challengeIndex: number,
): TreasureHuntFormModel {
  return {
    ...hunt,
    locationChallenges: hunt.locationChallenges.filter((_, index) => index !== challengeIndex),
  };
}

export function moveLocationChallenge(
  hunt: TreasureHuntFormModel,
  challengeIndex: number,
  offset: number,
): TreasureHuntFormModel {
  return { ...hunt, locationChallenges: moveItem(hunt.locationChallenges, challengeIndex, offset) };
}

export function addPoint(
  hunt: TreasureHuntFormModel,
  challengeIndex: number,
): TreasureHuntFormModel {
  return changeLocationChallenge(hunt, challengeIndex, (challenge) => ({
    ...challenge,
    hiddenPoints: [...challenge.hiddenPoints, emptyPoint()],
  }));
}

export function removePoint(
  hunt: TreasureHuntFormModel,
  challengeIndex: number,
  pointIndex: number,
): TreasureHuntFormModel {
  return changeLocationChallenge(hunt, challengeIndex, (challenge) => ({
    ...challenge,
    hiddenPoints: challenge.hiddenPoints.filter((_, index) => index !== pointIndex),
  }));
}

export function setPlace(
  hunt: TreasureHuntFormModel,
  place: HuntPlace,
  location: LocationDto,
): TreasureHuntFormModel {
  return changeLocationChallenge(hunt, place.challengeIndex, (challenge) =>
    place.place === 'start'
      ? { ...challenge, startLocation: location }
      : {
          ...challenge,
          hiddenPoints: challenge.hiddenPoints.map((point, index) =>
            index === place.place ? { ...point, location } : point,
          ),
        },
  );
}

export function setPointImage(
  hunt: TreasureHuntFormModel,
  challengeIndex: number,
  pointIndex: number,
  imageUrl: string,
): TreasureHuntFormModel {
  return changeLocationChallenge(hunt, challengeIndex, (challenge) => ({
    ...challenge,
    hiddenPoints: challenge.hiddenPoints.map((point, index) =>
      index === pointIndex ? { ...point, imageUrl } : point,
    ),
  }));
}

// One idle upload state for every hidden point of the treasure hunt.
export function idleUploads(hunt: TreasureHuntFormModel): HuntPointUpload[][] {
  return hunt.locationChallenges.map((challenge) =>
    challenge.hiddenPoints.map(() => ({ pending: false, error: null })),
  );
}

// A new location challenge starts with one hidden point, so it gets one idle upload state.
export function addChallengeUploads(uploads: HuntPointUpload[][]): HuntPointUpload[][] {
  return [...uploads, [{ pending: false, error: null }]];
}

export function removeChallengeUploads(
  uploads: HuntPointUpload[][],
  challengeIndex: number,
): HuntPointUpload[][] {
  return uploads.filter((_, index) => index !== challengeIndex);
}

export function addPointUpload(
  uploads: HuntPointUpload[][],
  challengeIndex: number,
): HuntPointUpload[][] {
  return uploads.map((points, index) =>
    index === challengeIndex ? [...points, { pending: false, error: null }] : points,
  );
}

export function removePointUpload(
  uploads: HuntPointUpload[][],
  challengeIndex: number,
  pointIndex: number,
): HuntPointUpload[][] {
  return uploads.map((points, index) =>
    index === challengeIndex ? points.filter((_, point) => point !== pointIndex) : points,
  );
}

export function setPointUpload(
  uploads: HuntPointUpload[][],
  challengeIndex: number,
  pointIndex: number,
  upload: HuntPointUpload,
): HuntPointUpload[][] {
  return uploads.map((points, index) =>
    index === challengeIndex
      ? points.map((current, point) => (point === pointIndex ? upload : current))
      : points,
  );
}

// After a hidden point is removed, the place being picked stays the same place: a point
// after the removed one moves up by one, and removing the point being picked stops picking.
export function pickingAfterPointRemoved(
  picking: HuntPlace | null,
  challengeIndex: number,
  pointIndex: number,
): HuntPlace | null {
  if (picking?.challengeIndex !== challengeIndex || typeof picking.place !== 'number') {
    return picking;
  }
  if (picking.place === pointIndex) {
    return null;
  }
  if (picking.place > pointIndex) {
    return { challengeIndex, place: picking.place - 1 };
  }
  return picking;
}

// The name of a place as the page and the map show it.
export function placeName(place: 'start' | number): string {
  return place === 'start' ? 'Start' : `Point ${place + 1}`;
}

// For each location challenge, the places already picked, named for its map, except the
// one being picked now: the map draws that one as the picked pin.
export function otherPlaces(
  hunt: TreasureHuntFormModel,
  picking: HuntPlace | null,
): MapLocation[][] {
  return hunt.locationChallenges.map((challenge, challengeIndex) => {
    const pickingHere = picking?.challengeIndex === challengeIndex ? picking.place : null;
    const places: MapLocation[] = [];
    if (pickingHere !== 'start' && challenge.startLocation !== null) {
      places.push({ ...challenge.startLocation, name: placeName('start') });
    }
    challenge.hiddenPoints.forEach((point, index) => {
      if (pickingHere !== index && point.location !== null) {
        places.push({ ...point.location, name: placeName(index) });
      }
    });
    return places;
  });
}

// For each location challenge, the place being picked on its map, or null.
export function pickedPlaces(
  hunt: TreasureHuntFormModel,
  picking: HuntPlace | null,
): (LocationDto | null)[] {
  return hunt.locationChallenges.map((challenge, challengeIndex) => {
    if (picking?.challengeIndex !== challengeIndex) {
      return null;
    }
    if (picking.place === 'start') {
      return challenge.startLocation;
    }
    return challenge.hiddenPoints[picking.place]?.location ?? null;
  });
}

// Saving is possible only once the quiz location and every place are set, so they are never
// null here. CreateTreasureHuntDto and UpdateTreasureHuntDto have the same fields, so the
// result is sent by both commands.
export function toTreasureHuntDto(hunt: TreasureHuntFormModel): CreateTreasureHuntDto {
  return {
    name: hunt.name,
    description: hunt.description,
    xp: hunt.xp,
    quiz: {
      name: hunt.quiz.name,
      instructions: hunt.quiz.instructions,
      questions: hunt.quiz.questions.map((question) => ({
        text: question.text,
        options: question.answers.map((answer, index) => ({
          text: answer.text,
          isCorrect: String(index) === question.correct,
        })),
      })),
      location: {
        latitude: hunt.quiz.location!.latitude,
        longitude: hunt.quiz.location!.longitude,
        rangeInMeters: hunt.quiz.rangeInMeters!,
      },
    },
    locationChallenges: hunt.locationChallenges.map((challenge) => ({
      name: challenge.name,
      startLocation: challenge.startLocation!,
      hiddenPoints: challenge.hiddenPoints.map((point) => ({
        imageUrl: point.imageUrl,
        location: point.location!,
      })),
    })),
  };
}

export function toTreasureHuntFormModel(hunt: TreasureHuntDto): TreasureHuntFormModel {
  return {
    name: hunt.name,
    description: hunt.description,
    xp: hunt.xp,
    quiz: {
      name: hunt.quiz.name,
      instructions: hunt.quiz.instructions,
      questions: hunt.quiz.questions.map((question) => {
        const correctIndex = question.options.findIndex((option) => option.isCorrect);
        return {
          text: question.text,
          answers: question.options.map((option) => ({ text: option.text })),
          correct: correctIndex === -1 ? '' : String(correctIndex),
        };
      }),
      location: { latitude: hunt.quiz.location.latitude, longitude: hunt.quiz.location.longitude },
      rangeInMeters: hunt.quiz.location.rangeInMeters,
    },
    locationChallenges: hunt.locationChallenges.map((challenge) => ({
      name: challenge.name,
      startLocation: challenge.startLocation,
      hiddenPoints: challenge.hiddenPoints.map((point) => ({
        imageUrl: point.imageUrl,
        location: point.location,
      })),
    })),
  };
}

function changeQuiz(
  hunt: TreasureHuntFormModel,
  change: (quiz: HuntQuizFormModel) => HuntQuizFormModel,
): TreasureHuntFormModel {
  return { ...hunt, quiz: change(hunt.quiz) };
}

function changeQuestion(
  hunt: TreasureHuntFormModel,
  questionIndex: number,
  change: (question: HuntQuizFormQuestion) => HuntQuizFormQuestion,
): TreasureHuntFormModel {
  return changeQuiz(hunt, (quiz) => ({
    ...quiz,
    questions: quiz.questions.map((question, index) =>
      index === questionIndex ? change(question) : question,
    ),
  }));
}

function changeLocationChallenge(
  hunt: TreasureHuntFormModel,
  challengeIndex: number,
  change: (challenge: HuntLocationChallengeFormModel) => HuntLocationChallengeFormModel,
): TreasureHuntFormModel {
  return {
    ...hunt,
    locationChallenges: hunt.locationChallenges.map((challenge, index) =>
      index === challengeIndex ? change(challenge) : challenge,
    ),
  };
}
