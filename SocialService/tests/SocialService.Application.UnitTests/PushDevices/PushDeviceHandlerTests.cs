using Common.Application.Abstractions;
using Common.Domain.Results;
using FluentAssertions;
using NSubstitute;
using SocialService.Application.PushDevices.RegisterPushDevice;
using SocialService.Application.PushDevices.UnregisterPushDevice;
using SocialService.Domain.PushDevices;
using Xunit;

namespace SocialService.Application.UnitTests.PushDevices;

public sealed class PushDeviceHandlerTests
{
    private static readonly Guid User = Guid.CreateVersion7();

    private readonly IPushDeviceRepository _devices = Substitute.For<IPushDeviceRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    public PushDeviceHandlerTests()
    {
        _devices.ListForUserAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<PushDevice>());
    }

    [Fact]
    public async Task Register_ANewInstallation_AddsTheDevice()
    {
        Guid installation = Guid.CreateVersion7();

        await Register(installation, "token-1");

        _devices.Received(1).Add(Arg.Is<PushDevice>(device => device!.InstallationId == installation && device.Token == "token-1" && device.Platform == PushPlatform.Android));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_AKnownInstallation_RefreshesIt()
    {
        Guid installation = Guid.CreateVersion7();
        PushDevice existing = Device(installation, "old-token");
        _devices.GetByInstallationAsync(installation, Arg.Any<CancellationToken>()).Returns(existing);

        await Register(installation, "new-token");

        existing.Token.Should().Be("new-token");
        _devices.DidNotReceive().Add(Arg.Any<PushDevice>());
    }

    [Fact]
    public async Task Register_ATokenHeldByAnotherInstallation_ReleasesIt()
    {
        PushDevice holder = Device(Guid.CreateVersion7(), "shared-token");
        _devices.GetByTokenAsync("shared-token", Arg.Any<CancellationToken>()).Returns(holder);

        await Register(Guid.CreateVersion7(), "shared-token");

        _devices.Received(1).Remove(holder);
    }

    [Fact]
    public async Task Register_AtTheCap_RemovesTheLeastRecentlyUsedDevice()
    {
        PushDevice[] owned = [.. Enumerable.Range(0, PushDevice.MaxPerUser).Select(index => Device(Guid.CreateVersion7(), $"token-{index}"))];
        _devices.ListForUserAsync(User, Arg.Any<CancellationToken>()).Returns(owned);

        await Register(Guid.CreateVersion7(), "fresh-token");

        _devices.Received(1).Remove(Arg.Any<PushDevice>());
    }

    [Fact]
    public async Task Unregister_SomeoneElsesInstallation_LeavesItAlone()
    {
        Guid installation = Guid.CreateVersion7();
        PushDevice foreign = PushDevice.Register(new PushDeviceRegistration(installation, Guid.CreateVersion7(), "token", PushPlatform.Android, "es"));
        _devices.GetByInstallationAsync(installation, Arg.Any<CancellationToken>()).Returns(foreign);

        (await new UnregisterPushDeviceCommandHandler(_devices, _unitOfWork).Handle(new UnregisterPushDeviceCommand(installation, User), CancellationToken.None))
            .IsSuccess.Should().BeTrue();

        _devices.DidNotReceive().Remove(Arg.Any<PushDevice>());
    }

    [Fact]
    public async Task Unregister_YourInstallation_RemovesIt()
    {
        Guid installation = Guid.CreateVersion7();
        PushDevice own = Device(installation, "token");
        _devices.GetByInstallationAsync(installation, Arg.Any<CancellationToken>()).Returns(own);

        await new UnregisterPushDeviceCommandHandler(_devices, _unitOfWork).Handle(new UnregisterPushDeviceCommand(installation, User), CancellationToken.None);

        _devices.Received(1).Remove(own);
    }

    private static PushDevice Device(Guid installation, string token) =>
        PushDevice.Register(new PushDeviceRegistration(installation, User, token, PushPlatform.Android, "es"));

    private Task<Result> Register(Guid installation, string token) =>
        new RegisterPushDeviceCommandHandler(_devices, _unitOfWork)
            .Handle(new RegisterPushDeviceCommand(installation, User, token, "Android", "es"), CancellationToken.None);
}
