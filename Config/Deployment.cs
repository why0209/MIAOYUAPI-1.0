using MySqlConnector;
using System.Net;
using System.Text.Json;

namespace WebApplicationAPI;

internal static class Deployment
{
    private static Dictionary<string, string> settings = new(StringComparer.OrdinalIgnoreCase);
    private static readonly string[] UrlKeys = [
        "ChartUrl", "TipsUrl", "GatewayUrl", "MusicUrl",
        "DouyinUrl", "DouyinBackupUrl", "ShortUrl", "RedBookUrl"
    ];

    public static string Value(string key) =>
        Environment.GetEnvironmentVariable("WEBAPI_" + key.ToUpperInvariant())
        ?? settings.GetValueOrDefault(key) ?? string.Empty;

    public static string Required(string key) =>
        !string.IsNullOrWhiteSpace(Value(key)) ? Value(key)
        : throw new InvalidOperationException($"缺少配置项 {key}");

    public static string BindAddress => Value("BindAddress") is { Length: > 0 } ip ? ip : "127.0.0.1";

    public static int MaxListenCount { get; private set; } = 5;
    public static bool DownloadGifts { get; private set; }

    public static bool TryLoad()
    {
        try
        {
            if (File.Exists(CreatJson.ConfigName))
                settings = new(JsonSerializer.Deserialize<Dictionary<string, string>>(
                    File.ReadAllText(CreatJson.ConfigName)) ?? throw new JsonException(), StringComparer.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine("无法读取 Config.json，请核对权限、JSON 格式及字段类型，所有值须为字符串。");
            return false;
        }

        List<string> errors = [];
        foreach (string key in new[] { "MySQL", "MySQLLivingData" })
            if (string.IsNullOrWhiteSpace(Value(key))) errors.Add($"缺少 {key}");

        int maxListeners = 5;
        if (Value("MaxListenCount").Length > 0 &&
            (!int.TryParse(Value("MaxListenCount"), out maxListeners) || maxListeners < 1))
            errors.Add("MaxListenCount 须为正整数");
        bool downloadGifts = false;
        if (Value("DownloadGifts").Length > 0 && !bool.TryParse(Value("DownloadGifts"), out downloadGifts))
            errors.Add("DownloadGifts 须为 true 或 false");

        if (!IPAddress.TryParse(BindAddress, out var address) ||
            address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
            errors.Add("BindAddress 须为 IPv4 地址");
        ushort port = 5187;
        if (Value("Host").Length > 0 && (!ushort.TryParse(Value("Host"), out port) || port == 0))
            errors.Add("Host 须为 1 到 65535 的端口号");
        if (Value("ImgMemory").Length > 0 && (!int.TryParse(Value("ImgMemory"), out var mb) || mb < 1))
            errors.Add("ImgMemory 须为正整数或留空");
        foreach (var key in UrlKeys)
        {
            string raw = Value(key);
            if (raw.Length == 0) continue;
            if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri) ||
                !(uri.Scheme == "https" || (uri.Scheme == "http" && uri.IsLoopback)) ||
                uri.UserInfo.Length > 0 || uri.Fragment.Length > 0 || uri.Query.Length > 0)
                errors.Add($"{key} 需要 HTTPS 地址或本机 HTTP 地址，不能包含凭据、查询参数或片段");
        }
        foreach (var key in new[] { "MySQL", "MySQLLivingData" })
        {
            if (Value(key).Length == 0) continue;
            try
            {
                var fields = new MySqlConnectionStringBuilder(Value(key));
                if (!fields.ContainsKey("Server") || string.IsNullOrWhiteSpace(fields.Server) || string.IsNullOrWhiteSpace(fields.Database))
                    errors.Add($"{key} 须包含 Server 和 Database");
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException or NotSupportedException) { errors.Add($"{key} 连接串格式有误"); }
        }
        if (errors.Count > 0)
        {
            foreach (var message in errors) Console.Error.WriteLine(message);
            Console.Error.WriteLine("请复制 Config.example.json 为 Config.json 并填写，或设置 WEBAPI_ 环境变量。");
            return false;
        }

        MaxListenCount = maxListeners;
        DownloadGifts = downloadGifts;
        Config.Host = port.ToString();
        Config.APIKey = Value("APIKey");
        Config.MySQL = Value("MySQL");
        Config.MySQLLivingData = Value("MySQLLivingData");
        Config.PHPProxy = Value("PHPProxy");
        Config.Redis = Value("Redis");
        Config.ImgMemory = Value("ImgMemory");
        Config.Quest = Value("Quest");
        Config.DouyinPush = Value("Douyin");
        return true;
    }
}
