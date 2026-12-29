export type BlogStatus = 'Draft' | 'Published' | 'Archived';

export interface CommentDto {
  id: string;
  userId: string;
  text: string;
  createdAt: string;
}

export interface BlogDto {
  id: string;
  authorId: string;
  title: string;
  description: string;
  createdAt: string;
  lastModifiedAt: string | null;
  images: string[];
  status: BlogStatus;
  comments: CommentDto[];
}

export interface CreateBlogDto {
  title: string;
  description: string;
  images: string[] | null;
}

export interface EditBlogDto {
  title: string;
  description: string;
  images: string[] | null;
}

export interface CreateCommentDto {
  text: string;
}

export interface UpdateCommentDto {
  text: string;
}

export interface ClubDto {
  id: string;
  ownerId: string;
  name: string;
  description: string;
  images: string[];
}

export interface ClubDetailsDto {
  id: string;
  ownerId: string;
  ownerEmail: string;
  name: string;
  description: string;
  images: string[];
  isMember: boolean;
}

export interface ClubMemberDto {
  userId: string;
  email: string;
}

export interface CreateClubDto {
  name: string;
  description: string;
  images: string[] | null;
}

export interface UpdateClubDto {
  name: string;
  description: string;
  images: string[] | null;
}

export type FollowRelationshipState = 'Follow' | 'Pending' | 'Following';

export type FollowRequestStatus = 'Pending' | 'Accepted' | 'Rejected' | 'Removed' | 'Unfollowed';

export interface FollowRelationshipDto {
  state: FollowRelationshipState;
  pendingRequestId: string | null;
  email: string;
}

export interface FoundUserDto {
  userId: string;
  name: string;
  email: string;
  state: FollowRelationshipState;
  pendingRequestId: string | null;
  followsMe: boolean;
  followedByCount: number;
  commonClubCount: number;
}

export interface SendFollowRequestDto {
  receiverId: string;
}

export interface SentFollowRequestDto {
  id: string;
  receiverId: string;
  status: FollowRequestStatus;
  createdAt: string;
  receiverEmail: string;
}

export interface ReceivedFollowRequestDto {
  id: string;
  senderId: string;
  createdAt: string;
  senderEmail: string;
}

export interface FollowerDto {
  userId: string;
  state: FollowRelationshipState;
  followRequestId: string;
  pendingRequestId: string | null;
  email: string;
}

export interface FollowedUserDto {
  userId: string;
  followRequestId: string;
  email: string;
}
