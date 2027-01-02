# StSValoMod

![StSValoMod — VALORANT × SLAY THE SPIRE 2](docs/media/hero-v10.jpg)

『Slay the Spire 2』に『VALORANT』のジェット、チェンバー、フェイド、クローヴを追加する非公式Modです。

**StSValoModは非営利のファンプロジェクトです。Mod本体とすべての更新版を無料で配布します。**

> Riot GamesはStSValoModを公式に承認・支援していません。本Modは、Riot Gamesや『VALORANT』の制作・運営に携わる関係者の見解を示すものではありません。VALORANTおよびRiot Gamesは、Riot Games, Inc.の商標または登録商標です。VALORANT © Riot Games, Inc.
>
> StSValoMod was created under Riot Games' "Legal Jibber Jabber" policy using assets owned by Riot Games. Riot Games does not endorse or sponsor this project.
>
> [Riot Gamesのファン向けガイドライン（日本語）](https://www.riotgames.com/ja/legal) · [Legal Jibber Jabber (English)](https://www.riotgames.com/en/legal)

## バイフェーズ
![バイフェーズ](docs/media/buy-phase.gif)

クレジットで武器を購入し、その戦闘だけ武器効果を得ます。

## アルティメット
![アルティメット](docs/media/ultimate.gif)

ポイントを貯めると、専用カットインと切り札カードを獲得します。

## クナイ
![クナイ](docs/media/kunai.gif)

クナイで敵を倒すと、使ったクナイが手札に戻ります。

## 特注武器
![特注武器](docs/media/retain-autoplay.gif)

保留すると、次のターン開始時に無料で自動プレイされます。

## 解呪
![解呪](docs/media/unseal.gif)

悪夢を解呪し、プレイ時のデバフなしで効果を発動します。

## かんたん導入（Steam版のWindows・Linux）

ゲームを終了し、使っているOSのコマンドを1行実行してください。[最新版のZIP](https://github.com/sota411/StSValoMod/releases/latest/download/StSValoMod.zip) のダウンロードから、Steamのゲームフォルダーへの配置まで自動で進みます。以降はゲーム終了後に自動更新されます。自動更新を止める場合は `mods/StSValoMod/.auto-update` を削除してください。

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
2. 配布用ZIPを展開し、`mods` フォルダーへ `StSValoMod` フォルダーを入れます。
3. ゲームを起動し、Mod管理画面で `BaseLib` と `StSValoMod` を有効にして再起動します。

表示されない場合は、`mods/StSValoMod/` の直下に `StSValoMod.dll`、`StSValoMod.json`、`StSValoMod.pck` の3ファイルがあるか確認してください。

## ビルドと配布

.NET 9 SDKとPython 3.10以降を用意し、`StSValoMod.csproj` があるフォルダーで実行します。

```sh
python -m pip install Pillow
dotnet build -c Release -p:ModsPath=tmp/dist/
python scripts/build_pck.py tmp/dist/StSValoMod/StSValoMod.pck
python scripts/package_release.py --output dist/StSValoMod.zip
```

ゲームが自動検出されない場合は、`dotnet build` に `-p:Sts2Path="ゲームのインストール先"` を追加します。`main` へのpushでは [GitHub Actions](.github/workflows/release.yml) がテスト・ビルド・ZIP公開を実行します。

## [パッチノート](docs/patches/README.md)

カードやエージェントの変更を、調整の理由と変更前後の画像で紹介します。

## カード一覧

ゲーム内のカードを強化前の状態で掲載しています。各ページの末尾に、そのエージェントの専用レリックと効果も掲載しています。

- [ジェットのカード一覧](docs/cards/jett.md)（カード101枚・レリック6種）
- [チェンバーのカード一覧](docs/cards/chamber.md)（カード134枚・レリック6種）
- [フェイドのカード一覧](docs/cards/fade.md)（カード100枚・レリック6種）
- [クローヴのカード一覧](docs/cards/clove.md)（カード100枚・レリック6種）

[カードの仕組みと効果](docs/DESIGN.md) · [一覧の自動更新を設定する](scripts/card_gallery/README.md)
