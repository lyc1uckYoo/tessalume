using System.Buffers;
using System.Security.Cryptography;
using Tessalume.Core.Updates.Delta;

namespace Tessalume.Core.Updates;

public sealed partial class ReleaseUpdateClient
{
    public async Task<string> DownloadAsync(
        ReleaseUpdate release,
        IProgress<UpdateDownloadProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        ArgumentNullException.ThrowIfNull(release);
        Directory.CreateDirectory(_downloadDirectory);
        if (release.UsesDelta)
        {
            try
            {
                return await DownloadAndApplyDeltaAsync(release, progress, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                cancellationToken.ThrowIfCancellationRequested();
                progress?.Report(new UpdateDownloadProgress(
                    0,
                    release.DownloadSize,
                    UpdateDownloadPhase.FallingBackToFull, Reason: ex.Message));
            }
        }

        return await DownloadFullAsync(release, progress, cancellationToken);
    }

    private async Task<string> DownloadAndApplyDeltaAsync(
        ReleaseUpdate release,
        IProgress<UpdateDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        var basis = _currentExecutablePath;
        var hash = await BinaryDeltaCodec.ComputeSha256Async(basis, cancellationToken);
        var destination = GetExecutableDestination(release);
        var scratch = Directory.CreateDirectory(Path.Combine(_downloadDirectory, Guid.NewGuid().ToString("N")));
        var patch = Path.Combine(scratch.FullName, "patch.delta");
        long offset = 0;
        var total = release.PreferredDownloadSize;
        try
        {
            for (var i = 0; i < release.Steps.Count; i++)
            {
                var step = release.Steps[i];
                var delta = step.Asset;
                if (!string.Equals(hash, delta.FromSha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"v{delta.FromVersion} 与增量包基线不一致。");

                var output = Path.Combine(scratch.FullName, $"{i}.tmp");
                var part = new StepProgress(progress, offset, total, i + 1, release.Steps.Count);
                await DownloadVerifiedAssetAsync(
                    delta.DownloadUri, delta.DownloadSize, delta.Sha256, MaximumDeltaBytes,
                    patch, UpdateDownloadPhase.DownloadingDelta, part, cancellationToken);
                part.Report(new(delta.DownloadSize, delta.DownloadSize, UpdateDownloadPhase.ApplyingDelta));
                await BinaryDeltaCodec.ApplyAsync(basis, patch, output, cancellationToken);
                hash = await BinaryDeltaCodec.ComputeSha256Async(output, cancellationToken);
                if (new FileInfo(output).Length != step.Size || !string.Equals(hash, step.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"v{step.Version} 增量重建校验失败。");
                if (i > 0) File.Delete(basis);
                basis = output;
                offset += delta.DownloadSize;
            }
            cancellationToken.ThrowIfCancellationRequested();
            if (new FileInfo(basis).Length != release.DownloadSize || !string.Equals(hash, release.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("增量更新目标校验失败。");
            File.Move(basis, destination, overwrite: true);
            return destination;
        }
        finally
        {
            // A locked temporary file must not trigger another download after a valid reconstruction.
            try { scratch.Delete(recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private sealed class StepProgress(IProgress<UpdateDownloadProgress>? progress, long offset,
        long total, int index, int count) : IProgress<UpdateDownloadProgress>
    {
        public void Report(UpdateDownloadProgress value) =>
            progress?.Report(new(offset + value.BytesReceived, total, value.Phase, index, count));
    }

    private Task<string> DownloadFullAsync(
        ReleaseUpdate release,
        IProgress<UpdateDownloadProgress>? progress,
        CancellationToken cancellationToken) =>
        DownloadVerifiedAssetAsync(
            release.DownloadUri,
            release.DownloadSize,
            release.Sha256,
            MaximumExecutableBytes,
            GetExecutableDestination(release),
            UpdateDownloadPhase.DownloadingFull,
            progress,
            cancellationToken);

    private async Task<string> DownloadVerifiedAssetAsync(
        Uri uri,
        long declaredSize,
        string expectedSha256,
        long maximumBytes,
        string destination,
        UpdateDownloadPhase phase,
        IProgress<UpdateDownloadProgress>? progress,
        CancellationToken cancellationToken)
    {
        if (declaredSize <= 0 || declaredSize > maximumBytes || !IsValidSha256(expectedSha256))
        {
            throw new InvalidDataException("更新资产大小或 SHA-256 无效。");
        }

        var partial = destination + ".partial";
        File.Delete(partial);
        try
        {
            using var request = CreateRequest(uri);
            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            response.EnsureSuccessStatusCode();
            var contentLength = response.Content.Headers.ContentLength ?? declaredSize;
            if (contentLength != declaredSize)
            {
                throw new InvalidDataException("服务器返回的更新资产大小无效或超出安全限制。");
            }

            await using var input = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = ArrayPool<byte>.Shared.Rent(128 * 1024);
            long received = 0;
            try
            {
                await using var output = new FileStream(
                    partial,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    128 * 1024,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);
                while (true)
                {
                    var read = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
                    if (read == 0) break;
                    received += read;
                    if (received > declaredSize)
                    {
                        throw new InvalidDataException("更新资产超过安全大小限制。");
                    }

                    hash.AppendData(buffer, 0, read);
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
                    progress?.Report(new UpdateDownloadProgress(received, contentLength, phase));
                }
                await output.FlushAsync(cancellationToken);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }

            if (received != declaredSize)
            {
                throw new InvalidDataException("下载资产的实际大小与发布清单不一致。");
            }
            var actualHash = Convert.ToHexString(hash.GetHashAndReset());
            if (!string.Equals(actualHash, expectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("更新资产的 SHA-256 校验失败，已拒绝安装。");
            }

            File.Move(partial, destination, overwrite: true);
            progress?.Report(new UpdateDownloadProgress(received, contentLength, phase));
            return destination;
        }
        catch
        {
            TryDeleteTemporaryFile(partial);
            throw;
        }
    }

    private string GetExecutableDestination(ReleaseUpdate release) =>
        Path.Combine(_downloadDirectory, $"Tessalume-{release.Version}.exe.download");

    private static void TryDeleteTemporaryFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
