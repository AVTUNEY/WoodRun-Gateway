namespace WoodRun.Core.Protobuf;

public static class ProtoLoader
{
    public static ProtoLoadResult Load(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        try
        {
            return new ProtoFileSet(path).Load();
        }
        catch (ProtoSyntaxException exception)
        {
            return new ProtoLoadResult(null, exception.Message);
        }
        catch (IOException exception)
        {
            return new ProtoLoadResult(null, exception.Message);
        }
        catch (UnauthorizedAccessException exception)
        {
            return new ProtoLoadResult(null, exception.Message);
        }
    }
}
