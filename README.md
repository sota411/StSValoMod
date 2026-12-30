# StSValoMod

![JETT — VALORANT × SLAY THE SPIRE 2](docs/media/hero-v8.jpg)

『Slay the Spire 2』に『VALORANT』のジェットとチェンバーを追加する非公式Modです。ジェットは滞空とクナイで攻め、チェンバーは特注武器を保留して次のターンに備え、敵の攻撃に合わせて迎撃します。

**StSValoModは非営利のファンプロジェクトです。Mod本体とすべての更新版を無料で配布します。**

> Riot GamesはStSValoModを公式に承認・支援していません。本Modは、Riot Gamesや『VALORANT』の制作・運営に携わる関係者の見解を示すものではありません。VALORANTおよびRiot Gamesは、Riot Games, Inc.の商標または登録商標です。VALORANT © Riot Games, Inc.
>
> StSValoMod was created under Riot Games' "Legal Jibber Jabber" policy using assets owned by Riot Games. Riot Games does not endorse or sponsor this project.
>
> [Riot Gamesのファン向けガイドライン（日本語）](https://www.riotgames.com/ja/legal) · [Legal Jibber Jabber (English)](https://www.riotgames.com/en/legal)

## 主なシーン

### バイラウンド
![バイラウンド](docs/media/buy-round.gif)

クレジットでエコ、シェリフ、ヴァンダル、オペレーターから武器を購入します。

### ブレードストーム
![ブレードストーム発動](docs/media/blade-storm.gif)

アルティメットポイントが7貯まると、専用カットインとともに「ブレードストーム」が手札に加わります。

## ジェットの特徴

- **滞空とクナイ**: 滞空でダメージを伸ばし、クナイで敵を倒すと使ったクナイを補充
- **武器購入**: 戦闘ごとにクレジットで武器を選び、専用カードを得る
- **ブレードストーム**: アルティメットポイント7で発動する切り札

## かんたん導入（Steam版のWindows・Linux）

ゲームを終了し、使っているOSのコマンドを1行コピーして実行してください。[配布用ZIP（v0.1.0）](https://github.com/sota411/StSValoMod/releases/download/v0.1.0/StSValoMod.zip) のダウンロードから、Steamのゲームフォルダーへの配置まで自動で進みます。

**Windows** では、PowerShellを開いて実行します。

```powershell
Invoke-RestMethod -UseBasicParsing https://raw.githubusercontent.com/sota411/StSValoMod/1fa2d5fb961acf7702b429840e24340f6851018d/scripts/quick-install.ps1 | Invoke-Expression
```

**Linux** では、ターミナルで実行します（Bash、curl、sha256sum、unzipが必要です）。

```bash
(script=$(curl -fsSL https://raw.githubusercontent.com/sota411/StSValoMod/1fa2d5fb961acf7702b429840e24340f6851018d/scripts/quick-install.sh) && bash -c "$script")
```

- **BaseLibのページが開いたら**「サブスクライブ」を押してください。ダウンロードが終わると、インストールが自動で再開します。
- **「完了しました」と表示されたら**、Steamからゲームを起動します。ジェットが表示されない場合は「Mods」で `BaseLib` と `StSValoMod` を有効にしてゲームを再起動してください。

既存のゲーム設定を更新する際は、元の設定を `settings.save.installer-backup` に保存します。

## 手動で導入する場合（Steam版のWindows・Linux）

1. ゲームを終了し、Steamワークショップで [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) をサブスクライブします。
2. 配布用ZIPを展開します。
3. Steamのライブラリでゲームを右クリックし、「管理 → ローカルファイルを閲覧」を開きます。`mods` フォルダーに、展開した `StSValoMod` フォルダーを入れます。`mods` がなければ作成します。
4. ゲームを起動し、Mod管理画面で `BaseLib` と `StSValoMod` を有効にします。再起動後、キャラクター選択画面にジェットが表示されれば完了です。

表示されない場合は、`mods/StSValoMod/` の直下に `StSValoMod.dll`、`StSValoMod.json`、`StSValoMod.pck` の3ファイルがあるか確認してください。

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

ゲーム内のカードを強化前の状態で掲載しています。

- [ジェットのカード一覧](docs/cards/jett.md)には、武器購入の選択肢も掲載しています。
- [チェンバーのカード一覧](docs/cards/chamber.md)には、特注武器と専用の弾も掲載しています。

[カードの仕組みと効果](docs/DESIGN.md) · [一覧の自動更新を設定する](scripts/card_gallery/README.md)

## レリック
![レリック](docs/media/relics.jpg)
