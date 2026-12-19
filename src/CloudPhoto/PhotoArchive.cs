using Amazon.S3;
using Amazon.S3.Model;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace CloudPhoto;

internal sealed class PhotoArchive(IAmazonS3 s3, string bucket)
{
    public static bool IsPhotoName(string name) =>
        name.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
        name.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase);

    private async Task<List<string>> KeysAsync(string prefix)
    {
        var keys = new List<string>();
        string? continuation = null;
        do
        {
            var result = await s3.ListObjectsV2Async(new ListObjectsV2Request
            {
                BucketName = bucket,
                Prefix = prefix,
                ContinuationToken = continuation
            });
            keys.AddRange(result.S3Objects.Select(obj => obj.Key));
            continuation = result.IsTruncated ? result.NextContinuationToken : null;
        } while (continuation is not null);
        keys.Sort(StringComparer.Ordinal); // HEX-ключи сортируются в порядке исходных UTF-8 байтов.
        return keys;
    }

    private async Task<bool> ExistsAsync(string key)
    {
        try
        {
            await s3.GetObjectMetadataAsync(new GetObjectMetadataRequest
            {
                BucketName = bucket,
                Key = key
            });
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    private async Task EnsureAlbumAsync(string album)
    {
        if (!await ExistsAsync(StorageKeys.AlbumMarker(album)))
            throw new ArchiveException($"В фотоархиве нет альбома с именем {album}");
    }

    private async Task<List<string>> AlbumsAsync()
    {
        var markerKeys = (await KeysAsync("albums/"))
            .Where(k => StorageKeys.ReadAlbumFromMarker(k) is not null)
            .ToList();
        return markerKeys.Select(k => StorageKeys.ReadAlbumFromMarker(k)!).ToList();
    }

    private async Task<List<string>> PhotosAsync(string album)
    {
        var keys = await KeysAsync(StorageKeys.PhotoPrefix(album));
        return keys.Select(k => StorageKeys.ReadPhotoFromKey(album, k))
                   .Where(n => n is not null && IsPhotoName(n))
                   .Select(n => n!)
                   .ToList();
    }

    public async Task ListAsync(string? album)
    {
        if (album is null)
        {
            foreach (string name in await AlbumsAsync()) Console.WriteLine(name);
            return;
        }
        await EnsureAlbumAsync(album);
        foreach (string name in await PhotosAsync(album)) Console.WriteLine(name);
    }

    public async Task UploadAsync(string album, string directory)
    {
        if (!Directory.Exists(directory)) throw new ArchiveException($"Каталог недоступен: {directory}");
        List<string> files;
        try
        {
            files = Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly)
                .Where(path => IsPhotoName(Path.GetFileName(path)))
                .OrderBy(path => StorageKeys.Encode(Path.GetFileName(path)), StringComparer.Ordinal)
                .ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ArchiveException($"Каталог недоступен: {directory}");
        }
        if (files.Count == 0) throw new ArchiveException("В каталоге нет фотографий");

        // Маркер остаётся существовать даже после удаления последней фотографии.
        await PutTextAsync(StorageKeys.AlbumMarker(album), "", "text/plain; charset=utf-8");
        foreach (string file in files)
        {
            string name = Path.GetFileName(file);
            await s3.PutObjectAsync(new PutObjectRequest
            {
                BucketName = bucket,
                Key = StorageKeys.PhotoKey(album, name),
                FilePath = file,
                ContentType = "image/jpeg"
            });
            Console.WriteLine($"Загружено: {name}");
        }
    }

    public async Task DownloadAsync(string album, string directory)
    {
        await EnsureAlbumAsync(album);
        if (!Directory.Exists(directory)) throw new ArchiveException($"Каталог недоступен для записи: {directory}");
        // Проверяем запись даже для пустого альбома.
        string probe = Path.Combine(directory, ".cloudphoto-writecheck-" + Guid.NewGuid().ToString("N"));
        try
        {
            using (File.Create(probe)) { }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new ArchiveException($"Каталог недоступен для записи: {directory}");
        }
        finally
        {
            if (File.Exists(probe)) File.Delete(probe);
        }

        foreach (string photo in await PhotosAsync(album))
        {
            string target = Path.Combine(directory, photo);
            string temp = Path.Combine(directory, ".cloudphoto-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using var response = await s3.GetObjectAsync(new GetObjectRequest
                {
                    BucketName = bucket,
                    Key = StorageKeys.PhotoKey(album, photo)
                });
                await using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write))
                    await response.ResponseStream.CopyToAsync(stream);
                File.Move(temp, target, true);
                Console.WriteLine($"Скачано: {photo}");
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }

    public async Task DeleteAsync(string album, string? photo)
    {
        await EnsureAlbumAsync(album);
        if (photo is not null)
        {
            string key = StorageKeys.PhotoKey(album, photo);
            if (!await ExistsAsync(key))
                throw new ArchiveException($"В альбоме {album} нет фотографии с именем {photo}");
            await s3.DeleteObjectAsync(bucket, key);
            Console.WriteLine($"Удалена фотография: {photo}");
            return;
        }

        foreach (string key in await KeysAsync(StorageKeys.AlbumPrefix(album)))
            await s3.DeleteObjectAsync(bucket, key);
        Console.WriteLine($"Удалён альбом: {album}");
    }

    public async Task MakeSiteAsync()
    {
        // Публичный доступ только на чтение; публичный список объектов не разрешаем.
        await s3.PutACLAsync(new PutACLRequest
        {
            BucketName = bucket,
            CannedACL = S3CannedACL.PublicRead
        });
        await s3.PutBucketWebsiteAsync(new PutBucketWebsiteRequest
        {
            BucketName = bucket,
            WebsiteConfiguration = new WebsiteConfiguration
            {
                IndexDocumentSuffix = "index.html",
                ErrorDocument = "error.html"
            }
        });

        var albums = await AlbumsAsync();
        for (int i = 0; i < albums.Count; i++)
        {
            string html = HtmlPages.Album(albums[i], await PhotosAsync(albums[i]));
            await PutTextAsync($"album{i + 1}.html", html, "text/html; charset=utf-8");
        }

        // Очистить старые albumN.html, если альбомов стало меньше.
        foreach (string oldKey in await KeysAsync("album"))
        {
            Match match = Regex.Match(oldKey, @"^album([1-9][0-9]*)\.html$", RegexOptions.CultureInvariant);
            if (match.Success && (!int.TryParse(match.Groups[1].Value, out int number) || number > albums.Count))
                await s3.DeleteObjectAsync(bucket, oldKey);
        }

        await PutTextAsync("index.html", HtmlPages.Index(albums), "text/html; charset=utf-8");
        await PutTextAsync("error.html", HtmlPages.Error(), "text/html; charset=utf-8");
        Console.WriteLine($"Сайт опубликован. Альбомов: {albums.Count}");
    }

    private async Task PutTextAsync(string key, string text, string contentType)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(text));
        await s3.PutObjectAsync(new PutObjectRequest
        {
            BucketName = bucket,
            Key = key,
            InputStream = stream,
            ContentType = contentType
        });
    }
}
