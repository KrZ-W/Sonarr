namespace NzbDrone.Core.Indexers
{
    // krzw(indexer-missing-only): implemented by the settings of indexers that can be limited to missing items
    public interface IMissingItemsOnlyIndexerSettings
    {
        bool MissingItemsOnly { get; set; }
    }
}
