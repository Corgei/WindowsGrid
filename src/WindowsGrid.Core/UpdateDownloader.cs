using System.Buffers;
using System.Security.Cryptography;

namespace WindowsGrid.Core;

/// <summary>Downloads the program file of a release and checks that it arrived unchanged.</summary>
/// <param name="stallTimeout">Gives up when no data arrives for this long.</param>
public sealed class UpdateDownloader(HttpClient http, TimeSpan stallTimeout)
{
    /// <summary>Writes the file to <paramref name="path"/>. After any failure nothing is left there.</summary>
    /// <param name="progress">Receives the finished part, from 0 to 1.</param>
    /// <exception cref="InvalidDataException">The size or the checksum is wrong.</exception>
    /// <exception cref="HttpRequestException">The server or the connection failed.</exception>
    /// <exception cref="TimeoutException">No data arrived for too long.</exception>
    public async Task DownloadAsync(
        UpdateFile file, string path, IProgress<double>? progress = null, CancellationToken cancel = default)
    {
        try
        {
            await CopyAsync(file, path, progress, cancel).ConfigureAwait(false);
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }

    private async Task CopyAsync(UpdateFile file, string path, IProgress<double>? progress, CancellationToken cancel)
    {
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        stall.CancelAfter(stallTimeout);
        byte[] buffer = ArrayPool<byte>.Shared.Rent(128 * 1024);
        try
        {
            using var response = await http
                .GetAsync(file.Address, HttpCompletionOption.ResponseHeadersRead, stall.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            await using var source = await response.Content.ReadAsStreamAsync(stall.Token).ConfigureAwait(false);
            await using var target = File.Create(path);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

            long total = 0;
            int read;
            while ((read = await source.ReadAsync(buffer, stall.Token).ConfigureAwait(false)) > 0)
            {
                stall.CancelAfter(stallTimeout);
                total += read;
                if (total > file.Size)
                    throw new InvalidDataException("The download is larger than the published file.");
                hash.AppendData(buffer, 0, read);
                await target.WriteAsync(buffer.AsMemory(0, read), cancel).ConfigureAwait(false);
                progress?.Report((double)total / file.Size);
            }
            if (total != file.Size)
                throw new InvalidDataException("The download is incomplete.");
            if (!hash.GetHashAndReset().AsSpan().SequenceEqual(Convert.FromHexString(file.Sha256)))
                throw new InvalidDataException("The checksum of the download is wrong.");
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw new TimeoutException("The server stopped sending data.");
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
