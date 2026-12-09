import { Routes } from '@angular/router';
import { TourKeyPoints } from './key-point-authoring/tour-key-points/tour-key-points';
import { CreateSurvey } from './survey-management/create-survey/create-survey';
import { AnswerSurvey } from './survey-answering/answer-survey/answer-survey';
import { PublishedSurveys } from './survey-answering/published-surveys/published-surveys';
import { MySurveys } from './survey-management/my-surveys/my-surveys';
import { CreateTour } from './tour-authoring/create-tour/create-tour';
import { MyTours } from './tour-authoring/my-tours/my-tours';
import { MapSearch } from './tour-browsing/map-search/map-search';
import { TourDetails } from './tour-browsing/tour-details/tour-details';
import { TourList } from './tour-browsing/tour-list/tour-list';
import { ActiveTour } from './tour-execution/active-tour/active-tour';
import { Preferences } from './tour-preference-setting/preferences/preferences';

export const explorationRoutes: Routes = [
  { path: '', component: TourList },
  { path: 'mine', component: MyTours },
  { path: 'mine/:id/key-points', component: TourKeyPoints },
  { path: 'create', component: CreateTour },
  { path: 'preferences', component: Preferences },
  { path: 'map-search', component: MapSearch },
  { path: 'surveys/mine', component: MySurveys },
  { path: 'surveys/create', component: CreateSurvey },
  { path: 'surveys/published', component: PublishedSurveys },
  { path: 'surveys/:id/answer', component: AnswerSurvey },
  { path: 'tours/:id', component: TourDetails },
  { path: 'tours/:id/run', component: ActiveTour },
];
