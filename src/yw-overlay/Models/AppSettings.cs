namespace YwOverlay.Models;

public sealed class AppSettings
{
    /// <summary>
    /// true: 常に最前面表示。false: デスクトップ上 (他ウィンドウの背面に隠れる)。
    /// いずれもクリック透過。
    /// </summary>
    public bool AlwaysOnTop { get; set; }

    /// <summary>GPU + VRAM パネル</summary>
    public bool ShowGpu { get; set; } = true;

    /// <summary>CPU + メモリ パネル</summary>
    public bool ShowSystem { get; set; } = true;

    /// <summary>
    /// true: 全メトリクスを 1 パネルにマージ表示。false: 分離 (グループごとに横並び)。
    /// </summary>
    public bool Merged { get; set; }
}
