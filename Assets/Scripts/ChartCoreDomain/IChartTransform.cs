namespace REmind.Charting
{
    /// <summary>
    /// Rewrites a chart before it is compiled for one play, for example to
    /// add scroll changes or move notes. It runs once while the chart is
    /// prepared, so it costs nothing during play, and the compiler validates
    /// the result like any other chart. It must give the same output for the
    /// same input and must not add or remove Effect events.
    /// </summary>
    public interface IChartTransform
    {
        void Apply(ChartDocument document);
    }
}
