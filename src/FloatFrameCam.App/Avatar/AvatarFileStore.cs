using System.Net.Http;
using System.Security.Cryptography;
using FloatFrameCam.Core.Settings;

namespace FloatFrameCam.App.Avatar;

internal sealed class AvatarFileStore(string folder)
{
    public const int MaximumFileBytes = 32 * 1024 * 1024;

    private static readonly HttpClient Http = new(new HttpClientHandler
    {
        UseCookies = false,
        UseDefaultCredentials = false,
        MaxAutomaticRedirections = 5
    });

    public async Task<AvatarImage> ImportFileAsync(string path, CancellationToken token)
    {
        await using var stream = File.OpenRead(path);
        return await ImportAsync(stream, Path.GetFileName(path), token);
    }

    public async Task<AvatarImage> ImportUrlAsync(string address, CancellationToken token)
    {
        if (!Uri.TryCreate(address.Trim(), UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("https" or "http") || uri.UserInfo.Length != 0)
            throw new FormatException("Expected an HTTP or HTTPS image address.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(25));
        using var response = await Http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > MaximumFileBytes)
            throw new InvalidDataException("Avatar image is larger than 32 MiB.");
        await using var stream = await response.Content.ReadAsStreamAsync(timeout.Token);
        var name = Path.GetFileName(uri.LocalPath);
        return await ImportAsync(stream, string.IsNullOrWhiteSpace(name) ? uri.Host : name, timeout.Token);
    }

    public Task<AvatarMedia> LoadAsync(AvatarImage image, CancellationToken token) => Task.Run(async () =>
    {
        byte[] bytes;
        await using (var stream = new FileStream(PathFor(image.Id), FileMode.Open, FileAccess.Read,
            FileShare.Read | FileShare.Delete, bufferSize: 65536, FileOptions.Asynchronous | FileOptions.SequentialScan))
            bytes = await ReadAsync(stream, token);
        return AvatarDecoder.Decode(bytes, token);
    }, token);

    private async Task<AvatarImage> ImportAsync(Stream stream, string name, CancellationToken token)
    {
        var bytes = await ReadAsync(stream, token).ConfigureAwait(false);
        var imageId = new Guid(SHA256.HashData(bytes).AsSpan(0, 16));
        await Task.Run(() => AvatarDecoder.Decode(bytes, token), token).ConfigureAwait(false);
        Directory.CreateDirectory(folder);
        var target = PathFor(imageId);
        var temporary = Path.Combine(folder, $"{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllBytesAsync(temporary, bytes, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            File.Move(temporary, target, overwrite: true);
        }
        finally { File.Delete(temporary); }
        return new AvatarImage(imageId, name);
    }

    private string PathFor(Guid id) => Path.Combine(folder, $"{id:N}.image");

    private static async Task<byte[]> ReadAsync(Stream stream, CancellationToken token)
    {
        if (stream.CanSeek && stream.Length > MaximumFileBytes)
            throw new InvalidDataException("Avatar image is larger than 32 MiB.");
        using var data = new MemoryStream();
        var buffer = new byte[64 * 1024];
        int read;
        while ((read = await stream.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
        {
            if (data.Length + read > MaximumFileBytes)
                throw new InvalidDataException("Avatar image is larger than 32 MiB.");
            data.Write(buffer, 0, read);
        }
        return data.ToArray();
    }
}
