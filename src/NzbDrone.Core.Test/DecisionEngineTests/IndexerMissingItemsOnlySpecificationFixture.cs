using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    // krzw(indexer-missing-only)
    [TestFixture]
    public class IndexerMissingItemsOnlySpecificationFixture : CoreTest<IndexerMissingItemsOnlySpecification>
    {
        private RemoteEpisode _remoteEpisode;

        [SetUp]
        public void Setup()
        {
            _remoteEpisode = new RemoteEpisode
            {
                Series = new Series { Id = 1 },
                Episodes = new List<Episode>
                {
                    new Episode { Id = 1, EpisodeFileId = 0 },
                    new Episode { Id = 2, EpisodeFileId = 0 }
                },
                Release = new ReleaseInfo { IndexerId = 7, Indexer = "Limited", Title = "Series.S01.1080p-GRP" }
            };
        }

        private void GivenIndexer(bool missingItemsOnly)
        {
            Mocker.GetMock<ICachedIndexerSettingsProvider>()
                  .Setup(s => s.GetSettings(7))
                  .Returns(new CachedIndexerSettings { MissingItemsOnly = missingItemsOnly });
        }

        private void GivenFiles(params int[] episodeFileIds)
        {
            for (var i = 0; i < episodeFileIds.Length; i++)
            {
                _remoteEpisode.Episodes[i].EpisodeFileId = episodeFileIds[i];
            }
        }

        [Test]
        public void should_accept_when_no_episode_has_a_file()
        {
            GivenIndexer(true);

            Subject.IsSatisfiedBy(_remoteEpisode, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_a_pack_that_covers_one_missing_episode()
        {
            GivenIndexer(true);
            GivenFiles(10, 0);

            Subject.IsSatisfiedBy(_remoteEpisode, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_every_episode_has_a_file_and_the_indexer_is_limited()
        {
            GivenIndexer(true);
            GivenFiles(10, 11);

            var decision = Subject.IsSatisfiedBy(_remoteEpisode, null);

            decision.Accepted.Should().BeFalse();
            decision.Reason.Should().Be(DownloadRejectionReason.IndexerMissingItemsOnly);
        }

        [Test]
        public void should_accept_an_upgrade_when_the_indexer_is_not_limited()
        {
            GivenIndexer(false);
            GivenFiles(10, 11);

            Subject.IsSatisfiedBy(_remoteEpisode, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_the_indexer_is_unknown()
        {
            GivenFiles(10, 11);
            _remoteEpisode.Release.IndexerId = 0;

            Subject.IsSatisfiedBy(_remoteEpisode, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_the_release_maps_to_no_episode()
        {
            GivenIndexer(true);
            _remoteEpisode.Episodes = new List<Episode>();

            Subject.IsSatisfiedBy(_remoteEpisode, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_look_up_the_indexer_when_an_episode_is_missing()
        {
            Subject.IsSatisfiedBy(_remoteEpisode, null).Accepted.Should().BeTrue();

            Mocker.GetMock<ICachedIndexerSettingsProvider>().Verify(s => s.GetSettings(It.IsAny<int>()), Times.Never());
        }
    }
}
