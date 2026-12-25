using System.Text.Json;
using System.Text.Json.Serialization;

namespace AowVN.GamePatcher;

/// Một mục trong patches.json. Mỗi mục là một thao tác vá nhỏ, có thể kiểm trước khi áp.
public sealed class PatchSpec
{
    /// Mã ngắn, ví dụ "coop-hien-mac-dinh".
    [JsonPropertyName("ma")] public string Id { get; set; } = "";
    [JsonPropertyName("mo_ta")] public string Description { get; set; } = "";
    /// tra_ve_bool | thay_chuoi | chep_tai_nguyen
    [JsonPropertyName("loai")] public string Kind { get; set; } = "";
    /// true: tên lớp/hàm đã đối chiếu với file game thật; false: còn là dự kiến.
    [JsonPropertyName("da_xac_minh")] public bool Verified { get; set; }
    /// Bắt buộc: nếu không tìm thấy đích thì dừng cả lượt vá (không ghi gì).
    [JsonPropertyName("bat_buoc")] public bool Required { get; set; }

    // tra_ve_bool, thay_chuoi
    [JsonPropertyName("lop")] public string? Type { get; set; }
    [JsonPropertyName("ham")] public string? Method { get; set; }
    [JsonPropertyName("gia_tri")] public bool? BoolValue { get; set; }
    [JsonPropertyName("chuoi_cu")] public string? OldString { get; set; }
    [JsonPropertyName("chuoi_moi")] public string? NewString { get; set; }

    // chep_tai_nguyen (đường dẫn tương đối so với thư mục Content)
    [JsonPropertyName("tu")] public string? From { get; set; }
    [JsonPropertyName("den")] public string? To { get; set; }

    public static List<PatchSpec> Load(string path)
    {
        var list = JsonSerializer.Deserialize<List<PatchSpec>>(File.ReadAllText(path),
            new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        return list ?? throw new InvalidDataException("patches.json rỗng");
    }
}
