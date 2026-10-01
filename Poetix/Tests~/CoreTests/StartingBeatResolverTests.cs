using System;

using Poetix.Core;

using Xunit;

namespace Poetix.Tests.CoreTests
{
    public class StartingBeatResolverTests
    {
        [Fact]
        public void GetStartingBeatName_ReturnsConfiguredBeatName_WhenNoResolverProvided()
        {
            var resolver = new StartingBeatResolver("Merchant_Greeting");

            string? resolved = resolver.GetStartingBeatName();

            Assert.Equal("Merchant_Greeting", resolved);
        }

        [Fact]
        public void GetStartingBeatName_ReturnsDynamicBeat_WhenResolverProvided()
        {
            var resolver = new StartingBeatResolver("Merchant_Greeting", _ => "Merchant_SpecialOffer");

            string? resolved = resolver.GetStartingBeatName();

            Assert.Equal("Merchant_SpecialOffer", resolved);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void GetStartingBeatName_FallsBackToConfiguredBeat_WhenResolverReturnsNullOrEmpty(string? emptyResult)
        {
            var resolver = new StartingBeatResolver("Merchant_Greeting")
            {
                DynamicResolver = _ => emptyResult
            };

            string? resolved = resolver.GetStartingBeatName();

            Assert.Equal("Merchant_Greeting", resolved);
        }

        [Fact]
        public void GetStartingBeatName_PassesContextObject_ToDynamicResolver()
        {
            var resolver = new StartingBeatResolver("Guard_Standard")
            {
                DynamicResolver = context =>
                {
                    if (context is MockPlayerState player && player.IsCriminal)
                    {
                        return "Guard_Arrest";
                    }
                    return null;
                }
            };

            var innocentPlayer = new MockPlayerState { IsCriminal = false };
            var criminalPlayer = new MockPlayerState { IsCriminal = true };

            Assert.Equal("Guard_Standard", resolver.GetStartingBeatName(innocentPlayer));
            Assert.Equal("Guard_Arrest", resolver.GetStartingBeatName(criminalPlayer));
        }

        [Fact]
        public void SubclassedStartingBeatResolver_PolymorphicallyOverridesBeatResolution()
        {
            var customResolver = new QuestBeatResolver("Innkeeper_Default", isQuestComplete: true);

            string? resolved = customResolver.GetStartingBeatName();

            Assert.Equal("Innkeeper_QuestReward", resolved);
        }

        [Fact]
        public void IntegrationWithSceneSimulatorManager_StartsSimulationAtResolvedBeat()
        {
            var story = TestStoryFixture.LoadSampleStory();
            Assert.NotNull(story.Beats);
            Assert.True(story.Beats.Count > 1);

            string targetBeatName = story.Beats[1].Name;
            var resolver = new StartingBeatResolver(targetBeatName);

            // Test string constructor
            string? startingBeat = resolver.GetStartingBeatName();
            Assert.NotNull(startingBeat);
            var simulator = new SceneSimulatorManager(story, startingBeat);
            Assert.Equal(targetBeatName, simulator.CurrentBeat.Name);

            // Test IStartingBeatProvider constructor overload
            var directSimulator = new SceneSimulatorManager(story, resolver);
            Assert.Equal(targetBeatName, directSimulator.CurrentBeat.Name);
        }

        [Fact]
        public void GetStartingBeatName_ReturnsNull_WhenBothConfiguredAndDynamicAreNull()
        {
            var resolver = new StartingBeatResolver();

            string? resolved = resolver.GetStartingBeatName();

            Assert.Null(resolved);
        }

        [Fact]
        public void IStartingBeatProvider_InterfacePolymorphism_WorksCleanly()
        {
            IStartingBeatProvider provider = new StartingBeatResolver("Tavern_Entrance");

            Assert.Equal("Tavern_Entrance", provider.GetStartingBeatName());
        }

        private sealed class MockPlayerState
        {
            public bool IsCriminal { get; set; }
        }

        private sealed class QuestBeatResolver : StartingBeatResolver
        {
            private readonly bool _isQuestComplete;

            public QuestBeatResolver(string defaultBeat, bool isQuestComplete)
                : base(defaultBeat)
            {
                _isQuestComplete = isQuestComplete;
            }

            public override string? GetStartingBeatName(object? context = null)
            {
                if (_isQuestComplete)
                {
                    return "Innkeeper_QuestReward";
                }
                return base.GetStartingBeatName(context);
            }
        }
    }
}
