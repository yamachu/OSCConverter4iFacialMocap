# OSCConverter4iFacialMocap

[iFacialMocap](https://www.ifacialmocap.com/) から受け取ったフェイストラッキングデータを OSC に変換して送信するツールと、iFacialMocap のプロトコルを C# で扱うためのクライアントライブラリです。

- **Yamachu.iFacialMocap.Client**: iFacialMocap の UDP / TCP 受信とプロトコル解析を行うライブラリです。netstandard2.1 向けで、.NET と Unity の両方から利用できます。
- **OSCConverter4iFacialMocap**: 上記ライブラリを使ったコンソールアプリです。受信したデータを OSC で転送します。

## Yamachu.iFacialMocap.Client

### インストール

```sh
dotnet add package Yamachu.iFacialMocap.Client
```

### 使い方

```csharp
using Yamachu.iFacialMocap.Client;

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

// iPhoneのIPアドレスを省略するとLAN内にブロードキャストします
using IFacialMocapReceiver receiver = new FacialMocapUdpReceiver(iphoneIp: "192.168.0.10");

await receiver.RunAsync(frame =>
{
    if (frame.BlendShapes.TryGetValue("jawOpen", out var jawOpen))
    {
        Console.WriteLine($"jawOpen: {jawOpen}");
    }

    if (frame.Head is { } head)
    {
        Console.WriteLine($"head rotation: {head.RotX}, {head.RotY}, {head.RotZ}");
    }
}, cts.Token);
```

`RunAsync` はキャンセルされるまで受信を続けます。マジックワードの送信と、データが届かないときの再送はライブラリが行います。

### 受信方式

| クラス | 方式 | 待ち受けポート |
| --- | --- | --- |
| `FacialMocapUdpReceiver` | UDP | 49983 |
| `FacialMocapTcpReceiver` | TCP | 49986 |

どちらも `IFacialMocapReceiver` を実装しています。各インスタンスで `RunAsync` / `RunRawAsync` を実行できるのは1回だけです。再実行する場合は新しいインスタンスを作成してください。

### フレームの内容

`FacialMocapFrame` には次の値が入ります。

- `BlendShapes`: ARKit のブレンドシェイプ名をキーとする値の辞書
- `Head`: 頭部の回転 (度) と位置
- `RightEye` / `LeftEye`: 目の回転 (度)

`frame.ToStructured()` を使うと、ブレンドシェイプを型付きの `ArKitBlendShapes` として扱えます。

```csharp
var shapes = frame.ToStructured();
Console.WriteLine(shapes.JawOpen);
```

### データフォーマット

コンストラクタの `dataVersion` に `FacialMocapDataVersion.V2` を指定すると、iFacialMocap に v2 フォーマットを要求します。v2 ではブレンドシェイプに負の値も含まれます。パーサーは v1 / v2 のどちらも自動で判別します。

```csharp
using var receiver = new FacialMocapTcpReceiver(iphoneIp: null, dataVersion: FacialMocapDataVersion.V2);
```

### その他の API

- `RunRawAsync`: パース前のペイロード文字列をそのまま受け取ります。
- `FacialMocapParser.Parse`: ペイロード文字列を `FacialMocapFrame` に変換します。
- `FacialMocapCommandSender.SendLookForward` / `TrySendLookForward`: iFacialMocap の「Look forward」を外部から実行します。
- `IFacialMocapLogger`: 実装を渡すと、ライブラリの動作ログを受け取れます。

### Unity で使う場合の注意

`RunAsync` のコールバックは受信ループのスレッドで呼び出されます。Unity の API を操作する場合は、呼び出し側でメインスレッドに処理を移してください。

## OSCConverter4iFacialMocap

iFacialMocap から受信したデータを OSC で送信するコンソールアプリです。

```sh
dotnet run --project src/OSCConverter4iFacialMocap -- --tcp --target 127.0.0.1:9000
```

| オプション | 説明 |
| --- | --- |
| `--target <host:port>` | OSC の送信先を指定します。省略すると mDNS で OSC サービスを探索します。 |
| `--map <path.csv>` | ブレンドシェイプ名と OSC パラメータ名の対応表を指定します。省略すると同梱の `blendshapes.csv` を使います。 |
| `--iphone <ip>` | iPhone の IP アドレスを指定します。省略するとブロードキャストします。 |
| `--tcp` | UDP の代わりに TCP で受信します。 |
| `--data-version <v1\|v2>` | iFacialMocap に要求するデータフォーマットを指定します。 |
| `--look-forward` | Look forward コマンドを送信して終了します。 |
| `-h`, `--help` | ヘルプを表示します。 |

### 送信する OSC メッセージ

| アドレス | 型 | 内容 |
| --- | --- | --- |
| `/blendshape/<名前>` | int | 対応表で変換したブレンドシェイプの値 |
| `/tracking/trackers/head/position` | float × 3 | 頭部の位置 |
| `/tracking/trackers/head/rotation` | float × 3 | 頭部の回転 (Y 軸は反転) |

対応表のテンプレートは [templates](https://github.com/yamachu/OSCConverter4iFacialMocap/tree/main/templates) にあります。

## ライセンス

[MIT License](https://github.com/yamachu/OSCConverter4iFacialMocap/blob/main/LICENSE)
