import { Component, input, output } from '@angular/core';

// Leaving the game, with the same texts for every role, so they do not tell who the traitor is. The page keeps whether
// the confirmation is open and sends the request; this section only shows it and raises the clicks.
@Component({
  selector: 'app-traitor-leaving',
  styleUrl: './traitor-leaving.scss',
  templateUrl: './traitor-leaving.html',
})
export class TraitorLeaving {
  readonly confirming = input.required<boolean>();
  // False while a vote is being sent, and when the section stays only to show why the leaving was rejected.
  readonly canLeave = input.required<boolean>();
  readonly busy = input(false);
  readonly message = input<string | null>(null);

  readonly askToLeave = output<void>();
  readonly cancelLeave = output<void>();
  readonly confirmLeave = output<void>();
}
