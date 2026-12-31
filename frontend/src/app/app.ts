import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { Auth } from './core/auth/auth';
import { CartItemCount } from './core/cart/cart-item-count';
import { ChatConnection } from './core/chat/chat-connection';
import { UnreadMessages } from './core/chat/unread-messages';
import { NotificationConnection } from './core/notifications/notification-connection';
import { NotificationInbox } from './core/notifications/notification-inbox';
import { UnreadNotifications } from './core/notifications/unread-notifications';
import { Analytics } from './shared/analytics/analytics';
import { ConsentBanner } from './shared/analytics/consent-banner/consent-banner';

@Component({
  imports: [ConsentBanner, RouterLink, RouterOutlet],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  protected readonly auth = inject(Auth);
  protected readonly analytics = inject(Analytics);
  private readonly router = inject(Router);
  private readonly unreadNotifications = inject(UnreadNotifications);
  private readonly cartItems = inject(CartItemCount);
  private readonly unreadMessages = inject(UnreadMessages);
  private readonly notificationInbox = inject(NotificationInbox);
  // Injecting the connection here is what creates it, so it follows the login on every page.
  protected readonly notificationConnection = inject(NotificationConnection);
  private readonly chatConnection = inject(ChatConnection);

  // The notification that just arrived, shown in the strip under the header.
  protected readonly latest = this.notificationConnection.latest;

  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  protected readonly unreadCount = computed(() => {
    const unread = this.unreadNotifications.count;
    return unread.hasValue() ? unread.value().count : 0;
  });

  protected readonly unreadMessageCount = computed(() => {
    const unread = this.unreadMessages.count;
    return unread.hasValue() ? unread.value().count : 0;
  });

  protected readonly cartItemCount = computed(() => {
    const items = this.cartItems.count;
    return items.hasValue() ? items.value().count : 0;
  });

  // Whether "Cookie settings" opened the banner again; view state, not a service operation.
  private readonly settingsOpen = signal(false);

  protected readonly showBanner = computed(
    () =>
      this.auth.user() !== null && (this.analytics.consent() === 'none' || this.settingsOpen()),
  );

  protected async openLatest(): Promise<void> {
    const notification = this.latest();
    if (notification === null) {
      return;
    }
    try {
      await this.notificationInbox.markAsRead(notification.id);
      this.notificationConnection.dismiss();
      this.notificationConnection.listChanged();
      this.unreadNotifications.reload();
      await this.router.navigate([notification.link ?? '/notifications']);
    } catch {
      // The strip stays, so the user can open the notification again or from the list.
    }
  }

  protected openSettings(): void {
    this.settingsOpen.set(true);
  }

  protected async logout(): Promise<void> {
    this.settingsOpen.set(false);
    this.auth.logout();
    await this.router.navigate(['/login']);
  }

  protected accept(): void {
    this.analytics.accept();
    this.settingsOpen.set(false);
  }

  protected decline(): void {
    this.analytics.decline();
    this.settingsOpen.set(false);
  }
}
