# Raytap（Meltype Android 個人用Fork）

Raytapは、AoneSenbongi氏のMeltype Androidを基にした個人用Forkです。
公式版と共存できるよう、アプリIDは `jp.gabriel2656.raytap`、表示名はRaytapにしています。
変換エンジン（Mozc）と端末内AI（zenz）は公式版と同じ構成で、入力は端末内で処理します。

## 公式版との違い（第1段階）

- アプリ名・アプリID・ランチャーアイコンをRaytap用に変更。
- 公式版への更新確認と更新通知（Firebase Cloud Messaging）を無効化。
  - `UpdateActivity.cs` と `UpdateNotifications.cs` は削除せず、csprojの
    `<Compile Remove>` でコンパイル対象から外しています。本家更新を取り込む際の
    競合を小さくするためです。設定画面の「アプリを更新」「更新通知」UIも外しています。
  - Firebaseのパッケージ参照、`google-services.json` の取り込み、Firebase通知の
    アセット同梱も外しています（ファイル自体はリポジトリに残っています）。
- 権限 `INTERNET` / `REQUEST_INSTALL_PACKAGES` / `POST_NOTIFICATIONS` を削除。
  ワークフローでは完成APKの権限一覧を検査し、これらが混入したら失敗させます。
- 端末内AIのzenzを最初から同梱（下記）。

## GitHub Actionsビルド

`.github/workflows/android-prototype.yml`（表示名: Raytap Android (zenz bundled)）が、
`raytap` ブランチへのpushと手動実行で次を行います。

1. Mozc（固定リビジョン）のJNIライブラリと辞書をビルド（キャッシュあり）。
2. zenzネイティブライブラリをarm64-v8a / x86_64向けにビルド（キャッシュあり）。
   - llama.cppはazooKey/llama.cppのcommit
     `10131b23ee0dbd9d03dfc618cec9fe3402919277`（b4846）に固定。
   - Android NDKはr27d（`27.2.12479018`）。ビルドフラグは
     `android/zenz-native/Build-Android.ps1` と同じものをbashで実行します
     （.ps1はWindowsローカル用にそのまま残しています）。
3. zenzモデルをHugging Faceの固定リビジョンから取得し、SHA256を照合して同梱。
   - 取得元: `Miwa-Keita/zenz-v3.2-small-gguf` revision
     `c67e03e07d215c869f591b274c1631170d3e11fe` の `ggml-model-Q5_K_M.gguf`
   - SHA256: `29c223d4c23327b80fd13ebb5ab2555057a46317997d5da391584ffbef0db673`
     （`android/zenz-native/licenses/ZENZ-NOTICE.txt` の固定値と一致）
4. ユニットテスト、APKビルド、JNI検査、APK内容検査（モデル・両ABIのzenzライブラリ・
   Firebase不在・禁止権限不在）を行い、`Raytap.apk` をArtifactへ出します。
5. Androidエミュレーターで自己診断、キーボードUI試験、zenz自己診断を実行します。

バージョンコードは `1000 + ワークフロー実行番号`、表示バージョンは
`1.4.2-raytap.<実行番号>` になり、Raytap同士で上書き更新できます。

## 署名

次のGitHub Secretsが登録されていれば、その鍵で署名します。
未登録の場合はデバッグ署名でビルドが通ります（その場合、署名が変わるため
後から本鍵へ切り替えると再インストールが必要になります）。

- `RAYTAP_KEYSTORE_BASE64`: keystoreファイルのbase64
- `RAYTAP_KEYSTORE_PASSWORD`: keystoreのパスワード
- `RAYTAP_KEY_ALIAS`: 鍵のエイリアス
- `RAYTAP_KEY_PASSWORD`: 鍵のパスワード

鍵の作成例（手元のPCで実行し、keystoreとパスワードは安全な場所へ保管してください）:

```sh
keytool -genkeypair -keystore raytap.keystore -alias raytap -keyalg RSA -keysize 2048 -validity 10000
base64 -w0 raytap.keystore   # 出力を RAYTAP_KEYSTORE_BASE64 へ登録
```

## アイコン

ランチャーアイコンPNGは、テキスト経由のpushでも運べるよう
`android/Meltype.Android/raytap-icon.png.b64`（base64テキスト）として置いています。
ワークフローとcsprojの `DecodeRaytapIcon` ターゲットが、ビルド前に
`Resources/drawable-nodpi/ic_raytap_launcher.png` へデコードします
（PNG自体は `.gitignore` 対象）。手動で復元する場合は次を実行してください。

```sh
mkdir -p android/Meltype.Android/Resources/drawable-nodpi
base64 --decode android/Meltype.Android/raytap-icon.png.b64 \
  > android/Meltype.Android/Resources/drawable-nodpi/ic_raytap_launcher.png
```

## 本家更新の取り込み

- `main` は本家追従用、`raytap` がRaytapの変更ブランチです。
- Raytapの変更は、アプリID・表示名・アイコン・ワークフロー・更新/Firebase無効化に
  寄せてあります。競合しやすいのは `MainActivity.cs`（更新UIの削除）と
  `.github/workflows/android-prototype.yml` です。

- Actionsを有効化した直後の初回ビルドは、`raytap` へのpushで起動します。

- 2026-12-31: 署名用Secret登録済み。以後は固定署名で上書き更新できる。
