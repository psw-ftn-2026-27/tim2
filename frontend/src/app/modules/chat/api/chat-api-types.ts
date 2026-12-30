export type ChatKind = 'Club' | 'Direct';

export interface ConversationDto {
  kind: ChatKind;
  subjectId: string;
  title: string;
  lastText: string | null;
  lastSentAt: string | null;
  unreadCount: number;
}

export interface ChatDto {
  key: string;
  title: string;
  isPrivileged: boolean;
  isMuted: boolean;
  unreadCount: number;
  mutedUsers: ChatUserDto[];
}

export interface ChatUserDto {
  userId: string;
  email: string;
}

export interface ChatMessageDto {
  id: string;
  senderId: string;
  text: string;
  sentAt: string;
  senderEmail: string;
}

export interface SendMessageDto {
  text: string;
}

export interface ChatChangedDto {
  key: string;
}
