import { Component, computed, effect, input, output, signal } from '@angular/core';

const MAX_SIZE = 15 * 1024 * 1024;
const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

@Component({
  selector: 'app-image-upload',
  styleUrl: './image-upload.scss',
  templateUrl: './image-upload.html',
})
export class ImageUpload {
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  readonly uploadedUrl = input<string | null>(null);

  readonly upload = output<File>();

  protected readonly file = signal<File | null>(null);
  protected readonly previewUrl = signal<string | null>(null);
  protected readonly problem = signal<string | null>(null);
  private readonly submitted = signal<File | null>(null);

  // The address the browser made for the last chosen file. The preview may stop showing it
  // (previewUrl becomes null once the uploaded image takes over), but the address itself
  // lives until a new file is chosen or the component is destroyed.
  private readonly blobUrl = signal<string | null>(null);

  // A file already sent can be sent again only after a failure, so a second click
  // does not store the same image twice.
  protected readonly canSubmit = computed(() => {
    const chosen = this.file();
    if (chosen === null || this.pending()) {
      return false;
    }
    return chosen !== this.submitted() || this.error() !== null;
  });

  // The page hands over a different image either because our upload succeeded or because
  // it now shows another item (Edit of another key point, for example). In both cases the
  // chosen file no longer belongs here: forget it, so at most one image is shown and the
  // file is never uploaded for the wrong item.
  private readonly forgetOnNewImage = effect(() => {
    this.uploadedUrl();
    this.file.set(null);
    this.previewUrl.set(null);
    this.submitted.set(null);
    this.problem.set(null);
  });

  // The browser keeps a chosen file in memory until its address is released. The cleanup
  // runs when blobUrl changes (a new file is chosen) and when the component is destroyed.
  private readonly releaseBlob = effect((onCleanup) => {
    const url = this.blobUrl();
    if (url !== null) {
      onCleanup(() => URL.revokeObjectURL(url));
    }
  });

  protected choose(event: Event): void {
    const target = event.target as HTMLInputElement;
    const chosen = target.files?.[0] ?? null;
    target.value = '';
    if (chosen === null) {
      return;
    }

    this.blobUrl.set(null);
    this.previewUrl.set(null);
    this.file.set(null);
    this.problem.set(null);

    if (!ALLOWED_TYPES.includes(chosen.type)) {
      this.problem.set('An image must be a JPEG, PNG or WebP file.');
      return;
    }
    if (chosen.size > MAX_SIZE) {
      this.problem.set('An image must not be larger than 15MB.');
      return;
    }

    this.file.set(chosen);
    const url = URL.createObjectURL(chosen);
    this.blobUrl.set(url);
    this.previewUrl.set(url);
  }

  protected submit(): void {
    const chosen = this.file();
    if (chosen !== null) {
      this.submitted.set(chosen);
      this.upload.emit(chosen);
    }
  }
}
