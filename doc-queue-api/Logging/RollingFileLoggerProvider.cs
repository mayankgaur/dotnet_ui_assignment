using System.Collections.Concurrent;

namespace DocQueue.Api.Logging;

public sealed class FileLoggingOptions
{
    public const string SectionName = "FileLogging";

    public string Folder { get; set; } = "logs";
    public string FileNamePrefix { get; set; } = "doc-queue-api";
    public string Extension { get; set; } = ".log";
    public bool RollDaily { get; set; } = true;
    public int MaxFileSizeMb { get; set; } = 10;
    public int RetainedFileCount { get; set; } = 14;
}

public sealed class RollingFileLoggerProvider : ILoggerProvider
{
    private readonly FileLoggingOptions _options;
    private readonly string _directory;
    private readonly long _maxBytes;
    private readonly object _writeLock = new();
    private readonly ConcurrentDictionary<string, RollingFileLogger> _loggers = new();

    public RollingFileLoggerProvider(FileLoggingOptions options, string contentRootPath)
    {
        _options = options;
        _directory = Path.IsPathRooted(options.Folder)
            ? options.Folder
            : Path.Combine(contentRootPath, options.Folder);
        _maxBytes = Math.Max(1, options.MaxFileSizeMb) * 1024L * 1024L;

        Directory.CreateDirectory(_directory);
    }

    public ILogger CreateLogger(string categoryName) =>
        _loggers.GetOrAdd(categoryName, name => new RollingFileLogger(name, WriteLine));

    private void WriteLine(string line)
    {
        lock (_writeLock)
        {
            var targetPath = ResolveActiveFilePath(DateTime.UtcNow);
            File.AppendAllText(targetPath, line + Environment.NewLine);
            PruneOldFiles();
        }
    }

    private string ResolveActiveFilePath(DateTime utcNow)
    {
        var ext = _options.Extension.StartsWith('.')
            ? _options.Extension
            : "." + _options.Extension;

        var baseName = _options.RollDaily
            ? $"{_options.FileNamePrefix}-{utcNow:yyyy-MM-dd}"
            : _options.FileNamePrefix;

        var primary = Path.Combine(_directory, $"{baseName}{ext}");
        if (!File.Exists(primary) || new FileInfo(primary).Length < _maxBytes)
        {
            return primary;
        }

        var index = 1;
        while (true)
        {
            var candidate = Path.Combine(_directory, $"{baseName}.{index}{ext}");
            if (!File.Exists(candidate) || new FileInfo(candidate).Length < _maxBytes)
            {
                return candidate;
            }
            index++;
        }
    }

    private void PruneOldFiles()
    {
        if (_options.RetainedFileCount <= 0)
        {
            return;
        }

        var ext = _options.Extension.StartsWith('.')
            ? _options.Extension
            : "." + _options.Extension;

        var pattern = $"{_options.FileNamePrefix}*{ext}";
        var oldFiles = new DirectoryInfo(_directory)
            .GetFiles(pattern)
            .OrderByDescending(f => f.LastWriteTimeUtc)
            .Skip(_options.RetainedFileCount);

        foreach (var file in oldFiles)
        {
            try
            {
                file.Delete();
            }
            catch (IOException)
            {
                // Ignore if currently inspected by another process.
            }
        }
    }

    public void Dispose() => _loggers.Clear();

    private sealed class RollingFileLogger(string category, Action<string> sink) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            var message = formatter(state, exception);
            var line = $"{DateTime.UtcNow:O} [{logLevel}] {category}: {message}";
            if (exception is not null)
            {
                line += $"{Environment.NewLine}{exception}";
            }

            sink(line);
        }
    }
}
