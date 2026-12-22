using Common.Domain.Results;
using FluentAssertions;
using SocialService.Application.Users.ExportMySocialData;
using Xunit;

namespace SocialService.Application.UnitTests.Users;

public sealed class ExportMySocialDataQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsTheExportOfTheRequestingUser()
    {
        Guid userId = Guid.CreateVersion7();
        ExportMySocialDataQueryHandler handler = new();

        Result<SocialExportResponse> result =
            await handler.Handle(new ExportMySocialDataQuery(userId), CancellationToken.None);

        result.Value.Should().Be(new SocialExportResponse(userId));
    }
}
