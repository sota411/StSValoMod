# StSValoMod

![StSValoMod](docs/media/hero.jpg)

『Slay the Spire 2』に『VALORANT』のジェットを追加する非公式Modです。ジェット固有のカード101枚、滞空とクナイ、戦闘ごとの武器購入、アルティメット「ブレードストーム」を追加します。

## 主なシーン

### 戦闘
![戦闘シーン](docs/media/combat.gif)

戦闘開始から手札が揃うまで。滞空、クナイ、武器固有のカードが戦闘を変えます。

### ブレードストーム
![ブレードストーム発動](docs/media/blade-storm.gif)

アルティメットポイントが7貯まると、専用カットインとともに「ブレードストーム」が手札に加わります。

### 武器購入
![武器購入](docs/media/weapon-buy.gif)

クレジットでエコ、シェリフ、ヴァンダル、オペレーターから武器を購入します。

## 特徴

- **101枚のカード**: 基本・トークン・コモン・アンコモン・レア・エンシェント・武器購入
- **滞空とクナイ**: 滞空でダメージを伸ばし、クナイで敵を倒すと使ったクナイを補充
- **武器購入**: 戦闘ごとにクレジットで武器を選び、専用カードを得る
- **ブレードストーム**: アルティメットポイント7で発動する切り札

## かんたん導入（Steam版のWindows・Linux）

配布用ZIPを展開し、次のファイルを実行します。ゲームの場所を自動で探してModを配置します。

- Windows: `Install-StSValoMod.bat` をダブルクリックする
- Linux: 展開したフォルダーで `bash install-stsvalomod.sh` を実行する

スクリプトは次の処理を自動で行います。

- Steamのライブラリから『Slay the Spire 2』のフォルダーを検出
- ゲームが起動中なら、終了を待ってから配置
- BaseLibが未導入ならSteamワークショップページを開き、導入完了まで待機
- `mods/StSValoMod` へModをコピー
- 既存のゲーム設定がある場合は、Modを有効にする設定も更新（`settings.save.installer-backup` にバックアップ）

インストール後、Steamからゲームを起動します。初回起動時だけ、ゲーム内の「Mods」画面で `BaseLib` と `StSValoMod` を有効にして、ゲームを再起動してください。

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

画像にはカード絵とカード名、種類、コストを載せています。効果の詳細は [docs/DESIGN.md](docs/DESIGN.md) を参照してください。全101枚です。

### 基本カード（4枚）
![基本カード](docs/media/cards-basic.jpg)

### トークン（3枚）
![トークン](docs/media/cards-token.jpg)

### コモンカード（20枚）
![コモンカード](docs/media/cards-common.jpg)

### アンコモンカード（38枚）
![アンコモンカード 1/2](docs/media/cards-uncommon-1.jpg)
![アンコモンカード 2/2](docs/media/cards-uncommon-2.jpg)

### レアカード（30枚）
![レアカード 1/2](docs/media/cards-rare-1.jpg)
![レアカード 2/2](docs/media/cards-rare-2.jpg)

### エンシェント（2枚）
![エンシェント](docs/media/cards-ancient.jpg)

### 武器購入（4枚）
![武器購入](docs/media/cards-weapons.jpg)

## レリック
![レリック](docs/media/relics.jpg)
