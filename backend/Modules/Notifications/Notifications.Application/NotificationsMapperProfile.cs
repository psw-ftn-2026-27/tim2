using AutoMapper;
using Notifications.Application.NotificationInbox;
using Notifications.Domain.Notifications;

namespace Notifications.Application;

public sealed class NotificationsMapperProfile : Profile
{
    public NotificationsMapperProfile()
    {
        CreateMap<Notification, NotificationDto>();
    }
}
