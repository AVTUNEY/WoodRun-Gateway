using System.Text;
using System.Threading.Channels;

namespace WoodRun.Plugins.Logging.FileLog;

internal sealed class FileLogWriter
{
    private readonly Channel<(string Line, bool Reopen)> _lines = Channel.CreateUnbounded<(string, bool)>(new UnboundedChannelOptions { SingleReader = true });
    private readonly string _path;
    private FileStream? _stream;

    public FileLogWriter(string path)
    {
        _path = path;
        _ = WriteAllAsync();
    }

    public void Write(string line, bool reopen) => _lines.Writer.TryWrite((line, reopen));

    private async Task WriteAllAsync()
    {
        await foreach (var (line, reopen) in _lines.Reader.ReadAllAsync())
        {
            try
            {
                await WriteLineAsync(line, reopen);
            }
            catch (IOException)
            {
                await CloseAsync();
            }
            catch (UnauthorizedAccessException)
            {
                await CloseAsync();
            }
        }
    }

    private async Task WriteLineAsync(string line, bool reopen)
    {
        if (reopen)
        {
            await CloseAsync();
        }

        _stream ??= new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
        await _stream.WriteAsync(Encoding.UTF8.GetBytes(line));
        await _stream.FlushAsync();
    }

    private async Task CloseAsync()
    {
        if (_stream is not null)
        {
            await _stream.DisposeAsync();
            _stream = null;
        }
    }
}
