# StSValoMod

![StSValoMod — VALORANT × SLAY THE SPIRE 2](docs/media/hero-v10.jpg)

『Slay the Spire 2』に『VALORANT』のジェット、チェンバー、フェイドを追加する非公式Modです。3人のエージェントは、クレジットで武器を購入するバイフェーズと、専用カットイン付きのアルティメットに加えて、それぞれ異なる戦い方を持ちます。

**StSValoModは非営利のファンプロジェクトです。Mod本体とすべての更新版を無料で配布します。**

> Riot GamesはStSValoModを公式に承認・支援していません。本Modは、Riot Gamesや『VALORANT』の制作・運営に携わる関係者の見解を示すものではありません。VALORANTおよびRiot Gamesは、Riot Games, Inc.の商標または登録商標です。VALORANT © Riot Games, Inc.
>
> StSValoMod was created under Riot Games' "Legal Jibber Jabber" policy using assets owned by Riot Games. Riot Games does not endorse or sponsor this project.
>
> [Riot Gamesのファン向けガイドライン（日本語）](https://www.riotgames.com/ja/legal) · [Legal Jibber Jabber (English)](https://www.riotgames.com/en/legal)

## ハイライト

[![ハイライト動画](docs/media/highlight-poster.jpg)](docs/media/highlight.mp4)

[ハイライト動画を見る（MP4）](docs/media/highlight.mp4)

## このModで遊べること

- **ジェット**: 滞空で攻撃力を高め、クナイで攻めるデュエリスト。
- **チェンバー**: 特注武器を保留して次のターンに自動でプレイし、迎撃で敵の攻撃に先制する。
- **フェイド**: 手札の悪夢を解呪し、痕跡と侵食で敵を仕留める。
- **バイフェーズ**: 戦闘ごとにクレジットで武器を購入し、その戦闘だけ武器効果を得る。
- **アルティメット**: ポイントが貯まると専用カットインとともに切り札カードを獲得する。
- **専用レリック**: 各エージェント6種ずつ、合計18種のレリックが手札と戦い方を変える。

## かんたん導入（Steam版のWindows・Linux）

ゲームを終了し、使っているOSのコマンドを1行コピーして実行してください。[最新版のZIP](https://github.com/sota411/StSValoMod/releases/latest/download/StSValoMod.zip) のダウンロードから、Steamのゲームフォルダーへの配置まで自動で進みます。

**v0.1.0 を導入済みの方も、以下のコマンドを一度だけ実行してください。** 以降はModの起動時にGitHubで新版を確認し、新版があればバックグラウンドでダウンロードします。SHA-256を照合し、ゲーム終了後に更新するので、次の起動から新版を遊べます。通信に失敗した場合は今の版で遊べます。

自動更新を止めるには、ゲームフォルダーの `mods/StSValoMod/.auto-update` を削除してください。手動でファイルを配置しただけの場合、自動更新は無効です。

**Windows** では、PowerShellを開いて実行します。

```powershell
Invoke-RestMethod -UseBasicParsing https://raw.githubusercontent.com/sota411/StSValoMod/551f79e206d05859f55f33959703609d111d8bb7/scripts/quick-install.ps1 | Invoke-Expression
```

**Linux** では、ターミナルで実行します（Bash、curl、sha256sum、unzip、Python 3、pgrepが必要です）。

```bash
(script=$(curl -fsSL https://raw.githubusercontent.com/sota411/StSValoMod/551f79e206d05859f55f33959703609d111d8bb7/scripts/quick-install.sh) && bash -c "$script")
```

- **BaseLibのページが開いたら**「サブスクライブ」を押してください。ダウンロードが終わると、インストールが自動で再開します。
- **「完了しました」と表示されたら**、Steamからゲームを起動します。キャラクターが表示されない場合は「Mods」で `BaseLib` と `StSValoMod` を有効にしてゲームを再起動してください。

既存のゲーム設定を更新する際は、元の設定を `settings.save.installer-backup` に保存します。

## 手動で導入する場合（Steam版のWindows・Linux）

1. ゲームを終了し、Steamワークショップで [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) をサブスクライブします。
2. 配布用ZIPを展開します。
3. Steamのライブラリでゲームを右クリックし、「管理 → ローカルファイルを閲覧」を開きます。`mods` フォルダーに、展開した `StSValoMod` フォルダーを入れます。`mods` がなければ作成します。
4. ゲームを起動し、Mod管理画面で `BaseLib` と `StSValoMod` を有効にします。再起動後、キャラクター選択画面にジェット、チェンバー、フェイドが表示されれば完了です。

表示されない場合は、`mods/StSValoMod/` の直下に `StSValoMod.dll`、`StSValoMod.json`、`StSValoMod.pck` の3ファイルがあるか確認してください。

## リリースの自動作成

`main` にpushすると、[GitHub Actions](.github/workflows/release.yml) がテストとビルドを実行します。公開時点で対象が `main` の先頭なら、タグとZIP内のバージョンを `v0.1.<実行番号>` に揃えて公開します。失敗した場合は前回の公開版が残ります。CIではゲーム本体の代わりに [Book.StS2.RefLib](https://www.nuget.org/packages/Book.StS2.RefLib/0.115.0-beta) の参照用DLLを使います。

## ソースからビルドし、配布用ZIPを作る場合

.NET 9 SDKとPython 3.10以降を用意し、`StSValoMod.csproj` があるフォルダーで実行します。

```sh
python -m pip install Pillow
dotnet build -c Release -p:ModsPath=tmp/dist/
python scripts/build_pck.py tmp/dist/StSValoMod/StSValoMod.pck
python scripts/package_release.py --output dist/StSValoMod.zip
```

`package_release.py` は、`tmp/dist/StSValoMod` のビルド済みファイルと `scripts/` のインストーラーをまとめた配布用ZIPを作成します。ゲームが自動検出されない場合は、`dotnet build` の行末に `-p:Sts2Path="ゲームのインストール先"` を追加してください。

手動で配置する場合は、`tmp/dist/StSValoMod` をゲームの `mods` フォルダーへコピーします。

インストーラーの確認は `python3 tests/check_installers.py` で実行できます。

動作確認環境はLinux、ゲーム本体 v0.115.0、BaseLib v3.4.10 です。

## カード一覧

ゲーム内のカードを強化前の状態で掲載しています。各ページの末尾に、そのエージェントの専用レリックと効果も掲載しています。

- [ジェットのカード一覧](docs/cards/jett.md)（カード101枚・レリック6種）
- [チェンバーのカード一覧](docs/cards/chamber.md)（カード134枚・レリック6種）
- [フェイドのカード一覧](docs/cards/fade.md)（カード100枚・レリック6種）

[カードの仕組みと効果](docs/DESIGN.md) · [一覧の自動更新を設定する](scripts/card_gallery/README.md)
