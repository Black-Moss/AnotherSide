using System.Text.Json;
using System.Text.Json.Serialization;
using AnotherSide.Models;

namespace AnotherSide.Services;

// 设置管理服务
public static class SettingsService
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AnotherSide",
        "settings.json"
    );
    
    private static readonly JsonSerializerOptions _options = new()
    {
        AllowDuplicateProperties = false,
        AllowOutOfOrderMetadataProperties = false,
        AllowTrailingCommas = false,
        DefaultBufferSize = 0,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        DictionaryKeyPolicy = null,
        Encoder = null,
        IgnoreReadOnlyFields = false,
        IgnoreReadOnlyProperties = false,
        IncludeFields = false,
        MaxDepth = 0,
        NewLine = "",
        NumberHandling = JsonNumberHandling.Strict,
        PreferredObjectCreationHandling = JsonObjectCreationHandling.Replace,
        PropertyNameCaseInsensitive = false,
        PropertyNamingPolicy = null,
        ReadCommentHandling = JsonCommentHandling.Disallow,
        ReferenceHandler = null,
        RespectNullableAnnotations = false,
        RespectRequiredConstructorParameters = false,
        TypeInfoResolver = null,
        UnknownTypeHandling = JsonUnknownTypeHandling.JsonElement,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip,
        WriteIndented = true,
        IndentCharacter = '\0',
        IndentSize = 0
    };

    // 加载设置
    public static SnapSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<SnapSettings>(json) ?? new SnapSettings();
            }
        }
        catch
        {
            // ignored
        }

        return new SnapSettings();
    }

    // 保存设置
    public static void Save(SnapSettings settings)
    {
        try
        {
            var directory = Path.GetDirectoryName(SettingsPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory)) Directory.CreateDirectory(directory);

            var json = JsonSerializer.Serialize(settings, _options);
            File.WriteAllText(SettingsPath, json);
        }
        catch
        {
            // ignored
        }
    }
}