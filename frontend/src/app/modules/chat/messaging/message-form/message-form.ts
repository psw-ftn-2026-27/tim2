import { Component, input, output, signal } from '@angular/core';
import { FormField, form, maxLength, required } from '@angular/forms/signals';

const maxTextLength = 1000;

// The page creates a new one for every chat, so a text typed for one chat is never sent to another.
@Component({
  imports: [FormField],
  selector: 'app-message-form',
  styleUrl: './message-form.scss',
  templateUrl: './message-form.html',
})
export class MessageForm {
  readonly pending = input.required<boolean>();

  readonly send = output<string>();

  protected readonly form = form(signal({ text: '' }), (path) => {
    required(path.text, { message: 'A message cannot be empty.' });
    maxLength(path.text, maxTextLength, {
      message: `A message can have at most ${maxTextLength} characters.`,
    });
  });

  protected submit(event: Event): void {
    event.preventDefault();
    if (!this.form().valid() || this.pending()) {
      return;
    }

    this.send.emit(this.form.text().value());
    this.form().reset({ text: '' });
  }
}
