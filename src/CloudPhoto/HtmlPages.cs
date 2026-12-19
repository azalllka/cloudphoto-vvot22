using System.Net;
using System.Text;

namespace CloudPhoto;

internal static class HtmlPages
{
    private static string Escape(string value) => WebUtility.HtmlEncode(value);

    public static string Index(IReadOnlyList<string> albums)
    {
        var html = new StringBuilder();
        html.AppendLine("<!doctype html>");
        html.AppendLine("<html><head><meta charset=\"utf-8\"><title>Фотоархив</title></head><body>");
        html.AppendLine("<h1>Фотоархив</h1>");
        if (albums.Count == 0)
        {
            html.AppendLine("<p>Фотоархив пустой.</p>");
        }
        else
        {
            html.AppendLine("<ul>");
            for (int i = 0; i < albums.Count; i++)
                html.AppendLine($"<li><a href=\"album{i + 1}.html\">{Escape(albums[i])}</a></li>");
            html.AppendLine("</ul>");
        }
        html.AppendLine("</body></html>");
        return html.ToString();
    }

    public static string Album(string album, IReadOnlyList<string> photoNames)
    {
        string safeAlbum = Escape(album);
        var html = new StringBuilder();
        html.AppendLine("<!doctype html>");
        html.AppendLine("<html><head><meta charset=\"utf-8\">");
        html.AppendLine($"<title>Фотоальбом &quot;{safeAlbum}&quot;</title>");
        if (photoNames.Count != 0)
        {
            html.AppendLine("<link rel=\"stylesheet\" type=\"text/css\" href=\"https://cdnjs.cloudflare.com/ajax/libs/galleria/1.6.1/themes/classic/galleria.classic.min.css\" />");
            html.AppendLine("<style>.galleria{ width: 960px; max-width: 100%; height: 540px; background: #000 }</style>");
            html.AppendLine("<script src=\"https://ajax.googleapis.com/ajax/libs/jquery/3.6.0/jquery.min.js\"></script>");
            html.AppendLine("<script src=\"https://cdnjs.cloudflare.com/ajax/libs/galleria/1.6.1/galleria.min.js\"></script>");
            html.AppendLine("<script src=\"https://cdnjs.cloudflare.com/ajax/libs/galleria/1.6.1/themes/classic/galleria.classic.min.js\"></script>");
        }
        html.AppendLine("</head><body>");
        html.AppendLine($"<h1>Фотоальбом &quot;{safeAlbum}&quot;</h1>");
        if (photoNames.Count == 0)
        {
            html.AppendLine("<p>Фотоальбом пустой.</p>");
        }
        else
        {
            html.AppendLine("<div class=\"galleria\">");
            foreach (string photo in photoNames)
            {
                string key = StorageKeys.PhotoKey(album, photo);
                html.AppendLine($"<img src=\"{Escape(StorageKeys.Url(key))}\" data-title=\"{Escape(photo)}\">");
            }
            html.AppendLine("</div>");
        }
        html.AppendLine("<p>Вернуться на <a href=\"index.html\">главную страницу</a> фотоархива</p>");
        if (photoNames.Count != 0)
            html.AppendLine("<script>(function() { Galleria.run('.galleria'); }());</script>");
        html.AppendLine("</body></html>");
        return html.ToString();
    }

    public static string Error() => """
        <!doctype html>
        <html>
        <head><meta charset="utf-8"><title>Фотоархив</title></head>
        <body>
        <h1>Ошибка</h1>
        <p>Ошибка при доступе к фотоархиву. Вернитесь на <a href="index.html">главную страницу</a> фотоархива.</p>
        </body></html>
        """;
}
