using Xunit;

namespace SocialService.IntegrationTests;

[CollectionDefinition(nameof(SocialServiceCollection))]
public sealed class SocialServiceCollection : ICollectionFixture<SocialServiceApiFactory>;
