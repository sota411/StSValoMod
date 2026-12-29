# 画像生成プロンプトとアセット切り出し手順

本書では、`StSValoMod` の Jett 向けアート素材（`raw_assets/` 配下、Git 管理外）を生成した際に用いたプロンプトと、`scripts/slice_assets.py` によるゲーム組み込み形式への変換手順を記録する。

## 現行のカードイラスト

従来のカード98枚の原画は `raw_assets/folio/` に置く。VALORANTのエージェントアートを参考に、光と影の境界を明確にし、カードの効果に合わせて視点と主役を変えた。例えば「ジャンプピーク」は箱越しの目線、「ジグルピーク」は壁際の残像、「オフアングル」は頭上からのぞく顔で区別できる。

| ファイル | 内容 |
| --- | --- |
| `1.png` 〜 `11.png` | 3列×3行の原画。後のシートで描き直した6枠を除く93枚を使う |
| `12.png` | 2列×2行で、嵐の急降下、レディアント・リフレックス、踏み込み、追い風の構えを収録 |
| `skyveil.png` | 「天穹の帳」の単独原画。提供された録画の2.13秒と2.72秒を参考に、ブリーズのミッドで左から届いた煙幕が右の石壁の角に開く瞬間をLaz視点で描いた |
| `prompts.txt` | 原画ごとの生成指示と参照画像名 |

大会のプレイを描いた3枚は、提供された録画から選手視点の構図を取り、「天穹の帳」を絵柄の参考にした。原画と生成指示は `raw_assets/plays/` に置く。

| 原画 | 録画の開始時刻と参照位置 | 描いた瞬間 |
| --- | --- | --- |
| `korean_jett.png` | 21:19:17 の8.41秒 | Seoldamが煙幕のそばにいる2人を空中から見下ろし、クナイを構える。 |
| `forbidden_gate.png` | 21:24:18 の14.78秒 | 残りHP11のDemon1が壁際からガレージの相手へクナイを放つ。 |
| `number_one_duelist.png` | 21:30:16 の6.04秒 | ZmjjKKが頭上の敵へ照準を跳ね上げて撃つ。 |

`powers.png` の左半分には「禁断の門」の赤い門と割れた盾、右半分には「No.1デュエリスト」の王冠とクナイを収めた。

各枠の割り当ては `scripts/slice_assets.py` の `slice_card_portraits()` で管理する。`-` は採用しなかった案を示す。ゲームに組み込む通常版と拡大版のPNGはGitに含まれる。

## 初版の生成環境

- ツール: Codex CLI 内蔵画像生成ツール（`image_gen`、API キー課金は不使用）
- 実行方針: 週間利用量節約のため `--disable multi_agent -c model_reasoning_effort="low"` を指定し、2 セッションで計 5 枚の原画シートを生成した。
- 共通画風: ダークファンタジー調タクティカルペインティング（VALORANT のシャープな面構成・シアン系の風表現と Slay the Spire の高コントラストな視認性を両立、文字・UI・透かしなし）。

## 初版の原画と使用プロンプト要約

初版のカードシートのうち、現在も切り出しに必要なのは汎用画像用の `cards_sheet_1.png` だけである。

| 原画ファイル | 解像度 | 構成 | 用途 |
| --- | --- | --- | --- |
| `raw_assets/jett_character.png` | 1254x1254 | 単体バストアップ（フラットなダークチャコール背景） | 戦闘スプライト、キャラ選択、アイコン、マップピン、`mod_image.png` |
| `raw_assets/cards_sheet_1.png` | 1448x1086 | 4列×3行グリッド（細い黒罫線） | 風・機動・スモーク系カード 12 種 |
| `raw_assets/cards_sheet_2.png` | 1448x1086 | 4列×3行グリッド（細い黒罫線） | クナイ・風刃・基本カード 12 種 |
| `raw_assets/cards_sheet_3.png` | 1448x1086 | 4列×3行グリッド（細い黒罫線） | 銃器・スナイパー・経済系カード 12 種 |
| `raw_assets/icons_sheet.png` | 1254x1254 | 4列×4行グリッド（フラットなダークチャコール背景） | レリック 5 種・主要パワーアイコン 11 種 |

### 1. `raw_assets/jett_character.png`

> Stylized tactical fantasy bust portrait of a silver-white haired female wind-assassin agent with her hair tied in a high messy bun, dark navy and white sleeveless tactical jacket, confident side gaze, glowing cyan wind ribbons swirling around her shoulders, three floating silver kunai hovering above her gloved open hand. Crisp painterly cel-shading, centered composition with generous padding, completely flat solid dark slate background (`#141f28`) with no scenery, no text, no watermark, no frame.

### 2. `raw_assets/cards_sheet_1.png`

> A clean 4-column by 3-row sprite grid (12 square-ish painterly fantasy card illustrations separated by thin uniform pure black divider lines, zero text, zero borders inside cells) in a cohesive dark blue-slate and glowing cyan palette featuring a silver-haired wind assassin:
> Row 1: (1) high-speed horizontal wind dash with cyan ribbons, (2) giant swirling spherical grey-blue smoke cloud, (3) vertical blast launching silhouette skyward, (4) mid-air wind glide high above stone ruins.
> Row 2: (1) swirling protective wind vortex ribbons around the assassin, (2) overhead swirling hurricane eye over mountain peaks, (3) translucent afterimage dodge trail escaping arrows/blades, (4) peeking around a ruined stone wall corner.
> Row 3: (1) glowing white-cyan wind feather surrounded by breeze aura, (2) horizontal razor air trails with golden sparks, (3) extreme close-up of sharp glowing cyan eye, (4) towering cyan cyclone pillar blasting dark silhouettes.

### 3. `raw_assets/cards_sheet_2.png`

> A clean 4-column by 3-row sprite grid (12 card illustrations separated by thin uniform pure black divider lines, zero text) in matching dark blue-slate and cyan painterly fantasy style:
> Row 1: (1) single sleek silver throwing kunai swirling with cyan wind, (2) fan arc of five silver throwing kunai, (3) gloved hand flicking two throwing kunai forward, (4) open dark tactical leather pouch packed with silver kunai.
> Row 2: (1) converging barrage of glowing throwing kunai, (2) gloved hands sharpening a glowing cyan kunai blade on a whetstone, (3) dramatic sky rain of falling silver kunai, (4) circular floating ring halo of kunai in the night sky.
> Row 3: (1) wide sweeping crescent wind slash knocking back silhouettes, (2) roaring blue-cyan gale wind wave scattering stones, (3) sharp diagonal glowing cyan slash across dark void, (4) curved translucent cyan wind barrier deflecting golden sparks.

### 4. `raw_assets/cards_sheet_3.png`

> A clean 4-column by 3-row sprite grid (12 card illustrations separated by thin uniform pure black divider lines, zero text) in matching dark blue-slate and cyan painterly fantasy style:
> Row 1: (1) leaping over a stone ledge firing a tactical pistol, (2) blinding white-cyan flash dash forward, (3) close-up pistol shot with bright golden muzzle flash spark hitting a dark target, (4) three glowing cyan bullet tracer streaks in dark air.
> Row 2: (1) glowing cyan tactical crosshair scope view overlooking dark castle tower, (2) silver-haired assassin aiming a sleek lever-action sniper rifle, (3) crystalline energy shield shattering into glowing shards from a golden beam, (4) dark coin pouch with cyan diamond emblem beside a silver pistol and coins.
> Row 3: (1) lone victorious silhouette standing atop a cliff facing a glowing tower, (2) confident upward portrait smirk with floating glowing cyan crown aura, (3) mystical purple-cyan glowing energy orb ringed by metallic shards, (4) glowing cyan parachute supply crate holding tactical rifles.

### 5. `raw_assets/icons_sheet.png`

> A clean 4-column by 4-row icon sprite sheet (16 centered fantasy game icons on a completely flat solid near-black charcoal background `#030404` with wide empty dark margins between icons, zero grid boxes, zero text):
> Row 1: (1) winged white-silver feather crest emblem with cyan ribbon, (2) dark leather double kunai holster, (3) dark tactical boots with glowing cyan wind wings, (4) silver pendant holding a glowing cyan diamond crystal.
> Row 2: (1) ornate gold circular ring holding a miniature swirling wind galaxy, (2) stylized glowing cyan upward wing chevrons, (3) hexagonal gold-framed radiant cyan four-point star emblem, (4) dynamic glowing cyan arrow cutting through wind streams.
> Row 3: (1) two crossed silver kunai inside a glowing cyan ring, (2) close-up gleaming kunai blade tip with bright star glint, (3) sleek silver shield wrapped in cyan wind ribbons, (4) curving cyan wind slash with tiny amber sparks.
> Row 4: (1) swirling bright cyan cyclone vortex icon, (2) small gold crown hovering above a cyan lightning-wind emblem with silver wings, (3) sleek dark-and-gold futuristic tactical rifle silhouette wrapped in faint cyan streaks, (4) curved glowing cyan upward drift arrow.

## 現行のレリックとパワーの原画

レリック6種の原画は `raw_assets/relics.png`（1536×1024の透過PNG）にまとめた。ジェットの装備やアビリティを題材に、『Slay the Spire 2』のレリックに合わせて太い輪郭と少ない色数で描いた。

| 原画の配置 | 左 | 中央 | 右 |
| --- | --- | --- | --- |
| 上段 | 風読みの羽根刃 | 蒼風の羽根刃 | 予備クナイホルダー |
| 下段 | アップドラフトブーツ | レディアント・ガンバディ | 解き放たれし疾風 |

初期と強化後の羽根刃には、録画に映った「ブレードストーム」のクナイ3本を使った。初期はブロンズの色を基調にし、強化後はレディアントをイメージした金色の翼と星を加えた。小さく表示しても強化後のほうが大きく見えるように、初期の羽根刃だけ余白を広く取っている。

`scripts/slice_assets.py` の `slice_relics()` が6種を切り出す。下段の右端にある風の軌跡が中央の枠まで伸びているため、境界を左に64ピクセルずらしている。`slice_expansion_icons()` は `raw_assets/expansion_icons.png` の左上にある旧版の羽根刃を飛ばし、残りの11枠からパワーアイコンを切り出す。

## 切り出し・加工手順

原画からゲーム用画像を生成し、ゲーム内で参照するカード101枚・レリック6種・パワー31種の画像と日英の翻訳キーを検査する。リポジトリのルートで次のコマンドを実行する。

```bash
python3 scripts/slice_assets.py
python3 tests/check_assets.py
```

### 主な処理内容

- **カードの切り出し**　1448×1086のシートを等分し、境界のずれを避けるために各辺の内側6ピクセルを除く。中央から500×380の比率で切り出し、拡大版と250×190の通常版を保存する。
- **背景透過（外周フラッドフィル）**: 立ち絵とアイコンはセル外周ピクセルのみから Euclidean RGB 距離で背景を透過し、エッジに 1px 相当のソフトアルファを掛ける。キャラクター内部の暗色（髪飾り・衣服の影）は保持する。
- **派生画像**　武器パワーのアイコンは元のライフルの色を変えて生成する。購入時のカードとオペレーター射撃には、それぞれ専用の絵を使う。
- **欠損検査**　通常版と拡大版に加え、レリックの輪郭画像も検査する。原画がない環境でも `python3 tests/check_assets.py` は単独で実行できる。
