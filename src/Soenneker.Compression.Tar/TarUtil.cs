using Soenneker.Utils.Path;
using Soenneker.Utils.Directory.Abstract;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using SharpCompress.Archives;
using SharpCompress.Archives.Tar;
using Soenneker.Compression.Tar.Abstract;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SharpCompress.Writers.Tar;
using Soenneker.Extensions.ValueTask;

namespace Soenneker.Compression.Tar;

/// <inheritdoc cref="ITarUtil"/>
public sealed class TarUtil : ITarUtil
{
    private static readonly Action<ILogger, string, string, Exception?> _logExtracting =
        LoggerMessage.Define<string, string>(LogLevel.Information, default,
            "Extracting tar file: {FilePath} to {OutputFilePath} ...");

    private readonly ILogger<TarUtil> _logger;

    private readonly IDirectoryUtil _directoryUtil;

    public TarUtil(ILogger<TarUtil> logger)
        : this(logger,
            new Soenneker.Utils.Directory.DirectoryUtil(new PathUtil(), NullLogger<Soenneker.Utils.Directory.DirectoryUtil>.Instance))
    {
    }

    public TarUtil(ILogger<TarUtil> logger, IDirectoryUtil directoryUtil)
    {
        _directoryUtil = directoryUtil;
        _logger = logger;
    }

    public async ValueTask Extract(string filePath, string outputDir, CancellationToken cancellationToken = default)
    {
        _logExtracting(_logger, filePath, outputDir, null);

        string rootPath = EnsureTrailingSeparator(Path.GetFullPath(outputDir));
        await _directoryUtil.Create(rootPath, cancellationToken: cancellationToken);

        var destinationPaths = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        await using IWritableAsyncArchive<TarWriterOptions> archive = await TarArchive.OpenAsyncArchive(filePath, cancellationToken: cancellationToken).NoSync();

        await foreach (IArchiveEntry entry in archive.EntriesAsync.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (entry.IsDirectory || string.IsNullOrEmpty(entry.Key))
                continue;

            if (!string.IsNullOrEmpty(entry.LinkTarget))
                throw new InvalidDataException($"Archive entry is a link and cannot be extracted safely: {entry.Key}");

            string destinationPath = GetSafeDestinationPath(rootPath, entry.Key);
            if (!destinationPaths.Add(destinationPath))
                throw new InvalidDataException($"Multiple archive entries resolve to the same destination: {entry.Key}");

            string? parentDirectory = Path.GetDirectoryName(destinationPath);
            if (parentDirectory is not null)
                await _directoryUtil.Create(parentDirectory, cancellationToken: cancellationToken);

            await entry.WriteToFileAsync(destinationPath, null, cancellationToken).NoSync();
        }
    }

    private static string GetSafeDestinationPath(string rootPath, string entryPath)
    {
        // The normalized root already ends in a separator. Keep Path.Combine semantics for rooted entries.
        char separator = '/';
        string combined;
        if (Path.IsPathRooted(entryPath) || entryPath.StartsWith(separator))
        {
            combined = Path.Combine(rootPath, entryPath.Replace(separator, Path.DirectorySeparatorChar));
        }
        else
        {
            combined = string.Create(rootPath.Length + entryPath.Length, (rootPath, entryPath, separator), static (buffer, state) =>
            {
                state.rootPath.AsSpan().CopyTo(buffer);
                state.entryPath.AsSpan().Replace(buffer[state.rootPath.Length..], state.separator, Path.DirectorySeparatorChar);
            });
        }

        string destinationPath = Path.GetFullPath(combined);
        StringComparison comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

        if (!destinationPath.StartsWith(rootPath, comparison))
            throw new InvalidDataException($"Archive entry path escapes the destination directory: {entryPath}");

        return destinationPath;
    }

    private static string EnsureTrailingSeparator(string path)
    {
        if (Path.EndsInDirectorySeparator(path))
            return path;

        return path + Path.DirectorySeparatorChar;
    }
}
