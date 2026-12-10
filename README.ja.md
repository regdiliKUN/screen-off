[简体中文](README.md) | [English](README.en.md) | **日本語**

# ScreenOff · ワンクリック画面オフ 2.0

`ScreenOff.exe` をダブルクリックすると、入力が約 0.8 秒止まるのを待ってからディスプレイを消します。マウスを動かすかキーを押せば復帰します。

![アイコン](ScreenOff-preview.png)

## 使い方

本リポジトリの Releases から `ScreenOff-v2.0.0-portable.zip` をダウンロードし、決まったフォルダ（例：`I:\Tools\ScreenOff`）に解凍します。EXE をダブルクリックすれば動きます。EXE はアイコンを内蔵しているので、EXE だけをコピーしても使えます。

デスクトップにショートカットが欲しい場合は、PowerShell で次を実行します：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Install-Shortcut.ps1
```

インストールスクリプトはデスクトップの「一键息屏.lnk」（ワンクリック画面オフ）という名前を保ち、ターゲットを現在のフォルダの EXE に直接結び付けます。既存のショートカットは先に `%LOCALAPPDATA%\ScreenOff\Backups` にバックアップします。アプリを移動したらインストールスクリプトを再実行してください。

Windows 10 / 11 に対応し、標準の .NET Framework 4.x が必要です。プログラムは AnyCPU の単一ファイル Windows アプリで、Python、PowerShell の起動チェーン、管理者権限は不要です。PowerShell を使うのはショートカット作成、ビルド、パッケージ化のときだけです。

## 安定性の改善

- EXE から直接 Windows API を呼び出し、日常の使用から VBS → PowerShell → 動的コンパイルという起動チェーンをなくしました。
- 起動時のクリックが終わり、入力が落ち着くのを待ちます。入力が続いたり起動キーが押されたままの場合は最大 10 秒待ち、その回の画面オフを取りやめます。
- セッション内の名前付きミューテックスで重なった起動をまとめ、連続クリックによる複数の要求を減らします。
- Shell ウィンドウに `SC_MONITORPOWER` を送り、各 `SendMessageTimeout` に 1500 ミリ秒のタイムアウトを設定。全アプリへのブロードキャストでウィンドウごとの待ち時間が積み重なるのを避けます。
- Windows のディスプレイ電源通知を監視し、最初に確認できなかった場合はデスクトップウィンドウを使って最大 1 回だけ再試行します。新しい入力を検出したら再試行をやめ、ユーザーが自分で復帰させた意思を尊重します。
- システムが画面オフを確認しなかったり呼び出しに失敗したりした場合は診断を記録し、ドライバ・セッション・ポリシーの問題の特定に役立てます。

画面オフはディスプレイを消すだけで、**自分からスリープ・休止・シャットダウンはせず、電源プランも変更しません**。システムは元のプランどおりにスリープすることがあります。バックグラウンドで長時間動かしたい場合は、適切なシステムのスリープ設定を使ってください。アプリはマウスやキーボードを横取りせず、他のプログラムやデバイスからの復帰要求を無視することも保証しません。Windows のディスプレイ状態の通知は、物理モニターごとのバックライトの測定と同じではありません。

## 操作パネルとパラメータ

```powershell
.\ScreenOff.exe                    # ウィンドウなしでワンクリック画面オフ
.\ScreenOff.exe --settings         # 操作パネル（中国語）。遅延とロックを選択可
.\ScreenOff.exe --delay 5          # 5 秒後に画面オフの流れに入る
.\ScreenOff.exe --lock             # 先に PC をロックしてから画面オフ
.\ScreenOff.exe --idle-ms 1200     # 入力が落ち着くまでの時間、200–5000 ミリ秒
.\ScreenOff.exe --help
```

操作パネルのオプションはその回の実行にだけ適用されます。既定では常駐せず、サービスもインストールせず、スタートアップにも追加せず、レジストリも変更しません。

## 診断と検証

Windows の GUI プログラムはコマンドラインから起動するとすぐにプロンプトへ戻ることがあります。終了を待って結果を得たい場合は次を使います：

```powershell
$p = Start-Process .\ScreenOff.exe -ArgumentList '--self-test' -Wait -PassThru
$p.ExitCode
Get-Content "$env:LOCALAPPDATA\ScreenOff\last-report.txt"
```

| パラメータ | 動作 |
| --- | --- |
| `--diagnose` | 環境とディスプレイの状態を読むだけで、画面は消さない |
| `--self-test` | 19 項目のロジックテストと、実際に応答しないウィンドウでのタイムアウトテスト。画面は消さない |
| `--test-cycle` | 実際に画面を消して自動で復帰。Windows がオフとその後のオンを報告したときだけ合格 |
| `--report パス` | レポートを指定したファイルに保存。スペースを含むパスは引用符で囲む |

既定のレポートの場所は `%LOCALAPPDATA%\ScreenOff\last-report.txt` です。正常で確認済みの画面オフではログを書きません。レポートにはキー入力の内容は含まれず、状態・時刻・呼び出し結果だけです。`--test-cycle` はごく小さな往復のマウス移動を模擬し、8 秒の自動復帰タイマーを持つので、ロックモードとは組み合わせないでください。

終了コード：`0` は流れが正常に終わったことを示します（ユーザーの入力で取りやめた場合や、要求は送ったが状態の確認がない場合も含む）。`1` はパラメータまたは呼び出しの失敗、`2` はハードウェアのサイクルテストでオフと復帰の一連を観測できなかったことを示します。具体的な結果はレポートの `Result` とイベントを優先してください。

## ビルドと完全パッケージ

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Package.ps1
```

ビルドには Windows 付属の .NET Framework の C# コンパイラを使い、.NET SDK や NuGet のダウンロードは不要です。出力は `dist\ScreenOff.exe` です。完全な ZIP には EXE、ソース、アイコン、インストールスクリプト、ビルドスクリプト、説明、旧スクリプト、SHA256 チェックサム一覧が含まれ、既存のリポジトリの Release に公開して、リポジトリの公開範囲を保ちます。

新バージョンのソースは `src\` にあります。リポジトリに元からある `.vbs`、`.bat`、`ScreenOff.ps1`、Python のビルドスクリプトは 1.x との互換用に残しているだけで、新しいデスクトップショートカットは EXE を直接実行します。新しい開発とインストールの手順は [docs/GUIDE.md](docs/GUIDE.md)（中国語）を参照してください。

## アンインストールと巻き戻し

アプリのフォルダとデスクトップのショートカットを削除すればアンインストールできます。診断やショートカットのバックアップが作られていれば、`%LOCALAPPDATA%\ScreenOff` も削除して構いません。巻き戻したい場合は、そのフォルダの `Backups` にある元の `.lnk` をデスクトップにコピーし、「一键息屏.lnk」に名前を戻します。旧バージョンのアプリフォルダを本プログラムが削除することはありません。

## API リファレンス

- [SendMessageTimeout](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendmessagetimeoutw)
- [ディスプレイ電源状態の通知](https://learn.microsoft.com/en-us/windows/win32/power/power-setting-guids)

## ライセンス

[AGPL-3.0](LICENSE)
