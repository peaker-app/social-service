using Common.Application.Messaging;
using Common.Application.Pagination;

namespace SocialService.Application.Kudos.GetKudos;

public sealed record GetKudosQuery(Guid AscentId, Guid? RequesterId, PageRequest Page) : IQuery<KudosResponse>;
