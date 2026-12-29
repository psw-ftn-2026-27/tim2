import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, form } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { LoginRequired } from '../../../../core/auth/login-required/login-required';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  FollowedUserDto,
  FollowerDto,
  FoundUserDto,
  ReceivedFollowRequestDto,
  SentFollowRequestDto,
} from '../../api/social-api-types';
import { FollowerManaging } from '../follower-managing';

const pageSize = 20;

// The lists of the profile card; at most one of them is open.
type Section = 'followers' | 'following' | 'requests';

@Component({
  imports: [FormField, LoginRequired, RouterLink],
  selector: 'app-social-home',
  styleUrl: './social-home.scss',
  templateUrl: './social-home.html',
})
export class SocialHome {
  protected readonly auth = inject(Auth);
  private readonly followerManaging = inject(FollowerManaging);

  protected readonly openSection = signal<Section | null>(null);
  protected readonly followersPage = signal(1);
  protected readonly followingPage = signal(1);

  protected readonly followers = httpResource<PageResult<FollowerDto>>(
    () => `/api/social/follow-requests/followers?page=${this.followersPage()}&pageSize=${pageSize}`,
  );

  protected readonly following = httpResource<PageResult<FollowedUserDto>>(
    () => `/api/social/follow-requests/following?page=${this.followingPage()}&pageSize=${pageSize}`,
  );

  protected readonly receivedRequests = httpResource<ReceivedFollowRequestDto[]>(
    () => '/api/social/follow-requests/received',
  );

  protected readonly sentRequests = httpResource<SentFollowRequestDto[]>(
    () => '/api/social/follow-requests/sent',
  );

  protected readonly searchForm = form(signal({ name: '' }));
  protected readonly searchedName = computed(() => this.searchForm.name().value().trim());
  protected readonly searchPage = signal(1);

  // Searches as the user types; asks for nothing while the search bar is empty.
  protected readonly foundUsers = httpResource<PageResult<FoundUserDto>>(() => {
    const name = this.searchedName();
    if (name === '') {
      return undefined;
    }
    return `/api/social/people/search?name=${encodeURIComponent(name)}&page=${this.searchPage()}&pageSize=${pageSize}`;
  });

  protected readonly suggestions = httpResource<FoundUserDto[]>(
    () => '/api/social/people/suggestions',
  );

  // hasValue() is checked because value() of a failed resource throws.
  protected readonly followersCount = computed(() =>
    this.followers.hasValue() ? this.followers.value().totalCount : 0,
  );
  protected readonly followingCount = computed(() =>
    this.following.hasValue() ? this.following.value().totalCount : 0,
  );
  protected readonly receivedCount = computed(() =>
    this.receivedRequests.hasValue() ? this.receivedRequests.value().length : 0,
  );

  protected readonly hasNextFollowersPage = computed(
    () => this.followersPage() * pageSize < this.followersCount(),
  );

  protected readonly hasNextFollowingPage = computed(
    () => this.followingPage() * pageSize < this.followingCount(),
  );

  protected readonly hasNextSearchPage = computed(
    () =>
      this.foundUsers.hasValue() &&
      this.searchPage() * pageSize < this.foundUsers.value().totalCount,
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected formatDate(value: string): string {
    return new Date(value).toLocaleDateString('en-US', {
      month: 'short',
      day: 'numeric',
      year: 'numeric',
    });
  }

  // What connects the signed-in user to a found one, the strongest reason first.
  protected connections(user: FoundUserDto): string[] {
    const texts: string[] = [];
    if (user.followedByCount > 0) {
      const people = user.followedByCount === 1 ? 'person' : 'people';
      texts.push(`Followed by ${user.followedByCount} ${people} you follow`);
    }
    if (user.commonClubCount > 0) {
      const clubs = user.commonClubCount === 1 ? 'club' : 'clubs';
      texts.push(`${user.commonClubCount} ${clubs} together`);
    }
    return texts;
  }

  protected toggleSection(section: Section): void {
    this.openSection.update((open) => (open === section ? null : section));
    this.error.set(null);
  }

  protected backToFirstSearchPage(): void {
    this.searchPage.set(1);
    this.error.set(null);
  }

  protected previousSearchPage(): void {
    this.searchPage.update((page) => page - 1);
  }

  protected nextSearchPage(): void {
    this.searchPage.update((page) => page + 1);
  }

  protected previousFollowersPage(): void {
    this.followersPage.update((page) => page - 1);
  }

  protected nextFollowersPage(): void {
    this.followersPage.update((page) => page + 1);
  }

  protected previousFollowingPage(): void {
    this.followingPage.update((page) => page - 1);
  }

  protected nextFollowingPage(): void {
    this.followingPage.update((page) => page + 1);
  }

  protected async follow(userId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.followerManaging.sendFollowRequest({ receiverId: userId });
      this.reloadAll();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not send the follow request.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async cancelRequest(requestId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.followerManaging.withdrawFollowRequest(requestId);
      this.reloadAll();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not cancel the follow request.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async accept(requestId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.followerManaging.acceptFollowRequest(requestId);
      this.reloadAll();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not accept the follow request.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async decline(requestId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.followerManaging.rejectFollowRequest(requestId);
      this.reloadAll();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not decline the follow request.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async removeFollower(followRequestId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.followerManaging.removeFollower(followRequestId);
      // The removed row was the last one on a page after the first: show the previous page.
      if (this.followers.value()?.items.length === 1 && this.followersPage() > 1) {
        this.previousFollowersPage();
      }
      this.reloadAll();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not remove the follower.'));
    } finally {
      this.pending.set(false);
    }
  }

  protected async unfollow(followRequestId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      await this.followerManaging.unfollow(followRequestId);
      // The unfollowed row was the last one on a page after the first: show the previous page.
      if (this.following.value()?.items.length === 1 && this.followingPage() > 1) {
        this.previousFollowingPage();
      }
      this.reloadAll();
    } catch (failure) {
      this.error.set(serverMessage(failure, 'Could not unfollow the user.'));
    } finally {
      this.pending.set(false);
    }
  }

  private reloadAll(): void {
    this.followers.reload();
    this.following.reload();
    this.receivedRequests.reload();
    this.sentRequests.reload();
    this.foundUsers.reload();
    this.suggestions.reload();
  }
}
