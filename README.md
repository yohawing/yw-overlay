# yw-overlay

デスクトップ常駐型の GPU / CPU / メモリ メトリクスオーバーレイ。WPF + .NET 8 製。

NVIDIA GPU の使用率と VRAM、CPU 使用率と物理メモリを、クリック透過のレイヤードウィンドウでデスクトップ上 (または最前面) に常時表示します。

![preview](docs/preview.png)

## 機能

- **GPU 使用率 / VRAM** (NVML 直接参照)
- **CPU 使用率 / 物理メモリ** (`GetSystemTimes` + `GlobalMemoryStatusEx`)
- **クリック透過** — 下のウィンドウ操作を一切邪魔しない
- **表示モード切替**
  - デスクトップの上 (他ウィンドウの背面、Wallpaper Engine 風)
  - 常に最前面
- **レイアウト切替** — GPU / CPU を分離パネルで横並び、または 1 パネルにマージ
- **メトリクス表示の有効/無効** — GPU+VRAM / CPU+メモリ をグループ単位でオン/オフ
- **GPU プロセス一覧ポップアップ** — ホバーで上位 10 プロセスの専有 VRAM を表示
- **タスクトレイ常駐** — 設定ダイアログ・再配置・終了

## 動作要件

- Windows 10 / 11 (x64)
- .NET 8 Desktop Runtime
- NVIDIA GPU + ドライバー (NVML 経由で `nvml.dll` を参照)

## ビルド

```sh
dotnet build yw-overlay.sln -c Release
```

出力: `src/yw-overlay/bin/Release/net8.0-windows/yw-overlay.exe`

単一実行ファイル発行:

```sh
dotnet publish src/yw-overlay/yw-overlay.csproj -c Release -r win-x64 --self-contained false
```

## 設定の保存場所

`%AppData%/yw-overlay/settings.json`

## プロジェクト構成

```
src/yw-overlay/
├── App.xaml(.cs)              アプリ起動・トレイアイコン・DI 配線
├── Controls/                  カスタムコントロール (メトリクスグラフ等)
├── Interop/                   Win32 / NVML / WorkerW P/Invoke
├── Models/                    AppSettings / GpuProcessInfo
├── Services/                  GPU/CPU/メモリ取得・設定永続化・デスクトップ埋め込み
├── ViewModels/                MVVM (CommunityToolkit.Mvvm)
└── Views/                     OverlayWindow / SettingsWindow / ProcessPopup
```

## 既知の制約

- NVIDIA GPU 専用 (AMD / Intel GPU は未対応)
- WPF + .NET 8 構成のため、常駐メモリ ~190 MB / 定常 CPU ~2.5% (1 コア) と
  常駐ガジェットとしては重め。Direct2D ネイティブへの書き直しを検討中
  (詳細は [TODO.md](TODO.md))

## ライセンス

[MIT License](LICENSE)
