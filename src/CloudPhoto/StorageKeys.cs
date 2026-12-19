using System.Text;

namespace CloudPhoto;

// Схема ключей сохраняет побайтовый порядок UTF-8 и исходный регистр.
// Каждый байт превращается в пару ASCII-символов HEX (00..FF).
internal static class StorageKeys
{
    private const string Root = "albums/";

    public static string Encode(string value) => Convert.ToHexString(Encoding.UTF8.GetBytes(value));
    public static string Decode(string hex) => new UTF8Encoding(false, true).GetString(Convert.FromHexString(hex));

    public static string AlbumPrefix(string album) => Root + Encode(album) + "/";
    public static string AlbumMarker(string album) => AlbumPrefix(album) + ".album";
    public static string PhotoPrefix(string album) => AlbumPrefix(album) + "photos/";
    public static string PhotoKey(string album, string photo) => PhotoPrefix(album) + Encode(photo);

    public static string? ReadAlbumFromMarker(string key)
    {
        if (!key.StartsWith(Root, StringComparison.Ordinal) || !key.EndsWith("/.album", StringComparison.Ordinal))
            return null;
        string hex = key[Root.Length..^"/.album".Length];
        if (hex.Length == 0 || hex.Contains('/')) return null;
        try { return Decode(hex); }
        catch (Exception ex) when (ex is FormatException or DecoderFallbackException) { return null; }
    }

    public static string? ReadPhotoFromKey(string album, string key)
    {
        string prefix = PhotoPrefix(album);
        if (!key.StartsWith(prefix, StringComparison.Ordinal)) return null;
        string hex = key[prefix.Length..];
        if (hex.Length == 0 || hex.Contains('/')) return null;
        try { return Decode(hex); }
        catch (Exception ex) when (ex is FormatException or DecoderFallbackException) { return null; }
    }

    // URL состоит из безопасных HEX-сегментов; EscapeDataString дополнительно
    // делает правило URL-кодирования явным и корректным для будущих расширений.
    public static string Url(string key) =>
        string.Join("/", key.Split('/').Select(Uri.EscapeDataString));
}
