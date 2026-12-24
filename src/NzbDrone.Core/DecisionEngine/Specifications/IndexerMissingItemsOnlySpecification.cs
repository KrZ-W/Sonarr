using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    // krzw(indexer-missing-only): an indexer flagged "Missing Items Only" is only used when the release brings at
    // least one episode that has no file. A season pack covering one missing episode stays allowed.
    public class IndexerMissingItemsOnlySpecification : IDownloadDecisionEngineSpecification
    {
        private readonly ICachedIndexerSettingsProvider _indexerSettingsProvider;
        private readonly Logger _logger;

        public IndexerMissingItemsOnlySpecification(ICachedIndexerSettingsProvider indexerSettingsProvider, Logger logger)
        {
            _indexerSettingsProvider = indexerSettingsProvider;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Default;
        public RejectionType Type => RejectionType.Permanent;

        public DownloadSpecDecision IsSatisfiedBy(RemoteEpisode subject, SearchCriteriaBase searchCriteria)
        {
            if (subject.Release == null || subject.Episodes == null || subject.Episodes.Empty() || subject.Episodes.Any(e => !e.HasFile))
            {
                return DownloadSpecDecision.Accept();
            }

            var settings = _indexerSettingsProvider.GetSettings(subject.Release.IndexerId);

            if (settings == null || !settings.MissingItemsOnly)
            {
                return DownloadSpecDecision.Accept();
            }

            _logger.Debug("Indexer {0} is limited to missing items and every episode of {1} already has a file, rejecting.", subject.Release.Indexer, subject.Release.Title);

            return DownloadSpecDecision.Reject(DownloadRejectionReason.IndexerMissingItemsOnly, "Indexer {0} is limited to missing items and every episode in this release already has a file", subject.Release.Indexer);
        }
    }
}
