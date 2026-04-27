# TODO

## Direct2D 移植 (将来案)

WPF + .NET 8 構成だと常駐メモリ ~190 MB / 定常 CPU ~2.5% (1 コア)。
常駐ガジェット用途としては重いので、Direct2D ネイティブへの書き直しを検討中 (2026-04-27 時点でアイデア段階)。

### 想定削減幅

| 構成 | メモリ目安 |
|---|---|
| 現状 WPF + .NET 8 | ~190 MB |
| C# + NativeAOT + Win32/Direct2D 直書き | 10-20 MB |
| Rust + windows-rs + Direct2D | 5-10 MB |
| C++ + Win32 + Direct2D | 3-8 MB |

### 移植時に再実装が必要な機能

- NVML ポーリング (GPU 使用率 / VRAM)
- CPU 使用率取得 (`GetSystemTimes` 推奨。現行 `PerformanceCounter` は重い)
- 物理メモリ取得 (`GlobalMemoryStatusEx`)
- クリック透過のレイヤードウィンドウ
- Topmost / デスクトップ上の切替
- ホバーで GPU プロセスポップアップ表示
- システムトレイアイコン (3 本バー)
- 設定 JSON 永続化 (`%AppData%/yw-overlay/settings.json`)
- 3 パネル横並び / マージレイアウト切替
- メトリクスのグループ単位 (GPU+VRAM / CPU+メモリ) 表示切替

### 参考

- Rainmeter (C++ + Direct2D, 常駐 ~15 MB)
