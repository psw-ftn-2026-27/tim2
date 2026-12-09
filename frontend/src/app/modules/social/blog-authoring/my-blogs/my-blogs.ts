import { httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormField, form, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { serverMessage } from '../../../../shared/util/server-message';
import { BlogDto } from '../../api/social-api-types';
import { BlogAuthoring } from '../blog-authoring';
import { ImageList } from '../image-list/image-list';

@Component({
  imports: [FormField, ImageList, LoginRequired, RouterLink],
  selector: 'app-my-blogs',
  styleUrl: './my-blogs.scss',
  templateUrl: './my-blogs.html',
})
export class MyBlogs {
  protected readonly auth = inject(Auth);
  private readonly blogAuthoring = inject(BlogAuthoring);

  protected readonly blogs = httpResource<BlogDto[]>(() => '/api/social/blogs/mine');

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  // The blog whose archiving waits for "Yes", because archiving cannot be undone.
  protected readonly confirmingArchiveId = signal<string | null>(null);

  protected readonly editingBlogId = signal<string | null>(null);
  protected readonly editError = signal<string | null>(null);

  protected readonly editForm = form(
    signal({ title: '', description: '', images: [] as string[] }),
    (path) => {
      required(path.title, { message: 'Title is required.' });
      required(path.description, { message: 'Description is required.' });
    },
  );

  protected async publish(blogId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.blogAuthoring.publish(blogId);
      this.blogs.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not publish the blog.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async archive(blogId: string): Promise<void> {
    this.confirmingArchiveId.set(null);
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.blogAuthoring.archive(blogId);
      this.blogs.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not archive the blog.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected formatDate(value: string): string {
    return new Date(value).toLocaleString('en-GB');
  }

  protected startEdit(blog: BlogDto): void {
    this.editingBlogId.set(blog.id);
    this.editError.set(null);
    this.editForm().reset({
      title: blog.title,
      description: blog.description,
      images: [...blog.images],
    });
  }

  protected cancelEdit(): void {
    this.editingBlogId.set(null);
    this.editError.set(null);
  }

  protected addImage(address: string): void {
    this.editForm.images().value.update((images) => [...images, address]);
  }

  protected removeImage(index: number): void {
    this.editForm.images().value.update((images) => images.filter((_, i) => i !== index));
  }

  protected async saveEdit(event: Event, blogId: string): Promise<void> {
    event.preventDefault();
    if (this.editForm.images().value().length === 0) {
      this.editError.set('Add at least one image.');
      return;
    }
    this.pending.set(true);
    this.editError.set(null);
    try {
      await this.blogAuthoring.edit(blogId, {
        title: this.editForm.title().value(),
        description: this.editForm.description().value(),
        images: this.editForm.images().value(),
      });
      this.editingBlogId.set(null);
      this.blogs.reload();
    } catch (failure) {
      this.editError.set(serverMessage(failure, 'Could not save the blog.'));
    } finally {
      this.pending.set(false);
    }
  }
}
