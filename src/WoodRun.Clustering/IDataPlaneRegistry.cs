namespace WoodRun.Clustering;

public interface IDataPlaneRegistry
{
    Task RecordAsync(DataPlaneRecord record, CancellationToken cancellationToken);
}
