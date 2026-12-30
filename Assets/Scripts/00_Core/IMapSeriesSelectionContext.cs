/// <summary>
/// Narrow access to the selected map-series data and its presentation selector.
/// The application layer never needs the concrete SelectMap or MapStoneBase types.
/// </summary>
public interface IMapSeriesSelectionContext
{
    int SeriesCount { get; }

    bool TrySelectSeries(int oneBasedSeriesId);

    bool TryGetSelectedSeriesCounts(
        out int adventureCount,
        out int miniGameCount,
        out int puzzleCount);
}
