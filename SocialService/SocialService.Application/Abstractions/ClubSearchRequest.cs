using Common.Application.Pagination;

namespace SocialService.Application.Abstractions;

public sealed record ClubSearchRequest(string? Term, PageRequest Page);
