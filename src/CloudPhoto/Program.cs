using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using System.Net;

namespace CloudPhoto;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        // В ТЗ проверка переменных окружения выполняется при каждом запуске.
        string? bucket = Environment.GetEnvironmentVariable("BUCKET");
        string? accessKey = Environment.GetEnvironmentVariable("AWS_ACCESS_KEY_ID");
        string? secretKey = Environment.GetEnvironmentVariable("AWS_SECRET_ACCESS_KEY");
        if (string.IsNullOrEmpty(bucket) || string.IsNullOrEmpty(accessKey) || string.IsNullOrEmpty(secretKey))
        {
            Console.Error.WriteLine("Не заданы переменные окружения");
            return 1;
        }

        if (!CommandLine.TryParse(args, out CommandOptions? options) || options is null)
        {
            Console.Error.WriteLine("Ошибка в аргументах");
            return 1;
        }

        // Endpoint и регион намеренно заданы в коде, без конфигурационного файла.
        var config = new AmazonS3Config
        {
            ServiceURL = "https://s3.yandexcloud.net",
            AuthenticationRegion = "ru-central1",
            ForcePathStyle = true
        };

        try
        {
            using var s3 = new AmazonS3Client(new BasicAWSCredentials(accessKey, secretKey), config);
            var archive = new PhotoArchive(s3, bucket);
            switch (options.Command)
            {
                case "list":
                    await archive.ListAsync(options.Album);
                    break;
                case "upload":
                    await archive.UploadAsync(options.Album!, options.Path ?? Directory.GetCurrentDirectory());
                    break;
                case "download":
                    await archive.DownloadAsync(options.Album!, options.Path ?? Directory.GetCurrentDirectory());
                    break;
                case "delete":
                    await archive.DeleteAsync(options.Album!, options.Photo);
                    break;
                case "mksite":
                    await archive.MakeSiteAsync();
                    break;
            }
            return 0;
        }
        catch (ArchiveException ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
        catch (AmazonS3Exception ex)
        {
            Console.Error.WriteLine($"Ошибка Object Storage ({(int)ex.StatusCode}): {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            // Любая непредвиденная ошибка также должна возвращать exit status 1.
            Console.Error.WriteLine($"Ошибка: {ex.Message}");
            return 1;
        }
    }
}

internal sealed class ArchiveException(string message) : Exception(message);

internal sealed record CommandOptions(string Command, string? Album, string? Path, string? Photo);

internal static class CommandLine
{
    public static bool TryParse(string[] args, out CommandOptions? options)
    {
        options = null;
        if (args.Length == 0) return false;
        string command = args[0];
        if (command is not ("list" or "upload" or "download" or "delete" or "mksite")) return false;
        if (command == "mksite")
        {
            if (args.Length != 1) return false;
            options = new CommandOptions(command, null, null, null);
            return true;
        }

        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        if ((args.Length - 1) % 2 != 0) return false;
        for (int i = 1; i < args.Length; i += 2)
        {
            string option = args[i];
            string value = args[i + 1];
            bool allowed = option == "--album" ||
                           ((command == "upload" || command == "download") && option == "--path") ||
                           (command == "delete" && option == "--photo");
            if (!allowed || value.Length == 0 || !values.TryAdd(option, value)) return false;
        }

        string? album = values.GetValueOrDefault("--album");
        if ((command == "upload" || command == "download" || command == "delete") && !IsValidName(album)) return false;
        if (album is not null && !IsValidName(album)) return false;

        string? photo = values.GetValueOrDefault("--photo");
        if (photo is not null && (!IsValidName(photo) || !PhotoArchive.IsPhotoName(photo))) return false;

        options = new CommandOptions(command, album, values.GetValueOrDefault("--path"), photo);
        return true;
    }

    private static bool IsValidName(string? value) =>
        value is { Length: > 0 } && !value.Contains('/') && !value.Contains('\0');
}
