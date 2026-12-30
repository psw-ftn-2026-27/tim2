import { Routes } from '@angular/router';
import { ChatPage } from './messaging/chat-page/chat-page';

// The header links to /chat. Other modules link to /chat/club/:clubId and /chat/direct/:userId.
// All three are one page: the list of chats, with the opened one beside it.
export const chatRoutes: Routes = [
  { path: '', component: ChatPage },
  { path: ':kind/:subjectId', component: ChatPage },
];
