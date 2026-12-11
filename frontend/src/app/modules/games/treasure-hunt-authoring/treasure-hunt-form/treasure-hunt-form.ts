import { Component, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';
import { ImageUpload } from '../../../../shared/image-upload/image-upload';
import { LocationMap, MapCoordinates } from '../../../../shared/map/location-map';
import { HuntAnswerOptionDto, TreasureHuntContentDto } from '../../api/games-api-types';

// The form's model. A place is one map pin, null until the map is clicked, and a number is null
// while its field is empty. On submit they become the DTO's flat fields.
export interface TreasureHuntFormValue {
  name: string;
  description: string;
  xpReward: number | null;
  quiz: HuntQuizFormValue;
  locationChallenges: HuntLocationChallengeFormValue[];
}

export interface HuntQuizFormValue {
  location: MapCoordinates | null;
  rangeInMeters: number | null;
  questions: HuntQuestionFormValue[];
}

export interface HuntQuestionFormValue {
  text: string;
  options: HuntAnswerOptionDto[];
}

export interface HuntLocationChallengeFormValue {
  start: MapCoordinates | null;
  hiddenLocations: HuntHiddenLocationFormValue[];
}

// A hidden point's photo is a newly chosen file (image) or, when a saved hunt is edited, the
// stored photo of the existing point pointId, which the server keeps; imageAddress shows it.
export interface HuntHiddenLocationFormValue {
  location: MapCoordinates | null;
  image: File | null;
  pointId: string | null;
  imageAddress: string | null;
}

// The whole hunt in one form: the quiz is always the first challenge, and each location
// challenge's order number is its place in the form. The page owns the form() so it can fill it
// for an edit; this component shows the fields and adds or removes parts of the page's form.
@Component({
  imports: [FormField, ImageUpload, LocationMap],
  selector: 'app-treasure-hunt-form',
  styleUrl: './treasure-hunt-form.scss',
  templateUrl: './treasure-hunt-form.html',
})
export class TreasureHuntForm {
  readonly huntForm = input.required<FieldTree<TreasureHuntFormValue>>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  // Editing a saved hunt can be cancelled; a new hunt is left with the back link.
  readonly cancelable = input(false);

  readonly save = output<TreasureHuntContentDto>();
  readonly cancelEdit = output();

  protected submit(event: Event): void {
    event.preventDefault();
    const { name, description, xpReward, quiz, locationChallenges } = this.huntForm()().value();
    if (
      !this.huntForm()().valid() ||
      xpReward === null ||
      quiz.location === null ||
      quiz.rangeInMeters === null ||
      !this.isComplete(quiz.questions, locationChallenges)
    ) {
      this.huntForm()().markAsTouched();
      return;
    }
    this.save.emit({
      name,
      description,
      xpReward,
      quiz: {
        questions: quiz.questions,
        latitude: quiz.location.latitude,
        longitude: quiz.location.longitude,
        rangeInMeters: quiz.rangeInMeters,
      },
      locationChallenges: locationChallenges.map((challenge) => ({
        startLatitude: challenge.start?.latitude ?? null,
        startLongitude: challenge.start?.longitude ?? null,
        hiddenLocations: challenge.hiddenLocations.map((point) => ({
          latitude: point.location?.latitude ?? null,
          longitude: point.location?.longitude ?? null,
          image: point.image,
          pointId: point.image === null ? point.pointId : null,
        })),
      })),
    });
  }

  protected addQuestion(): void {
    const newQuestion: HuntQuestionFormValue = {
      text: '',
      options: [
        { text: '', isCorrect: false },
        { text: '', isCorrect: false },
      ],
    };
    this.huntForm()
      .quiz.questions()
      .value.update((questions) => [...questions, newQuestion]);
  }

  protected removeQuestion(questionIndex: number): void {
    this.huntForm()
      .quiz.questions()
      .value.update((questions) => questions.filter((_, index) => index !== questionIndex));
  }

  protected addOption(questionIndex: number): void {
    this.huntForm()
      .quiz.questions[questionIndex].options()
      .value.update((options) => [...options, { text: '', isCorrect: false }]);
  }

  protected removeOption(questionIndex: number, optionIndex: number): void {
    this.huntForm()
      .quiz.questions[questionIndex].options()
      .value.update((options) => options.filter((_, index) => index !== optionIndex));
  }

  protected addLocationChallenge(): void {
    const newChallenge: HuntLocationChallengeFormValue = {
      start: null,
      hiddenLocations: [{ location: null, image: null, pointId: null, imageAddress: null }],
    };
    this.huntForm()
      .locationChallenges()
      .value.update((challenges) => [...challenges, newChallenge]);
  }

  protected removeLocationChallenge(challengeIndex: number): void {
    this.huntForm()
      .locationChallenges()
      .value.update((challenges) => challenges.filter((_, index) => index !== challengeIndex));
  }

  protected addHiddenLocation(challengeIndex: number): void {
    const newPoint: HuntHiddenLocationFormValue = {
      location: null,
      image: null,
      pointId: null,
      imageAddress: null,
    };
    this.huntForm()
      .locationChallenges[challengeIndex].hiddenLocations()
      .value.update((points) => [...points, newPoint]);
  }

  protected removeHiddenLocation(challengeIndex: number, pointIndex: number): void {
    this.huntForm()
      .locationChallenges[challengeIndex].hiddenLocations()
      .value.update((points) => points.filter((_, index) => index !== pointIndex));
  }

  // A point has a photo when a new one is chosen or, on edit, when it keeps its stored one.
  protected hasPhoto(point: HuntHiddenLocationFormValue): boolean {
    return point.image !== null || point.pointId !== null;
  }

  // The parts the form's validators do not reach: every question and answer has a text, and
  // every location challenge has its start and hidden points, each on the map and with a photo.
  // The rules about how many there are stay on the server, which explains a rejection.
  private isComplete(
    questions: HuntQuestionFormValue[],
    locationChallenges: HuntLocationChallengeFormValue[],
  ): boolean {
    const questionsHaveText = questions.every(
      (question) =>
        question.text.trim() !== '' &&
        question.options.every((option) => option.text.trim() !== ''),
    );
    const challengesArePlaced = locationChallenges.every(
      (challenge) =>
        challenge.start !== null &&
        challenge.hiddenLocations.every((point) => point.location !== null && this.hasPhoto(point)),
    );
    return questionsHaveText && challengesArePlaced;
  }
}
