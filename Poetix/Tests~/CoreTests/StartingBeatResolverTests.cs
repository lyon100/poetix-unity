using System;

using Poetix.Core;

using Xunit;

namespace Poetix.Tests.CoreTests
{
    public class StartingBeatResolverTests
    {
        [Fact]
        public void GetStartingBeatName_ReturnsConfiguredBeatName_ByDefault()
        {
            var resolver = new StartingBeatResolver("Merchant_Greeting");

            string resolved = resolver.GetStartingBeatName();

            Assert.Equal("Merchant_Greeting", resolved);
        }

        [Fact]
        public void GetStartingBeatName_ReturnsEmptyString_WhenDefaultConstructorUsed()
        {
            var resolver = new StartingBeatResolver();

            string resolved = resolver.GetStartingBeatName();

            Assert.Equal(string.Empty, resolved);
        }

        [Fact]
        public void SubclassedStartingBeatResolver_PolymorphicallyOverridesBeatResolution_BasedOnState()
        {
            var completedQuestResolver = new QuestBeatResolver("Innkeeper_Default", isQuestComplete: true);
            var activeQuestResolver = new QuestBeatResolver("Innkeeper_Default", isQuestComplete: false);

            Assert.Equal("Innkeeper_QuestReward", completedQuestResolver.GetStartingBeatName());
            Assert.Equal("Innkeeper_Default", activeQuestResolver.GetStartingBeatName());
        }

        [Fact]
        public void SubclassedStartingBeatResolver_InitializedWithContext_RoutesAccurately()
        {
            var innocentPlayer = new MockPlayerState { IsCriminal = false };
            var criminalPlayer = new MockPlayerState { IsCriminal = true };

            var innocentGuard = new GuardBeatResolver("Guard_Standard", innocentPlayer);
            var criminalGuard = new GuardBeatResolver("Guard_Standard", criminalPlayer);

            Assert.Equal("Guard_Standard", innocentGuard.GetStartingBeatName());
            Assert.Equal("Guard_Arrest", criminalGuard.GetStartingBeatName());
        }

        [Fact]
        public void CustomClass_ImplementingIStartingBeatProvider_WorksWithoutInheriting()
        {
            IStartingBeatProvider provider = new CustomNpcController("Tavern_Entrance");

            Assert.Equal("Tavern_Entrance", provider.GetStartingBeatName());
        }

        [Fact]
        public void IntegrationWithSceneSimulatorManager_StartsSimulationAtResolvedBeat()
        {
            var story = TestStoryFixture.LoadSampleStory();
            Assert.NotNull(story.Beats);
            Assert.True(story.Beats.Count > 1);

            string targetBeatName = story.Beats[1].Name;
            var resolver = new StartingBeatResolver(targetBeatName);

            // 1. Direct string constructor
            string startingBeat = resolver.GetStartingBeatName();
            Assert.False(string.IsNullOrEmpty(startingBeat));
            var simulator = new SceneSimulatorManager(story, startingBeat);
            Assert.Equal(targetBeatName, simulator.CurrentBeat.Name);

            // 2. IStartingBeatProvider constructor overload
            var directSimulator = new SceneSimulatorManager(story, resolver);
            Assert.Equal(targetBeatName, directSimulator.CurrentBeat.Name);
        }

        [Fact]
        public void SceneSimulatorManager_ThrowsArgumentException_WhenNullProviderPassed()
        {
            var story = TestStoryFixture.LoadSampleStory();

            Assert.ThrowsAny<ArgumentException>(() => new SceneSimulatorManager(story, (IStartingBeatProvider)null!));
        }

        [Fact]
        public void SceneSimulatorManager_ThrowsArgumentNullException_WhenStoryBeatsIsNull()
        {
            var story = new Story { Beats = null! };

            var ex = Assert.Throws<ArgumentNullException>(() => new SceneSimulatorManager(story, "Intro"));
            Assert.Equal("Beats", ex.ParamName);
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

            public override string GetStartingBeatName()
            {
                if (_isQuestComplete)
                {
                    return "Innkeeper_QuestReward";
                }
                return base.GetStartingBeatName();
            }
        }

        private sealed class GuardBeatResolver : StartingBeatResolver
        {
            private readonly MockPlayerState _player;

            public GuardBeatResolver(string defaultBeat, MockPlayerState player)
                : base(defaultBeat)
            {
                _player = player;
            }

            public override string GetStartingBeatName()
            {
                if (_player.IsCriminal)
                {
                    return "Guard_Arrest";
                }
                return base.GetStartingBeatName();
            }
        }

        private sealed class CustomNpcController : IStartingBeatProvider
        {
            private readonly string _entryBeat;

            public CustomNpcController(string entryBeat)
            {
                _entryBeat = entryBeat;
            }

            public string GetStartingBeatName()
            {
                return _entryBeat;
            }
        }
    }
}
