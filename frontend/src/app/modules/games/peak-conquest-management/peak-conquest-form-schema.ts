import { SchemaPathTree, maxLength, minLength, required } from '@angular/forms/signals';
import { PeakConquestDifficulty } from '../api/games-api-types';

// The client-only model of the peak conquest form, used by the create page and the details
// page. CreatePeakConquestDto and UpdatePeakConquestDto have the same fields, so the pages
// send it as it is.
export interface PeakConquestFormModel {
  name: string;
  description: string;
  difficulty: PeakConquestDifficulty;
}

export function emptyPeakConquest(): PeakConquestFormModel {
  return { name: '', description: '', difficulty: 'Easy' };
}

export function peakConquestFormSchema(path: SchemaPathTree<PeakConquestFormModel>): void {
  required(path.name, { message: 'Name is required.' });
  minLength(path.name, 3, { message: 'Name must have at least 3 characters.' });
  maxLength(path.name, 60, { message: 'Name can have at most 60 characters.' });
  required(path.description, { message: 'Description is required.' });
  maxLength(path.description, 1000, { message: 'Description can have at most 1000 characters.' });
  required(path.difficulty, { message: 'Difficulty is required.' });
}
