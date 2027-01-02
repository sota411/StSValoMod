# クローヴ（Clove）設計仕様書

Slay the Spire 2（`public-beta`）向け Mod `StSValoMod` の第4プレイアブルキャラクター **クローヴ（Clove）** の設計正本です。共通基盤の仕様は [`docs/DESIGN.md`](DESIGN.md)、バランス設計の基準は [`docs/CHARACTER_BALANCE.md`](CHARACTER_BALANCE.md)、アセット・検証基準は [`docs/CHAMBER_EXPANSION_SPEC.md`](CHAMBER_EXPANSION_SPEC.md) を参照してください。

本書は実装前の確定仕様を記述しています。既存の未実装項目や未確認事項（実機バランス、オンラインマルチ、ボイス音源、大会クリップの個別選手・試合特定）は §2 および §12 に明記します。

---

## 1. コンセプト・基本ステータス・既存キャラクターとの差別化

### 1.1 基本パラメータ

| 項目 | 確定値 |
| :--- | :--- |
| クラス / ID | `CloveCharacter : ValoCharacter<NotDeadYet, Ruse>`（`CharacterId = "Clove"`） |
| 表記（日本語 / 英語） | `クローヴ` / `Clove` |
| 性別 / 代名詞 | `CharacterGender.Neutral`（英語 `they / them / their / theirs`、日本語三人称 `彼ら / 彼らの / 彼らのもの`、一人称「ボク」） |
| 人物像 | スコットランド・エディンバラ出身の軽妙で死をも楽しむ不死者のコントローラー |
| ロール | `ValoAgentRole.Controller` |
| 配色 | Accent（ローズマゼンタ）`#ec4899` / 霊殻・仮死（シアン）`#5eead4` / 死後スモーク（バイオレット）`#7c3aed` |
| 初期ステータス | `StartingHp = 40` / `StartingGold = 99` / `StartingEnergy = 3` / `UltThreshold = 7` / `PlaceholderID = "ironclad"` |
| 共通経済 | 初期クレジット `1000` / 上限 `4000` / 勝利報酬 通常 `+250`・エリート `+500`・ボス `+1000` / カード収入1戦合計上限 `500` / バイ価格 `0 / 1000 / 2000 / 3000` |
| 初期デッキ（10枚） | `CloveStrike` ×4、`CloveDefend` ×3、`PickMeUp` ×1、`Ruse` ×1、`ImmortalEssence` ×1 |
| 初期レリック / 進化先 | `ButterflyRings`（蝶の指輪）→ オロバス進化先 `Chrysalis`（クリサリス / `IValoOperatorUnlockRelic`） |
| 収録規模 | **全100枚**（Basic 5 / Common 20 / Uncommon 38 / Rare 30 / Ancient 2 / Token 1 / Buy 4）＋専用レリック6種＋パワー23種 |

### 1.2 既存3キャラクターとの差別化

| キャラクター | 初期HP / `[E]` / ULT上限 | ロール | コア体験・差別化 |
| :--- | :--- | :--- | :--- |
| **Jett** | `68` / `3` / `7` | Duelist | 0コスト手数（クナイ撃破補充）・滞空による単発火力・機動力 |
| **Chamber** | `72` / `3` / `7` | Sentinel | 特注武器の保留→次ターン無料自動プレイ・先制迎撃・経済管理 |
| **Fade** | `76` / `3` / `8` | Initiator | 重い／プレイ不可の『悪夢』カードの意図的抱え込み・解呪・即時処刑デバフ『侵食』 |
| **Clove** | `40`（＋開幕仮HP `10`・上限＝最大HP） / `3` / `7` | Controller | 低めの本HPを**非減衰の『仮HP』**で補いつつ自動消費して攻め、**廃棄札で毎ターン発動する『死後』**を積み上げ、致死ダメージを2ターンの**『仮死』生還チャレンジ**へ反転させる |

---

## 2. 本家 StS2・既存 Mod との名称・仕様整合

`SlayTheSpire2.pck`（`localization/{jpn,eng}/{cards,relics,powers}.json`：カード745件・パワー324件・レリック329件）および現行 Mod（`StSValoMod/localization/{jpn,eng}/`：カード335件・レリック19件・パワー74件）と機械照合した結果に基づき、以下の整理を確定します。

| 対象ID | 衝突元・注意点 | 確定表記（JP / EN） | 理由・対応 |
| :--- | :--- | :--- | :--- |
| `Chrysalis`（レリック） | バニラカード `CHRYSALIS`（JP `サナギ` / EN `Chrysalis`） | `クリサリス` / `Rose Chrysalis` | 内部IDは `Chrysalis` を維持し、英語表示名のみ重複回避のため `Rose Chrysalis` に変更しました。 |
| `Metamorphosis`（Rareカード） | バニラカード `METAMORPHOSIS`（JP `羽化` / EN `Metamorphosis`） | `ローズ・メタモルフォーゼ` / `Rose Metamorphosis` | 内部IDは `Metamorphosis` を維持し、日英ともバニラカードとの重複を避けました。 |
| `BorrowedTime`（Commonカード） | バニラカード・パワー `BORROWED_TIME`（JP `借り物の時間` / EN `Borrowed Time`） | `借りた瞬間` / `Borrowed Moment` | 内部IDは `BorrowedTime` を維持し、日英ともバニラとの重複を避けました。 |
| `ImmortalEssenceCore`（Ancientレリック） | クローヴBasicカード `ImmortalEssence`（JP `不滅のエッセンス` / EN `Immortal Essence`） | `不滅のエッセンス核` / `Immortal Essence Core` | カードとレリックで表示名が重複しないよう「核 / Core」を付記しました。 |
| `NotDeadYetPower`（パワー） | クローヴULTカード `NotDeadYet`（JP `ノット・デッド・イェット` / EN `Not Dead Yet`） | `仮死` / `Suspended Death` | カードとパワーで英語表示名が衝突しないよう整理しました。キーワード・ホバーチップ表記は確定仕様の `仮死` / `Not Dead Yet` を用います。 |
| `Afterlife`（タグ／キーワード） | バニラカード `AFTERLIFE`（JP `来世` / EN `Afterlife`） | タグ名 `死後` / `Afterlife` | Fade の `悪夢` / `Nightmare` と同様、カード名ではなく `CardTag`＋専用ホバーチップとして運用します。 |
| `IntangiblePower`（バニラ） | バニラパワー `INTANGIBLE_POWER`（JP `霊体` / EN `Intangible`） | **バニラ `霊体` / `Intangible` を共用** | カスタム `SpectralPower`（霊殻）は廃止し、サイレント『死霊化』と同じバニラ `IntangiblePower` を使用します。`仮死` から生還すると `霊体` も終了します。 |
| `CloveStrike` / `CloveDefend` / `CloveBuyEco` / `CloveEcoPower` | 既存3キャラの基本・バイ共通名 | `ストライク` / `Strike`、`防御` / `Defend`、`エコ` / `Eco` | リポジトリ既定（Jett・Chamber・Fade の各Basic・Eco）と同じ共有名規則に従います。 |
| VCT象徴プレイ3枚（`ShanghaiTripleSmoke`、`SeoulLotusClutch`、`ImmortalPistolEco`） | 具体的なプロ選手名・試合スコア未特定 | 大会舞台・戦術着想のカードとして記述 | 一次資料で特定できていない選手名・スコアを捏造しません。個別クリップ紐付けはユーザー確認後にアート構図へ反映します。 |

---

## 3. コアメカニクス詳細定義

### 3.1 仮HP（`OverhealPower` / `Overheal`）

- **吸収順序**: 通常の敵ダメージを受けるとき、**`ブロック` → `仮HP` → `本HP`** の順で吸収します。
- **ターン跨ぎ・上限**: ターン終了時に減衰しませんが、**最大HPと同じ量までしか保持できません**（超過分は獲得時に切り捨て）。減少するのは被弾吸収時またはカード効果の自動燃料消費時のみです。
- **自動燃料消費（モーダルなし）**:
  - 「`仮HP`をN消費して〜」と書かれたカードは、現在の `仮HP >= N` であれば確認ダイアログを出さずに自動消費して追加効果を発動します。`仮HP < N` の場合は消費せず基本効果のみ解決します。
  - 「最大N消費」「すべて消費」と明記されたカード（`PulseOfRuin`、`SoulBurn`、`BorrowedHeart`、`ShatteredGlass`、`SeoulLotusClutch`）は現在保持量の範囲で自動消費します。
- **本HP直接喪失のバイパス**: `命のやり取り`、`グルームハート`、`ハートストッパー`、`棘の王冠`、`血の対価`、`消えゆく灯火` などの「本HPを失う」効果は `仮HP` を経由せず直接 `本HP` を削ります。

### 3.2 死後（`Afterlife`）

- **有効ゾーン**: **廃棄札（`PileType.Exhaust`）にある間のみ『死後』として扱います**。捨て札・山札・手札では発動しません。
- **自動発動**: 自分のターン終了時、廃棄札にあるすべての『死後』カードを1回ずつ自動発動します。
- **個数上限なし・個別効果抑制**: 同時発動個数に上限を設けませんが、各カードの『死後』効果は控えめな単体効果（`2(3)` ブロック、`2(3)`〜`3(4)` ランダム単体ダメージ、`RuseCloud` のランダム敵1体 `脱力`1＋小ダメージ等）に抑えます。全体永続 `脱力` は禁止します。
- **死後カード一覧（全14枚）**:

| ID | 日本語名 | レアリティ | 死後効果 |
| :--- | :--- | :--- | :--- |
| `Ruse` | ルース | Basic | [gold]死後[/gold]：{AfterlifeBlock:diff()}[gold]ブロック[/gold]を得る。 |
| `SmokeDive` | スモークダイブ | Common | [gold]死後[/gold]：{AfterlifeBlock:diff()}[gold]ブロック[/gold]を得る。 |
| `EcoSmoke` | エコ・スモーク | Common | [gold]死後[/gold]：{AfterlifeBlock:diff()}[gold]ブロック[/gold]を得る。 |
| `MistJab` | ミストジャブ | Common | [gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。 |
| `FadingSpark` | 薄れゆく火花 | Common | [gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。 |
| `GraveDust` | 墓所の塵 | Common | [gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。 |
| `AshDrift` | 灰の漂い | Common | [gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。 |
| `RuseCloud` | ルース・クラウド | Uncommon | [gold]死後[/gold]：ランダムな敵1体に[gold]脱力[/gold]1と{AfterlifeDamage:diff()}ダメージを与える。 |
| `SmokeScreen` | 紫煙の幕 | Uncommon | [gold]死後[/gold]：{AfterlifeBlock:diff()}[gold]ブロック[/gold]を得る。 |
| `SpectralSpark` | 霊火の煌めき | Uncommon | [gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。 |
| `TwilightBreeze` | 黄昏の風 | Uncommon | [gold]死後[/gold]：[gold]仮HP[/gold]{AfterlifeOverheal:diff()}を得る。 |
| `EdinburghMist` | エディンバラの霧 | Uncommon | [gold]死後[/gold]：{AfterlifeBlock:diff()}[gold]ブロック[/gold]を得る。 |
| `VioletTempest` | 紫煙の嵐 | Rare | [gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。 |
| `ImmortalGrimoire` | 不滅の魔導書 | Ancient | [gold]死後[/gold]：[gold]仮HP[/gold]{AfterlifeOverheal:diff()}を得てランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。 |

### 3.3 支配カウント（`ControlCountPower` / `ControlState`）

- **閾値と復帰上限**: 閾値は **`2`**（`AshenSovereignPower` 適用中は `1`）、シグネチャー `ルース`（`Ruse`）の手札復帰は自然復帰・カード効果（`GraveWhisper`、`VeiledReload`）を合わせて **毎ターン最大 `1` 回** です。
- **加算条件**:
  - カード効果で `仮HP` を1以上消費したとき **`+1`**（1回の消費アクションにつき `+1`）。
  - `ルース` 以外のカードを `廃棄` したとき **`+1`**（`ルース` 自身の廃棄では進みません）。
- **復帰順序**: 閾値到達時、手札および解決中に `ルース` がないことを確認したうえで **`廃棄札 → 捨て札 → 山札`** の優先順で手札へ戻します（複製しません）。手札が10枚で満杯のときは `PendingCardReturns` へ予約し、空き発生時に `ULT → 特注武器 → シグネチャー` の順で復帰させます。

### 3.4 ULT『ノット・デッド・イェット（`NotDeadYet`）』＆『仮死（`NotDeadYetPower`）』

- **必要ポイント**: **`7`**（`UltThreshold = 7`）。
- **獲得ルール**:
  - 自然獲得上限は **毎ターン合計 `2`** まで。
  - 非ミニオンかつ死亡阻止・復活・退場を伴わない敵の撃破: 本人 **`+2`** / 生存中の味方 **`+1`**。
  - 初期レリック（`ButterflyRings` / `Chrysalis`）効果: 毎ターン初めて `仮HP` を消費したとき **`+1`**。
  - 共通基盤の「攻撃によるブロック破壊／単発10以上HPダメージ」による汎用獲得はクローヴでは **無効**。
  - カードに明記された直接加算（`SpiritOrb`、`Gloomheart`、`LastGasp`、`DyingLight`、`HourglassShard`）は自然上限とは別枠。
  - **停止条件**: **`仮死`（`NotDeadYetPower`）中は、自然・直接を問わず一切の ULT ポイント獲得を停止します**。
  - **重複防止**: 手札にすでに `NotDeadYet` がある場合、新しい `NotDeadYet` は生成せず、ポイント到達状態のまま待機します。
- **カード仕様**: コスト **`-1`**、キーワード **`Unplayable` / `Retain` / `Exhaust`**（手動プレイ不可）。
- **致死ダメージ優先順位**:
  - `DefyDeathPower`（`死への反逆`）が有効な場合は、**先に `DefyDeathPower` を発動して HP 1＋`仮HP` で耐え、`NotDeadYet` とブロック系カードを温存します**。
  - `DefyDeathPower` がない（または消費済み）場合、手札の `NotDeadYet` が `ShouldDie` / `AfterPreventingDeath` で自動発動します。
- **仮死突入処理**:
  1. 手札の `NotDeadYet` を `廃棄` する。
  2. 本HPを **`1`** に戻す。
  3. `NotDeadYetPower`（残り **`2` ターン**、目標ダメージ: **`Act1: 40 / Act2: 55 / Act3+: 65`**）を付与する。
  4. バニラ `IntangiblePower`（`霊体` **`2`** ターン、`仮死` 生還時に終了）と `仮HP`（**`10`**、UG **`15`**、`Chrysalis` 追加 **`+5`**）を付与する。
  5. 山札・手札・捨て札からブロック付与系カード（`GainsBlock || DynamicVars.ContainsKey("Block")`、`NotDeadYet` を除く）を `BanishedDefenseCards` へ記録し、`廃棄札` へ移動する。
     - 退避中に廃棄札へ移った `死後` カード（`Ruse`、`SmokeDive` 等）は、ターン終了時に通常どおり `死後` を発動します。
     - 退避処理そのものには `BanishingDefense` ガードを立て、`RestlessAsh`・`CloveSpectrePower`・`CrimsonCocoon`・`ControlCount` の一括連鎖暴発を防ぎます。
- **仮死中の戦闘ルール**:
  - 毎ターン開始時に **`[E]+1`**。
  - 被弾吸収順序は **`ブロック` → `霊体`（最大1に軽減） → `仮HP`（最大1吸収） → `本HP(1)`**。
  - 目標ダメージは文章ではなく **HPバー直上の専用ゲージ UI**（累計 / 目標・残りターン `2T`/`1T`）で常時表示し、目標ダメージ到達または敵1体撃破（ミニオン含む）で即座に **`生還`** する。
- **生還処理**:
  - `NotDeadYetPower` および `IntangiblePower`（霊体）を解除し、`BanishedDefenseCards` をすべて捨て札へ戻す。
  - **1戦闘1回限り**、本HPを **`ceil(MaxHp * 0.5)`** まで回復する（同一戦闘で2回目以降の生還時は、回復の代わりに **`仮HP` `10`** を得る）。
  - `DeathIsOnlyTheBeginning` 所持時はこの戦闘中 **`筋力` `3`** と **`仮HP` `8`** を得る。
- **未達時**: `NotDeadYetPower` の2ターン目終了時に条件未達ならそのまま死亡する。

---

## 4. 3つのビルド軸（`CHARACTER_BALANCE.md` 準拠）

### 4.1 軸A：オーバーヒール燃料アグロ軸（Overheal Fuel Aggro）

| 設計項目 | 内容 |
| :--- | :--- |
| 供給 | 初期デッキの `PickMeUp`・`ImmortalEssence` と初期レリック `ButterflyRings`（開幕15）。報酬コモンは `VitalSiphon`・`BorrowedTime`・`PetalGuard`・`MothVeil`・`QuickMending`。 |
| 攻撃 | `RoseFlick`（+4/6）、`LifebloodTap`（弱体付与）、`SecondSpark`（2回攻撃＋回収）、`ButterflySwarm`・`DuskBarrage`（多段消費）、`FlutterGhost`、`CrimsonPetal`、`PulseOfRuin`。 |
| 防御 | `BorrowedTime`・`FlutterGhost`・`MothWingDash`・`MetalWings` で仮HPを消費しながらブロックを得る。守るターンは攻撃用燃料消費を見送る。 |
| 成長 | `SoulFuel`・`Metamorphosis`（筋力+ドロー）・`MothQueen`・`EternalBloom`・`ScottishGrit`。フィニッシャーは `SoulBurn`・`BorrowedHeart`・`ButterflyKnifeDance`（X/X+1）。 |
| 弱点 | 多段大ダメージで仮HPを丸ごと削られる展開、本HP直接喪失札との兼ね合い、高HP単体ボスで仮HP供給が枯渇するターン。`PlayfulTaunt`（脱力）や `OverdoseVial` で補う。 |
| 混成 | `TwilightBreeze`（死後で仮HP供給）と `GraveRaffle`（仮HP消費→ドロー＋廃棄）。燃料単体効率では `BorrowedTime` に、廃棄量では `WovenSmoke` に劣る。 |

### 4.2 軸B：死後スモーク廃棄軸（Afterlife Smoke Exhaust）

| 設計項目 | 内容 |
| :--- | :--- |
| 供給 | 初期デッキの `Ruse`。報酬コモンは `SmokeDive`・`EcoSmoke`・`MistJab`・`FadingSpark`・`GraveDust`・`AshDrift`。能動廃棄は `HazyStep`・`VioletLure`。 |
| 攻撃 | 廃棄札に溜めた `MistJab`・`FadingSpark`・`AshDrift`・`SpectralSpark`・`RuseCloud` のターン終了時ダメージと、`AshenEcho`・`RoseThorn`・`RestlessAsh`。 |
| 防御 | `Ruse`・`SmokeDive`・`EcoSmoke`・`SmokeScreen`・`EdinburghMist` のターン終了時ブロック、`HollowVeil`、`LeithMural`、`WovenSmoke`。1ターン目の立ち上がりはブロック不足になりやすい。 |
| 成長 | `BeyondTheGrave`（最初の2/3枚を追加1回発動）、`SovereignSmoke`（ルース死後強化）、`AshenSovereign`（閾値1化）、`ShanghaiTripleSmoke`、`NoRestForTheDead`、`LastLaugh`、`ImmortalGrimoire`。 |
| 弱点 | 1ターン目から廃棄札が育つまでの遅さ、全体永続脱力がないため高速多段敵に弱い点、廃棄しすぎて手札・山札が薄くなるリスク。`EdinburghGrimoire` や `GhostlyEncore`、`VioletLure` で補う。 |
| 混成 | `CrimsonCocoon`（死後廃棄→仮HP獲得）。A軸の燃料供給にも使えるが、1ターンの発動回数上限（3回）があるため `EternalBloom` 等の直接供給より瞬間量は低い。 |

### 4.3 軸C：不死＆仮死バースト軸（Undying & Not Dead Yet Burst）

| 設計項目 | 内容 |
| :--- | :--- |
| 供給 | `ButterflyRings` による毎ターン初消費 ULT+1 と非ミニオン撃破（+2）。カードは `SpiritOrb`・`Gloomheart`・`LastGasp`・`DyingLight`。 |
| 攻撃 | `LifeExchange`・`BloodPrice` で加速した `Heartstopper`・`RoseThorns`・`MyTurnNow`・`DeadlyJoke`。仮死中は `[E]+1` により重い2コスト砲を連打する。 |
| 防御 | 仮死前は `Meddle`・`SpectralAegis`・`DefyDeath`・`BackLikeNeverLeft`。仮死中はブロック系カードが退避されるため `SpectralWaltz`・`Spectral` の残量と「倒し切る速度」で守る。 |
| 成長 | `UndyingGrin`（仮死中アタック+5/+8）、`DeathIsOnlyTheBeginning`（生還後筋力3＋仮HP8）、`DefyDeath`、`SeoulLotusClutch`。 |
| 弱点 | 仮死2ターン内に目標ダメージ（`40 / 55 / 65`）または撃破を達成できなければ即死。仮死中は ULT 獲得不可、本HP40の低さゆえに ULT 未完成の無謀な自傷が致命的になる。 |
| 混成 | `ShatteredGlass`（仮HP全放出＋`HourglassShard` 連動でブロック5＋ULT+1）。通常火力の安定感では `SoulBurn` に劣るが、仮死準備とバーストの両面で機能する。 |

### 4.4 値付け・回転・ULT初回試算

- **1コスト基準**: 未強化で単体 `6〜9` ダメージ（`CloveStrike` 6 / `VitalSiphon` 6＋仮HP3 / `RoseFlick` 7＋消費時4）、防御 `5〜6` ブロック（`CloveDefend` 5 / `SmokeDive` 5＋死後2）。追加効果に満額を乗せない。
- **0コストの廃棄徹底**: ドロー・エネ加速・ULT獲得・回収を伴う0コスト札（`Ruse`、`FadingSpark`、`QuickMending`、`LifeExchange`、`PetalNeedle`、`ImmortalPistolEco`、`BloodPrice`、`SpiritOrb+`、`GhostlyEncore+`）はすべて `Exhaust` を保持し、無限ループを封じる。`WeePunk`・`DeadlyJoke` は条件付き0コスト化のみでドローや生成を持たない。
- **クレジット収入**: `CheeryBluff`（250）、`CloverCharm`（250/500）、`ImmortalPistolEco`（エコ時250/500）のすべてが `AddCardIncome` の1戦合計上限 `500` を遵守する。
- **ULT初回到達ターン試算**: 必要量 `7`。自然獲得だけ（毎ターン初仮HP消費 `+1`）で敵撃破なしなら最短 `7` ターン、敵撃破（`+2`）が絡めば `3〜4` ターン。`SpiritOrb`（`+2`）や `DyingLight`（`+3/4`）を混ぜれば `2〜3` ターンで構えられるが、その分ブロックや攻撃・本HPを支払う。

---

## 5. 専用レリック（6種）

| ID | 日本語名 / 英語名 | レアリティ | 日本語説明 | 英語説明 | フレーバー（JP / EN） | 備考 |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `ButterflyRings` | 蝶の指輪<br>`Butterfly Rings` | Starter | 戦闘開始時、[gold]仮HP[/gold]10を得る。毎ターン初めて[gold]仮HP[/gold]を消費したとき、ULTポイントを1得る。 | Start each combat with 10 [gold]Overheal[/gold]. The first time you spend [gold]Overheal[/gold] each turn, gain 1 ULT. | 羽ばたくたびに、死が少し遠のく。 / Every flutter pushes death a step back. | 進化先: Chrysalis。自然ULT上限2/ターン・仮死中無効に従う。 |
| `Chrysalis` | クリサリス<br>`Rose Chrysalis` | Starter (Evolved) | 戦闘開始時、[gold]仮HP[/gold]15を得る。毎ターン初めて[gold]仮HP[/gold]を消費したとき、ULTポイントを1得る。[gold]仮死[/gold]突入時、追加で[gold]仮HP[/gold]5を得る。バイで[gold]ジャッジ[/gold]が解禁される。 | Start combat with 15 [gold]Overheal[/gold]. First [gold]Overheal[/gold] spend each turn grants 1 ULT. Gain 5 extra [gold]Overheal[/gold] entering [gold]Not Dead Yet[/gold]. Unlocks [gold]Judge[/gold]. | 繭が割れるたび、もっと派手に生まれ変わる。 / Every time the cocoon cracks, I come back louder. | IValoOperatorUnlockRelic実装。英語名はバニラカード『Chrysalis』重複回避のためRose Chrysalis（§2参照）。 |
| `EdinburghGrimoire` | エディンバラの古書<br>`Edinburgh Grimoire` | Common | 各戦闘で最初に[gold]死後[/gold]が発動したとき、カードを1枚引き[gold]仮HP[/gold]4を得る。 | The first time [gold]Afterlife[/gold] triggers each combat, draw 1 card and gain 4 [gold]Overheal[/gold]. | 雨で滲んだ余白に、誰かの落書きが残っている。 / Rain-stained margins full of cheeky doodles. | 序盤の死後軸テンポ補強。 |
| `HourglassShard` | 砂時計の欠片<br>`Hourglass Shard` | Uncommon | 自分のターン中に[gold]仮HP[/gold]が0になったとき、5[gold]ブロック[/gold]とULTポイント1を得る（毎ターン1回）。 | When your [gold]Overheal[/gold] hits 0 during your turn, gain 5 [gold]Block[/gold] and 1 ULT (max 1/turn). | 止まった砂は、もう一度ひっくり返せる。 / Stuck sand just needs another flip. | 燃料消費軸・仮死軸の両方と相性良好。ULT獲得は仮死中無効。 |
| `DeathIsOnlyTheBeginning` | 死は始まりに過ぎない<br>`Death Is Only the Beginning` | Rare | [gold]仮死[/gold]から生還したとき、この戦闘中[gold]筋力[/gold]3と[gold]仮HP[/gold]8を得る。 | When you survive [gold]Not Dead Yet[/gold], gain 3 [gold]Strength[/gold] and 8 [gold]Overheal[/gold] this combat. | おっと、今のはウォーミングアップだよ。 / Ach, that was just the warm-up. | 仮死生還後の巻き返しを強化。 |
| `ImmortalEssenceCore` | 不滅のエッセンス核<br>`Immortal Essence Core` | Ancient | 自分のターン開始時、エナジーを1得る。各ターン最初にカードを[gold]廃棄[/gold]したとき、[gold]仮HP[/gold]3を得る。 | Gain 1 Energy at the start of your turn. The first time you [gold]Exhaust[/gold] a card each turn, gain 3 [gold]Overheal[/gold]. | 胸の奥で、紫と水色が脈打っている。 / Violet and cyan pulsing right behind the ribs. | Boss/Ancient枠。カード『ImmortalEssence』とタイトル重複回避。 |

---

## 6. クローヴ専用バイフェーズ購入武器（4種）

共通のクレジット経済を使用し、`BuyMenuHelper` にクローヴ分岐を追加します。`WeaponTier` に `Shorty = 9` / `Spectre = 10` / `Judge = 11` を追加し、`CanSelectWeapon` の最上位解禁判定（`IValoOperatorUnlockRelic`）へ `WeaponTier.Judge` を含めます。

| 武器名 | カードID / パワーID | `WeaponTier` / 価格 | 解禁条件 | 装備中効果 |
| :--- | :--- | :--- | :--- | :--- |
| **エコ** | `CloveBuyEco` / `CloveEcoPower` | `Eco (0)` / `0` | 常時 | 戦闘中の効果なし。『エコ・スモーク』のコストを0にする（『不滅のピストルエコ』強化条件も満たす）。 |
| **ショーティー** | `CloveBuyShorty` / `CloveShortyPower` | `Shorty (9)` / `1000` | 常時 | 戦闘開始時に `仮HP` 6を得る。`仮HP` がある間、各ターン最初のアタックダメージが+3される。 |
| **スペクター** | `CloveBuySpectre` / `CloveSpectrePower` | `Spectre (10)` / `2000` | 常時 | `仮HP` がある間、全アタックダメージが+2される。カードを廃棄するたび、`仮HP` 1を得る（毎ターン最大3回）。 |
| **ジャッジ** | `CloveBuyJudge` / `CloveJudgePower` | `Judge (11)` / `3000` | `Chrysalis`（クリサリス）所持時 | ターン終了時、`死後` 発動のたび敵全体に2ダメージを与え、`仮HP` 1を得る（毎ターン最大5回）。 |

---

## 7. パワー一覧（23種）

| ID | 日本語名 / 英語名 | 種別 / スタック | `smartDescription`（JP / EN） | `description`（JP / EN） | 備考 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `OverhealPower` | 仮HP<br>`Overheal` | Buff / Counter | **JP**: 被弾時、[gold]ブロック[/gold]の次・本HPより先に{Amount}ダメージまで吸収する。ターン跨ぎで減衰しない。<br>**EN**: Absorbs up to {Amount} damage after [gold]Block[/gold] and before real HP. Does not decay between turns. | **JP**: 被弾時、[gold]ブロック[/gold]の次・本HPより先にダメージを吸収する。ターン跨ぎで減衰しない。<br>**EN**: Absorbs damage after [gold]Block[/gold] and before real HP. Does not decay between turns. | 本HP直接喪失はバイパス。自動燃料消費で減少。 |
| `ControlCountPower` | 支配カウント<br>`Control Count` | Buff / Counter | **JP**: [gold]仮HP[/gold]をカード効果で消費するか[gold]ルース[/gold]以外を[gold]廃棄[/gold]するたび+1。現在{Amount}（閾値2で[gold]ルース[/gold]手札復帰・毎ターン1回まで）。<br>**EN**: +1 when cards spend [gold]Overheal[/gold] or [gold]Exhaust[/gold] non-[gold]Ruse[/gold]. Current: {Amount} (returns [gold]Ruse[/gold] at 2, max 1/turn). | **JP**: 閾値2で[gold]ルース[/gold]を廃棄札→捨て札→山札の順で手札へ戻す（毎ターン1回まで）。<br>**EN**: Returns [gold]Ruse[/gold] (Exhaust→Discard→Draw) at 2 stacks (max 1/turn). | AshenSovereign中は閾値1。 |
| `NotDeadYetPower` | 仮死<br>`Suspended Death` | Buff / Duration | **JP**: 残り{Amount}ターン。毎ターン[E]+1、ULT獲得停止。敵1体撃破かHPバー上の目標ゲージ達成で生還し、[gold]霊体[/gold]も終了する。未達なら死亡。<br>**EN**: {Amount} turns left. +1 [E]/turn; ULT gain stopped. Kill 1 enemy or fill the goal gauge above your HP bar to survive and end [gold]Intangible[/gold], else die. | **JP**: 2ターンの間、敵1体撃破かHPバー上の目標ゲージ達成で生還し、[gold]霊体[/gold]も終了する。未達なら死亡。<br>**EN**: 2 turns to kill 1 enemy or fill the goal gauge above your HP bar to survive and end [gold]Intangible[/gold], or die. | 英語名はカード『Not Dead Yet』と重複回避のためSuspended Death。生還回復(50%切り上げ)は1戦1回（2回目以降は仮HP10）。 |
| `CloveEcoPower` | エコ<br>`Eco` | Buff / Single | **JP**: クレジットを温存中。[gold]エコ・スモーク[/gold]のコストが0になり、[gold]不滅のピストルエコ[/gold]が強化される。<br>**EN**: Saving Creds. [gold]Eco Smoke[/gold] costs 0 and [gold]Immortal Pistol Eco[/gold] gains its bonus. | **JP**: クレジットを温存中。[gold]エコ・スモーク[/gold]のコストが0になる。<br>**EN**: Saving Creds. [gold]Eco Smoke[/gold] costs 0. | WeaponTier.Eco |
| `CloveShortyPower` | ショーティー<br>`Shorty` | Buff / Single | **JP**: [gold]仮HP[/gold]がある間、各ターン最初のアタックダメージ+3。<br>**EN**: While you have [gold]Overheal[/gold], your first Attack each turn deals +3 damage. | **JP**: [gold]仮HP[/gold]がある間、各ターン最初のアタックダメージ+3。<br>**EN**: While you have [gold]Overheal[/gold], your first Attack each turn deals +3 damage. | WeaponTier.Shorty = 9（開幕仮HP6は装備時即時付与） |
| `CloveSpectrePower` | スペクター<br>`Spectre` | Buff / Single | **JP**: [gold]仮HP[/gold]がある間、全アタック+2。カード[gold]廃棄[/gold]時、[gold]仮HP[/gold]1（毎ターン3回まで）。<br>**EN**: While you have [gold]Overheal[/gold], ALL Attacks deal +2. Gain 1 [gold]Overheal[/gold] on [gold]Exhaust[/gold] (max 3/turn). | **JP**: [gold]仮HP[/gold]がある間、全アタック+2。カード[gold]廃棄[/gold]時、[gold]仮HP[/gold]1（毎ターン3回まで）。<br>**EN**: While you have [gold]Overheal[/gold], ALL Attacks deal +2. Gain 1 [gold]Overheal[/gold] on [gold]Exhaust[/gold] (max 3/turn). | WeaponTier.Spectre = 10 |
| `CloveJudgePower` | ジャッジ<br>`Judge` | Buff / Single | **JP**: ターン終了時、[gold]死後[/gold]発動のたび敵全体に2ダメージと[gold]仮HP[/gold]1（毎ターン5回まで）。<br>**EN**: At end of turn, each [gold]Afterlife[/gold] trigger deals 2 damage to ALL enemies and grants 1 [gold]Overheal[/gold] (max 5/turn). | **JP**: ターン終了時、[gold]死後[/gold]発動のたび敵全体に2ダメージと[gold]仮HP[/gold]1（毎ターン5回まで）。<br>**EN**: At end of turn, each [gold]Afterlife[/gold] trigger deals 2 damage to ALL enemies and grants 1 [gold]Overheal[/gold] (max 5/turn). | WeaponTier.Judge = 11（Chrysalis解禁） |
| `MetalWingsPower` | メタルウィング<br>`Metal Wings` | Buff / Counter | **JP**: [gold]仮HP[/gold]を消費するたび、{Amount}[gold]ブロック[/gold]を得る（毎ターン3回まで）。<br>**EN**: Whenever you spend [gold]Overheal[/gold], gain {Amount} [gold]Block[/gold] (max 3/turn). | **JP**: [gold]仮HP[/gold]を消費するたび、[gold]ブロック[/gold]を得る（毎ターン3回まで）。<br>**EN**: Whenever you spend [gold]Overheal[/gold], gain [gold]Block[/gold] (max 3/turn). | MetalWingsカード付与 |
| `LeithMuralPower` | リース・ミューラル<br>`Leith Mural` | Buff / Counter | **JP**: ターン終了時、最初の{Amount}回の[gold]死後[/gold]発動で追加の2[gold]ブロック[/gold]を得る。<br>**EN**: At end of turn, your first {Amount} [gold]Afterlife[/gold] triggers grant 2 extra [gold]Block[/gold]. | **JP**: ターン終了時、最初の一定回数の[gold]死後[/gold]発動で追加の2[gold]ブロック[/gold]を得る。<br>**EN**: At end of turn, your first [gold]Afterlife[/gold] triggers grant 2 extra [gold]Block[/gold]. | LeithMuralカード付与 |
| `SoulFuelPower` | 魂の燃料<br>`Soul Fuel` | Buff / Counter | **JP**: [gold]仮HP[/gold]を消費するたび、ランダムな敵1体に{Amount}ダメージを与える（毎ターン3回まで）。<br>**EN**: Whenever you spend [gold]Overheal[/gold], deal {Amount} damage to a random enemy (max 3/turn). | **JP**: [gold]仮HP[/gold]を消費するたび、ランダムな敵1体にダメージを与える（毎ターン3回まで）。<br>**EN**: Whenever you spend [gold]Overheal[/gold], deal damage to a random enemy (max 3/turn). | SoulFuelカード付与 |
| `HollowVeilPower` | 虚ろな帳<br>`Hollow Veil` | Buff / Counter | **JP**: ターン終了時、そのターンにカードを[gold]廃棄[/gold]していれば{Amount}[gold]ブロック[/gold]を得る。<br>**EN**: At end of turn, if you [gold]Exhausted[/gold] a card this turn, gain {Amount} [gold]Block[/gold]. | **JP**: ターン終了時、そのターンにカードを[gold]廃棄[/gold]していれば[gold]ブロック[/gold]を得る。<br>**EN**: At end of turn, if you [gold]Exhausted[/gold] a card this turn, gain [gold]Block[/gold]. | HollowVeilカード付与 |
| `RestlessAshPower` | 眠らぬ灰<br>`Restless Ash` | Buff / Counter | **JP**: [gold]ルース[/gold]以外のカードを[gold]廃棄[/gold]するたび、ランダムな敵1体に{Amount}ダメージ（毎ターン4回まで）。<br>**EN**: Whenever you [gold]Exhaust[/gold] a non-[gold]Ruse[/gold] card, deal {Amount} damage to a random enemy (max 4/turn). | **JP**: [gold]ルース[/gold]以外のカードを[gold]廃棄[/gold]するたび、ランダムな敵1体にダメージ（毎ターン4回まで）。<br>**EN**: Whenever you [gold]Exhaust[/gold] a non-[gold]Ruse[/gold] card, deal damage to a random enemy (max 4/turn). | RestlessAshカード付与 |
| `MetamorphosisPower` | ローズ・メタモルフォーゼ<br>`Rose Metamorphosis` | Buff / Counter | **JP**: ターン開始時、[gold]仮HP[/gold]を4消費して[gold]筋力[/gold]{Amount}と{Amount}ドローを得る。<br>**EN**: At turn start, spend 4 [gold]Overheal[/gold] per stack to gain {Amount} [gold]Strength[/gold] and draw {Amount}. | **JP**: ターン開始時、[gold]仮HP[/gold]を4消費して[gold]筋力[/gold]とドローを得る。<br>**EN**: At turn start, spend 4 [gold]Overheal[/gold] to gain [gold]Strength[/gold] and draw cards. | Metamorphosisカード付与 |
| `BeyondTheGravePower` | 墓場の向こうから<br>`Beyond the Grave` | Buff / Counter | **JP**: 各ターン最初の{Amount}枚の[gold]死後[/gold]効果が追加で1回発動する。<br>**EN**: Your first {Amount} [gold]Afterlife[/gold] cards each turn trigger 1 extra time. | **JP**: 各ターン最初の一定数の[gold]死後[/gold]効果が追加で1回発動する。<br>**EN**: Your first [gold]Afterlife[/gold] cards each turn trigger 1 extra time. | BeyondTheGraveカード付与 |
| `DefyDeathPower` | 死への反逆<br>`Defy Death` | Buff / Counter | **JP**: このターン致死ダメージ時、HP1で耐えて[gold]仮HP[/gold]{Amount}を得る（1戦1回・発動後は消失）。<br>**EN**: This turn, fatal damage leaves you at 1 HP and grants {Amount} [gold]Overheal[/gold] (1/combat). | **JP**: このターン致死ダメージ時、HP1で耐えて[gold]仮HP[/gold]を得る（1戦1回）。<br>**EN**: This turn, fatal damage leaves you at 1 HP and grants [gold]Overheal[/gold] (1/combat). | DefyDeathカード付与（発動優先度は§3.4で明示） |
| `CrimsonCocoonPower` | 深紅の繭<br>`Crimson Cocoon` | Buff / Counter | **JP**: [gold]死後[/gold]カードを[gold]廃棄[/gold]するたび、[gold]仮HP[/gold]{Amount}を得る（毎ターン3回まで）。<br>**EN**: Whenever you [gold]Exhaust[/gold] an [gold]Afterlife[/gold] card, gain {Amount} [gold]Overheal[/gold] (max 3/turn). | **JP**: [gold]死後[/gold]カードを[gold]廃棄[/gold]するたび、[gold]仮HP[/gold]を得る（毎ターン3回まで）。<br>**EN**: Whenever you [gold]Exhaust[/gold] an [gold]Afterlife[/gold] card, gain [gold]Overheal[/gold] (max 3/turn). | CrimsonCocoonカード付与 |
| `EternalBloomPower` | 永遠の開花<br>`Eternal Bloom` | Buff / Counter | **JP**: ターン開始時、[gold]仮HP[/gold]{Amount}を得る。ターン終了時、一定量の[gold]ブロック[/gold]を持ち越す。<br>**EN**: At turn start, gain {Amount} [gold]Overheal[/gold]. Keep a capped amount of [gold]Block[/gold] at turn end. | **JP**: ターン開始時、[gold]仮HP[/gold]を得る。ターン終了時、一定量の[gold]ブロック[/gold]を持ち越す。<br>**EN**: At turn start, gain [gold]Overheal[/gold]. Keep capped [gold]Block[/gold] at turn end. | EternalBloomカード付与（保持上限: 未UG5 / UG8を別フィールドで管理） |
| `MothQueenPower` | 蛾の女王<br>`Moth Queen` | Buff / Counter | **JP**: [gold]仮HP[/gold]を得るたび、ランダムな敵1体に{Amount}ダメージを与える（毎ターン4回まで）。<br>**EN**: Whenever you gain [gold]Overheal[/gold], deal {Amount} damage to a random enemy (max 4/turn). | **JP**: [gold]仮HP[/gold]を得るたび、ランダムな敵1体にダメージを与える（毎ターン4回まで）。<br>**EN**: Whenever you gain [gold]Overheal[/gold], deal damage to a random enemy (max 4/turn). | MothQueenカード付与 |
| `UndyingGrinPower` | 不敵な笑み<br>`Undying Grin` | Buff / Counter | **JP**: [gold]仮死[/gold]中、すべてのアタックのダメージ+{Amount}。<br>**EN**: During [gold]Not Dead Yet[/gold], your Attacks deal +{Amount} damage. | **JP**: [gold]仮死[/gold]中、すべてのアタックのダメージが増加する。<br>**EN**: During [gold]Not Dead Yet[/gold], your Attacks deal bonus damage. | UndyingGrinカード付与 |
| `AshenSovereignPower` | 灰の支配者<br>`Ashen Sovereign` | Buff / Counter | **JP**: [gold]支配カウント[/gold]閾値が1になる（毎ターン1回上限は維持）。[gold]ルース[/gold]復帰時、[gold]仮HP[/gold]{Amount}。<br>**EN**: [gold]Control Count[/gold] threshold is 1 (1/turn max). When [gold]Ruse[/gold] returns, gain {Amount} [gold]Overheal[/gold]. | **JP**: [gold]支配カウント[/gold]閾値が1になる。[gold]ルース[/gold]復帰時、[gold]仮HP[/gold]を得る。<br>**EN**: [gold]Control Count[/gold] threshold is 1. Returning [gold]Ruse[/gold] grants [gold]Overheal[/gold]. | AshenSovereignカード付与 |
| `ScottishGritPower` | スコティッシュの意地<br>`Scottish Grit` | Buff / Counter | **JP**: ターン終了時、残った[gold]ブロック[/gold]を最大{Amount}まで[gold]仮HP[/gold]に変換する。<br>**EN**: At end of turn, convert up to {Amount} unused [gold]Block[/gold] into [gold]Overheal[/gold]. | **JP**: ターン終了時、残った[gold]ブロック[/gold]を[gold]仮HP[/gold]に変換する。<br>**EN**: At end of turn, convert unused [gold]Block[/gold] into [gold]Overheal[/gold]. | ScottishGritカード付与 |
| `SovereignSmokePower` | 霧の戴冠<br>`Crown of Smoke` | Buff / Counter | **JP**: [gold]ルース[/gold]の[gold]死後[/gold]が発動するたび、[gold]仮HP[/gold]{Amount}を得てランダムな敵に{Amount}ダメージ。<br>**EN**: Whenever [gold]Ruse[/gold]'s [gold]Afterlife[/gold] triggers, gain {Amount} [gold]Overheal[/gold] and deal {Amount} damage. | **JP**: [gold]ルース[/gold]の[gold]死後[/gold]が発動するたび、[gold]仮HP[/gold]とダメージを与える。<br>**EN**: Whenever [gold]Ruse[/gold]'s [gold]Afterlife[/gold] triggers, gain [gold]Overheal[/gold] and deal damage. | SovereignSmokeカード付与 |

---

## 8. 全100枚カードプール仕様

内訳検証: **Basic 5 / Common 20 / Uncommon 38 / Rare 30 / Ancient 2 / Token 1 / Buy 4 = 合計 100枚**。
すべての非Buyカードで強化（UG）にコスト・数値・キーワード・効果の明確な差があります。

### 8.1 Basic（5種 / 初期デッキ10枚）

| # | ID | 日本語名 / 英語名 | 種別 | コスト | 対象 | キーワード | 通常 / UG説明（SmartFormat原典） | SmartFormat変数 | ビルド軸 | 参照パワー |
| ---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `CloveStrike` | ストライク<br>`Strike` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>**EN**: Deal {Damage:diff()} damage.<br>*注: 初期デッキ×4* | `Damage`: 6(9) | 共通 | — |
| 2 | `CloveDefend` | 防御<br>`Defend` | Skill | `1` | Self | — | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold].<br>*注: 初期デッキ×3* | `Block`: 5(8) | 共通 | — |
| 3 | `PickMeUp` | ピック・ミー・アップ<br>`Pick-me-up` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>**EN**: Deal {Damage:diff()} damage.<br>Gain {Overheal:diff()} [gold]Overheal[/gold].<br>*注: 初期デッキ×1・ITranscendenceCard→ButterflyAscension* | `Damage`: 5(7), `Overheal`: 4(6) | A/共通 | `OverhealPower` |
| 4 | `Ruse` | ルース<br>`Ruse` | Skill | `0` | Self | Exhaust・Afterlife | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。<br>[gold]死後[/gold]：{AfterlifeBlock:diff()}[gold]ブロック[/gold]を得る。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold].<br>[gold]Afterlife[/gold]: Gain {AfterlifeBlock:diff()} [gold]Block[/gold].<br>*注: 初期デッキ×1・シグネチャー（支配カウント2で復帰、自身廃棄は非加算）* | `Block`: 3(5), `AfterlifeBlock`: 2(3) | B/共通 | `ControlCountPower` |
| 5 | `ImmortalEssence` | 不滅のエッセンス<br>`Immortal Essence` | Skill | `1` | Self | — | **JP**: [gold]仮HP[/gold]{Overheal:diff()}を得る。<br>[gold]仮HP[/gold]を2消費してカードを1枚引く。<br>**EN**: Gain {Overheal:diff()} [gold]Overheal[/gold].<br>Spend 2 [gold]Overheal[/gold] to draw 1 card.<br>*注: 初期デッキ×1・開幕燃料＆ドロー入口* | `Overheal`: 5(8) | A/共通 | `OverhealPower`, `ControlCountPower` |

### 8.2 Common（20種）

| # | ID | 日本語名 / 英語名 | 種別 | コスト | 対象 | キーワード | 通常 / UG説明（SmartFormat原典） | SmartFormat変数 | ビルド軸 | 参照パワー |
| ---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `Meddle` | メドル<br>`Meddle` | Skill | `1` | AnyEnemy | — | **JP**: [gold]弱体[/gold]{Vulnerable:diff()}と[gold]脱力[/gold]{Weak:diff()}を付与する。<br>**EN**: Apply {Vulnerable:diff()} [gold]Vulnerable[/gold] and {Weak:diff()} [gold]Weak[/gold].<br>*注: 公式Qアビリティ* | `Vulnerable`: 1(2), `Weak`: 1(2) | 共通 | — |
| 2 | `SmokeDive` | スモークダイブ<br>`Smoke Dive` | Skill | `1` | Self | Exhaust・Afterlife | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。<br>[gold]死後[/gold]：{AfterlifeBlock:diff()}[gold]ブロック[/gold]を得る。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold].<br>[gold]Afterlife[/gold]: Gain {AfterlifeBlock:diff()} [gold]Block[/gold].<br>*注: 死後防御の入口* | `Block`: 5(7), `AfterlifeBlock`: 2(3) | B | `ControlCountPower` |
| 3 | `BorrowedTime` | 借りた瞬間<br>`Borrowed Moment` | Skill | `1` | Self | — | **JP**: [gold]仮HP[/gold]{Overheal:diff()}を得る。<br>[gold]仮HP[/gold]を3消費して{Block:diff()}[gold]ブロック[/gold]を得る。<br>**EN**: Gain {Overheal:diff()} [gold]Overheal[/gold].<br>Spend 3 [gold]Overheal[/gold] to gain {Block:diff()} [gold]Block[/gold].<br>*注: バニラカード『Borrowed Time / 借り物の時間』回避のため表示名変更* | `Overheal`: 6(9), `Block`: 5(8) | A | `OverhealPower`, `ControlCountPower` |
| 4 | `EcoSmoke` | エコ・スモーク<br>`Eco Smoke` | Skill | `1` | Self | Exhaust・Afterlife | **JP**: [gold]エコ[/gold]装備中はコスト0。{Block:diff()}[gold]ブロック[/gold]を得る。<br>[gold]死後[/gold]：{AfterlifeBlock:diff()}[gold]ブロック[/gold]を得る。<br>**EN**: Costs 0 with [gold]Eco[/gold]. Gain {Block:diff()} [gold]Block[/gold].<br>[gold]Afterlife[/gold]: Gain {AfterlifeBlock:diff()} [gold]Block[/gold].<br>*注: エコ連動カード* | `Block`: 5(8), `AfterlifeBlock`: 2(3) | B/経済 | `CloveEcoPower`, `ControlCountPower` |
| 5 | `RoseFlick` | ローズフリック<br>`Rose Flick` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]を2消費して追加で{Bonus:diff()}ダメージを与える。<br>**EN**: Deal {Damage:diff()} damage.<br>Spend 2 [gold]Overheal[/gold] to deal {Bonus:diff()} more damage.<br>*注: 燃料アグロの単体入口* | `Damage`: 7(10), `Bonus`: 4(6) | A | `OverhealPower`, `ControlCountPower` |
| 6 | `MistJab` | ミストジャブ<br>`Mist Jab` | Attack | `1` | AnyEnemy | Exhaust・Afterlife | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。<br>**EN**: Deal {Damage:diff()} damage.<br>[gold]Afterlife[/gold]: Deal {AfterlifeDamage:diff()} damage to a random enemy.<br>*注: 死後攻撃の入口* | `Damage`: 6(9), `AfterlifeDamage`: 2(3) | B | `ControlCountPower` |
| 7 | `VitalSiphon` | バイタルサイフォン<br>`Vital Siphon` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>**EN**: Deal {Damage:diff()} damage.<br>Gain {Overheal:diff()} [gold]Overheal[/gold].<br>*注: 安定供給アタック* | `Damage`: 6(9), `Overheal`: 3(5) | A | `OverhealPower` |
| 8 | `MothVeil` | 蛾の帳<br>`Moth Veil` | Skill | `1` | Self | — | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。<br>[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold].<br>Gain {Overheal:diff()} [gold]Overheal[/gold].<br>*注: 攻防両立の防御枠* | `Block`: 6(8), `Overheal`: 2(3) | A/共通 | `OverhealPower` |
| 9 | `CheekyPeek` | おどけたピーク<br>`Cheeky Peek` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]がある場合、カードを1枚引く。<br>**EN**: Deal {Damage:diff()} damage.<br>If you have [gold]Overheal[/gold], draw 1 card.<br>*注: 仮HP維持の回転札* | `Damage`: 6(9) | A | `OverhealPower` |
| 10 | `PetalGuard` | 花弁の守り<br>`Petal Guard` | Skill | `1` | Self | — | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。<br>[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold].<br>Gain {Overheal:diff()} [gold]Overheal[/gold].<br>*注: 仮HP寄り防御枠（MothVeilはBlock寄り）* | `Block`: 4(6), `Overheal`: 4(5) | A | `OverhealPower` |
| 11 | `FadingSpark` | 薄れゆく火花<br>`Fading Spark` | Attack | `0` | AnyEnemy | Exhaust・Afterlife | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。<br>**EN**: Deal {Damage:diff()} damage.<br>[gold]Afterlife[/gold]: Deal {AfterlifeDamage:diff()} damage to a random enemy.<br>*注: 0コスト廃棄の死後種* | `Damage`: 4(6), `AfterlifeDamage`: 2(3) | B | `ControlCountPower` |
| 12 | `GraveDust` | 墓所の塵<br>`Grave Dust` | Skill | `1` | AnyEnemy | Exhaust・Afterlife | **JP**: [gold]脱力[/gold]{Weak:diff()}を付与する。<br>[gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。<br>**EN**: Apply {Weak:diff()} [gold]Weak[/gold].<br>[gold]Afterlife[/gold]: Deal {AfterlifeDamage:diff()} damage to a random enemy.<br>*注: 弱体なしの単体妨害＆死後種* | `Weak`: 1(2), `AfterlifeDamage`: 2(3) | B | `ControlCountPower` |
| 13 | `SecondSpark` | 再燃の火花<br>`Second Spark` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを2回与える。<br>このターン[gold]仮HP[/gold]を消費していれば[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>**EN**: Deal {Damage:diff()} damage twice.<br>If you spent [gold]Overheal[/gold] this turn, gain {Overheal:diff()} [gold]Overheal[/gold].<br>*注: 燃料消費後の回収* | `Damage`: 4(6), `Overheal`: 3(4) | A | `OverhealPower` |
| 14 | `HazyStep` | 霧の足取り<br>`Hazy Step` | Skill | `1` | Self | — | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。<br>[gold]手札[/gold]を1枚選んで[gold]廃棄[/gold]する。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold].<br>[gold]Exhaust[/gold] 1 card in hand.<br>*注: 能動廃棄の入口* | `Block`: 7(10) | B | `ControlCountPower` |
| 15 | `VioletLure` | 紫煙の誘い<br>`Violet Lure` | Skill | `1` | Self | — | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。カードを2枚引く。<br>[gold]手札[/gold]を1枚選んで[gold]廃棄[/gold]する。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold]. Draw 2 cards.<br>[gold]Exhaust[/gold] 1 card in hand.<br>*注: 循環＋能動廃棄* | `Block`: 4(7) | B/共通 | `ControlCountPower` |
| 16 | `LifebloodTap` | 命脈の一撃<br>`Lifeblood Tap` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]を2消費して[gold]弱体[/gold]{Vulnerable:diff()}を付与する。<br>**EN**: Deal {Damage:diff()} damage.<br>Spend 2 [gold]Overheal[/gold] to apply {Vulnerable:diff()} [gold]Vulnerable[/gold].<br>*注: アグロ向け弱体付与* | `Damage`: 8(11), `Vulnerable`: 1(2) | A | `OverhealPower`, `ControlCountPower` |
| 17 | `AshDrift` | 灰の漂い<br>`Ash Drift` | Attack | `1` | AllEnemies | Exhaust・Afterlife | **JP**: 敵全体に{Damage:diff()}ダメージを与える。<br>[gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。<br>**EN**: Deal {Damage:diff()} damage to ALL enemies.<br>[gold]Afterlife[/gold]: Deal {AfterlifeDamage:diff()} damage to a random enemy.<br>*注: 複数戦対応の死後種* | `Damage`: 5(8), `AfterlifeDamage`: 2(3) | B | `ControlCountPower` |
| 18 | `CheeryBluff` | 陽気なハッタリ<br>`Cheery Bluff` | Skill | `1` | Self | — | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。<br>クレジットを250得る（1戦上限500）。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold].<br>Gain 250 Creds (max 500 per combat).<br>*注: 500上限遵守の共通資金札* | `Block`: 4(7) | 経済/共通 | — |
| 19 | `SpiritOrb` | 不死のオーブ<br>`Spirit Orb` | Skill | `1(0)` | Self | Exhaust | **JP**: ULTポイントを2得る（[gold]仮死[/gold]中は無効）。<br>カードを1枚引く。<br>**EN**: Gain 2 ULT (disabled during [gold]Not Dead Yet[/gold]).<br>Draw 1 card.<br>*注: 既存キャラ共通のオーブ枠（UGでコスト0・廃棄）* | — | C/共通 | `NotDeadYetPower` |
| 20 | `QuickMending` | 束の間の繕い<br>`Quick Mending` | Skill | `0` | Self | Exhaust | **JP**: [gold]仮HP[/gold]{Overheal:diff()}を得る。<br>**EN**: Gain {Overheal:diff()} [gold]Overheal[/gold].<br>*注: 0コスト廃棄の燃料補給* | `Overheal`: 6(9) | A | `OverhealPower` |

### 8.3 Uncommon（38種）

| # | ID | 日本語名 / 英語名 | 種別 | コスト | 対象 | キーワード | 通常 / UG説明（SmartFormat原典） | SmartFormat変数 | ビルド軸 | 参照パワー |
| ---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `RuseCloud` | ルース・クラウド<br>`Ruse Cloud` | Skill | `1` | Self | Exhaust・Afterlife | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。<br>[gold]死後[/gold]：ランダムな敵1体に[gold]脱力[/gold]1と{AfterlifeDamage:diff()}ダメージを与える。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold].<br>[gold]Afterlife[/gold]: Apply 1 [gold]Weak[/gold] and deal {AfterlifeDamage:diff()} damage to a random enemy.<br>*注: 確定仕様の死後例示カード* | `Block`: 6(9), `AfterlifeDamage`: 2(3) | B | `ControlCountPower` |
| 2 | `EssenceDrain` | エッセンス吸収<br>`Essence Drain` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与え、[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>対象が[gold]弱体[/gold]か[gold]脱力[/gold]ならさらに[gold]仮HP[/gold]{Bonus:diff()}を得る。<br>**EN**: Deal {Damage:diff()} damage and gain {Overheal:diff()} [gold]Overheal[/gold].<br>If the target is [gold]Vulnerable[/gold] or [gold]Weak[/gold], gain {Bonus:diff()} more.<br>*注: デバフ連動の燃料回収* | `Damage`: 8(11), `Overheal`: 3(4), `Bonus`: 3(4) | A | `OverhealPower` |
| 3 | `ButterflySwarm` | 蝶の群れ<br>`Butterfly Swarm` | Attack | `1` | AllEnemies | — | **JP**: 敵全体に{Damage:diff()}ダメージを2回与える。<br>[gold]仮HP[/gold]を3消費して追加で1回与える。<br>**EN**: Deal {Damage:diff()} damage to ALL enemies twice.<br>Spend 3 [gold]Overheal[/gold] to hit 1 more time.<br>*注: 多段消費アグロ* | `Damage`: 4(6) | A | `OverhealPower`, `ControlCountPower` |
| 4 | `FlutterGhost` | フラッター ゴースト<br>`Flutter Ghost` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]を2消費して{Block:diff()}[gold]ブロック[/gold]を得る。<br>**EN**: Deal {Damage:diff()} damage.<br>Spend 2 [gold]Overheal[/gold] to gain {Block:diff()} [gold]Block[/gold].<br>*注: 公式契約ギア武器スキン（半角スペース表記）* | `Damage`: 7(10), `Block`: 4(6) | A | `OverhealPower`, `ControlCountPower` |
| 5 | `MetalWings` | メタルウィング<br>`Metal Wings` | Power | `1` | Self | — | **JP**: [gold]仮HP[/gold]を消費するたび、{Block:diff()}[gold]ブロック[/gold]を得る（毎ターン3回まで）。<br>**EN**: Whenever you spend [gold]Overheal[/gold], gain {Block:diff()} [gold]Block[/gold] (max 3/turn).<br>*注: 公式ガンバディ* | `Block`: 2(3) | A | `OverhealPower`, `MetalWingsPower` |
| 6 | `Gloomheart` | グルームハート<br>`Gloomheart` | Skill | `1` | Self | Exhaust | **JP**: 本HPを3失い（[gold]仮HP[/gold]無視）、[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>ULTポイントを1得る（[gold]仮死[/gold]中は無効）。<br>**EN**: Lose 3 real HP (bypasses [gold]Overheal[/gold]) and gain {Overheal:diff()} [gold]Overheal[/gold].<br>Gain 1 ULT (disabled during [gold]Not Dead Yet[/gold]).<br>*注: 公式スプレー* | `Overheal`: 10(14) | A/C | `OverhealPower`, `NotDeadYetPower` |
| 7 | `WeePunk` | ウィー・パンク<br>`Wee Punk` | Attack | `1` | AnyEnemy | — | **JP**: [gold]仮HP[/gold]が10以上ならコスト0。<br>{Damage:diff()}ダメージを与える。<br>**EN**: Costs 0 if you have 10+ [gold]Overheal[/gold].<br>Deal {Damage:diff()} damage.<br>*注: 公式スプレー* | `Damage`: 7(10) | A | `OverhealPower` |
| 8 | `LeithMural` | リース・ミューラル<br>`Leith Mural` | Power | `1` | Self | — | **JP**: ターン終了時、最初の{Count:diff()}回の[gold]死後[/gold]発動で追加の2[gold]ブロック[/gold]を得る。<br>**EN**: At end of turn, your first {Count:diff()} [gold]Afterlife[/gold] triggers grant 2 extra [gold]Block[/gold].<br>*注: 公式プレイヤーカード（スコットランド・リース地区壁画）* | `Count`: 1(2) | B | `LeithMuralPower` |
| 9 | `TabletopRoll` | 卓上のダイス<br>`Tabletop Roll` | Skill | `1` | Self | Exhaust | **JP**: [gold]仮HP[/gold]{Overheal:diff()}を得る。<br>[gold]筋力[/gold]1・1エナジー・2ドローからランダムに1つ得る。<br>**EN**: Gain {Overheal:diff()} [gold]Overheal[/gold].<br>Randomly gain 1 [gold]Strength[/gold], 1 Energy, or draw 2 cards.<br>*注: TTRPG愛好の原作小ネタ（モーダルなし）* | `Overheal`: 4(8) | 共通 | `OverhealPower` |
| 10 | `LifeExchange` | 命のやり取り<br>`Life Exchange` | Skill | `0` | Self | Exhaust | **JP**: 本HPを{HpLoss:diff()}失う（[gold]仮HP[/gold]無視）。<br>エナジーを1得てカードを2枚引く。<br>**EN**: Lose {HpLoss:diff()} real HP (bypasses [gold]Overheal[/gold]).<br>Gain 1 Energy and draw 2 cards.<br>*注: 確定仕様記載の本HP直接喪失カード* | `HpLoss`: 4(2) | C | — |
| 11 | `ChrysalisShell` | 繭の外殻<br>`Cocoon Shell` | Skill | `2` | Self | — | **JP**: {Block:diff()}[gold]ブロック[/gold]と[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>[gold]手札[/gold]を1枚選んで[gold]廃棄[/gold]する。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold] and {Overheal:diff()} [gold]Overheal[/gold].<br>[gold]Exhaust[/gold] 1 card in hand.<br>*注: 中盤防御＋能動廃棄* | `Block`: 12(16), `Overheal`: 6(8) | A/B | `OverhealPower`, `ControlCountPower` |
| 12 | `SmokeScreen` | 紫煙の幕<br>`Violet Screen` | Skill | `1` | AllEnemies | Exhaust・Afterlife | **JP**: 敵全体に[gold]脱力[/gold]{Weak:diff()}を付与する。<br>[gold]死後[/gold]：{AfterlifeBlock:diff()}[gold]ブロック[/gold]を得る。<br>**EN**: Apply {Weak:diff()} [gold]Weak[/gold] to ALL enemies.<br>[gold]Afterlife[/gold]: Gain {AfterlifeBlock:diff()} [gold]Block[/gold].<br>*注: 全体脱力はプレイ時のみ（死後は2〜3ブロック）* | `Weak`: 1(2), `AfterlifeBlock`: 2(3) | B | `ControlCountPower` |
| 13 | `CrimsonPetal` | 紅の花弁<br>`Crimson Petal` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]を4消費して[gold]弱体[/gold]{Vulnerable:diff()}を付与する。<br>**EN**: Deal {Damage:diff()} damage.<br>Spend 4 [gold]Overheal[/gold] to apply {Vulnerable:diff()} [gold]Vulnerable[/gold].<br>*注: 重い燃料消費の弱体砲* | `Damage`: 10(13), `Vulnerable`: 2(3) | A | `OverhealPower`, `ControlCountPower` |
| 14 | `MothWingDash` | 蛾翼の疾走<br>`Mothwing Dash` | Skill | `1` | Self | — | **JP**: [gold]仮HP[/gold]を3消費して{Block:diff()}[gold]ブロック[/gold]を得て、カードを{Cards:diff()}枚引く。<br>**EN**: Spend 3 [gold]Overheal[/gold] to gain {Block:diff()} [gold]Block[/gold] and draw {Cards:diff()} cards.<br>*注: 高速燃料回転札* | `Block`: 4(6), `Cards`: 2(3) | A | `OverhealPower`, `ControlCountPower` |
| 15 | `AshenEcho` | 灰の残響<br>`Ashen Echo` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]廃棄[/gold]札の[gold]死後[/gold]1枚につきダメージ+{Bonus:diff()}（最大4枚）。<br>**EN**: Deal {Damage:diff()} damage.<br>Deals +{Bonus:diff()} damage per [gold]Afterlife[/gold] card in Exhaust (max 4).<br>*注: 死後枚数参照の攻撃変換* | `Damage`: 8(11), `Bonus`: 2(3) | B | — |
| 16 | `SpectralSpark` | 霊火の煌めき<br>`Spectral Spark` | Attack | `1` | AnyEnemy | Exhaust・Afterlife | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。<br>**EN**: Deal {Damage:diff()} damage.<br>[gold]Afterlife[/gold]: Deal {AfterlifeDamage:diff()} damage to a random enemy.<br>*注: 上位死後アタッカー* | `Damage`: 8(11), `AfterlifeDamage`: 3(4) | B | `ControlCountPower` |
| 17 | `GraveWhisper` | 墓からの囁き<br>`Grave Whisper` | Skill | `1` | Self | Exhaust | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。<br>[gold]ルース[/gold]を手札に戻す（毎ターン1回上限を共有）。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold].<br>Return [gold]Ruse[/gold] to hand (shares the 1/turn cap).<br>*注: 確定復帰補助（廃棄付き）* | `Block`: 6(9) | B | `ControlCountPower` |
| 18 | `SoulFuel` | 魂の燃料<br>`Soul Fuel` | Power | `1` | Self | — | **JP**: [gold]仮HP[/gold]を消費するたび、ランダムな敵1体に{Damage:diff()}ダメージを与える（毎ターン3回まで）。<br>**EN**: Whenever you spend [gold]Overheal[/gold], deal {Damage:diff()} damage to a random enemy (max 3/turn).<br>*注: 燃料アグロの継続火力パワー* | `Damage`: 3(5) | A | `OverhealPower`, `SoulFuelPower` |
| 19 | `HollowVeil` | 虚ろな帳<br>`Hollow Veil` | Power | `1` | Self | — | **JP**: ターン終了時、そのターンにカードを[gold]廃棄[/gold]していれば{Block:diff()}[gold]ブロック[/gold]を得る。<br>**EN**: At end of turn, if you [gold]Exhausted[/gold] a card this turn, gain {Block:diff()} [gold]Block[/gold].<br>*注: 廃棄軸の恒常防御パワー* | `Block`: 5(8) | B | `HollowVeilPower` |
| 20 | `PulseOfRuin` | 破滅の鼓動<br>`Pulse of Ruin` | Attack | `2` | AllEnemies | — | **JP**: 敵全体に{Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]を最大6消費し、2消費ごとに+{Bonus:diff()}ダメージ。<br>**EN**: Deal {Damage:diff()} damage to ALL enemies.<br>Spend up to 6 [gold]Overheal[/gold] for +{Bonus:diff()} damage per 2 spent.<br>*注: 複数敵への燃料バースト* | `Damage`: 12(16), `Bonus`: 2(3) | A | `OverhealPower`, `ControlCountPower` |
| 21 | `TwilightBreeze` | 黄昏の風<br>`Twilight Breeze` | Skill | `1` | Self | Exhaust・Afterlife | **JP**: [gold]仮HP[/gold]{Overheal:diff()}を得る。<br>[gold]死後[/gold]：[gold]仮HP[/gold]{AfterlifeOverheal:diff()}を得る。<br>**EN**: Gain {Overheal:diff()} [gold]Overheal[/gold].<br>[gold]Afterlife[/gold]: Gain {AfterlifeOverheal:diff()} [gold]Overheal[/gold].<br>*注: 混成：死後から仮HPを供給* | `Overheal`: 7(10), `AfterlifeOverheal`: 2(3) | A/B | `OverhealPower`, `ControlCountPower` |
| 22 | `CloverCharm` | クローバーのお守り<br>`Clover Charm` | Skill | `1` | Self | — | **JP**: [gold]仮HP[/gold]{Overheal:diff()}を得る。<br>クレジットを{Creds:diff()}得る（1戦上限500）。<br>**EN**: Gain {Overheal:diff()} [gold]Overheal[/gold].<br>Gain {Creds:diff()} Creds (max 500 per combat).<br>*注: 500上限遵守の中盤資金札* | `Overheal`: 5(8), `Creds`: 250(500) | 経済/A | `OverhealPower` |
| 23 | `DuskBarrage` | 宵闇の連射<br>`Dusk Barrage` | Attack | `1` | RandomEnemy | — | **JP**: ランダムな敵に{Damage:diff()}ダメージを3回与える。<br>[gold]仮HP[/gold]を3消費して追加で1回与える。<br>**EN**: Deal {Damage:diff()} damage to random enemies 3 times.<br>Spend 3 [gold]Overheal[/gold] to hit 1 more time.<br>*注: 多段連射（筋力乗り良好）* | `Damage`: 3(4) | A | `OverhealPower`, `ControlCountPower` |
| 24 | `RestlessAsh` | 眠らぬ灰<br>`Restless Ash` | Power | `1` | Self | — | **JP**: [gold]ルース[/gold]以外のカードを[gold]廃棄[/gold]するたび、ランダムな敵1体に{Damage:diff()}ダメージを与える（毎ターン4回まで）。<br>**EN**: Whenever you [gold]Exhaust[/gold] a non-[gold]Ruse[/gold] card, deal {Damage:diff()} damage to a random enemy (max 4/turn).<br>*注: 廃棄軸の継続火力パワー* | `Damage`: 3(5) | B | `RestlessAshPower` |
| 25 | `PlayfulTaunt` | 軽妙な挑発<br>`Playful Taunt` | Skill | `1` | AnyEnemy | — | **JP**: [gold]脱力[/gold]{Weak:diff()}を付与する。<br>[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>**EN**: Apply {Weak:diff()} [gold]Weak[/gold].<br>Gain {Overheal:diff()} [gold]Overheal[/gold].<br>*注: 強敵向けの単体妨害＋燃料* | `Weak`: 2(3), `Overheal`: 4(6) | A/共通 | `OverhealPower` |
| 26 | `MortalCoil` | 死の螺旋<br>`Mortal Coil` | Attack | `2` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]手札[/gold]を1枚[gold]廃棄[/gold]して[gold]弱体[/gold]{Vulnerable:diff()}を付与する。<br>**EN**: Deal {Damage:diff()} damage.<br>[gold]Exhaust[/gold] 1 card in hand to apply {Vulnerable:diff()} [gold]Vulnerable[/gold].<br>*注: 2コストの重打点＋能動廃棄* | `Damage`: 14(19), `Vulnerable`: 2(3) | B/共通 | `ControlCountPower` |
| 27 | `EdinburghMist` | エディンバラの霧<br>`Edinburgh Mist` | Skill | `1` | Self | Exhaust・Afterlife | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。<br>[gold]死後[/gold]：{AfterlifeBlock:diff()}[gold]ブロック[/gold]を得る。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold].<br>[gold]Afterlife[/gold]: Gain {AfterlifeBlock:diff()} [gold]Block[/gold].<br>*注: 上位死後防御（出身地モチーフ）* | `Block`: 8(11), `AfterlifeBlock`: 2(3) | B | `ControlCountPower` |
| 28 | `ReaperWink` | 死神へのウインク<br>`Reaper's Wink` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>対象が[gold]弱体[/gold]か[gold]脱力[/gold]なら[gold]仮HP[/gold]{Overheal:diff()}を得て1枚引く。<br>**EN**: Deal {Damage:diff()} damage.<br>If the target is [gold]Vulnerable[/gold] or [gold]Weak[/gold], gain {Overheal:diff()} [gold]Overheal[/gold] and draw 1.<br>*注: デバフ連携のテンポ札* | `Damage`: 7(10), `Overheal`: 4(6) | A/共通 | `OverhealPower` |
| 29 | `OverdoseVial` | 過剰摂取<br>`Overdose Vial` | Skill | `1` | Self | Exhaust | **JP**: 現在の[gold]仮HP[/gold]を2倍にする（増加上限{Cap:diff()}）。<br>**EN**: Double your [gold]Overheal[/gold] (max +{Cap:diff()}).<br>*注: 増加量キャップ付き倍加* | `Cap`: 15(25) | A | `OverhealPower` |
| 30 | `WovenSmoke` | 編み上げた煙<br>`Woven Smoke` | Skill | `1` | Self | — | **JP**: [gold]手札[/gold]を最大{Count:diff()}枚[gold]廃棄[/gold]する。<br>廃棄1枚につき{Block:diff()}[gold]ブロック[/gold]を得る。<br>**EN**: [gold]Exhaust[/gold] up to {Count:diff()} cards in hand.<br>Gain {Block:diff()} [gold]Block[/gold] per card Exhausted.<br>*注: 手札整理＋防御変換* | `Count`: 1(2), `Block`: 5(6) | B | `ControlCountPower` |
| 31 | `PetalNeedle` | 花弁の針<br>`Petal Needle` | Attack | `0` | AnyEnemy | Exhaust | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]を2消費してカードを1枚引く。<br>**EN**: Deal {Damage:diff()} damage.<br>Spend 2 [gold]Overheal[/gold] to draw 1 card.<br>*注: 0コスト廃棄の燃料ドロー* | `Damage`: 5(8) | A | `OverhealPower`, `ControlCountPower` |
| 32 | `RoseThorn` | 薔薇の棘<br>`Rose Thorn` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]廃棄[/gold]札1枚につきダメージ+{Bonus:diff()}（最大+{Cap:diff()}）。<br>**EN**: Deal {Damage:diff()} damage.<br>+{Bonus:diff()} damage per card in Exhaust (max +{Cap:diff()}).<br>*注: 廃棄枚数スケーリング攻撃* | `Damage`: 7(10), `Bonus`: 2(3), `Cap`: 12(18) | B | — |
| 33 | `LastGasp` | 最後の喘ぎ<br>`Last Gasp` | Skill | `1` | Self | Exhaust | **JP**: [gold]仮死[/gold]中ならエナジー{Energy:energyIcons()}を得る。<br>そうでなければULTを{Ult:diff()}得る。<br>**EN**: During [gold]Not Dead Yet[/gold], gain {Energy:energyIcons()}.<br>Otherwise, gain {Ult:diff()} ULT.<br>*注: 仮死突入前後どちらでも腐らない設計* | `Energy`: 2(3), `Ult`: 2(3) | C | `NotDeadYetPower` |
| 34 | `GlimmerWing` | 煌めく羽根<br>`Glimmer Wing` | Skill | `1` | Self | — | **JP**: [gold]仮HP[/gold]{Overheal:diff()}を得る。<br>このターン次のアタックダメージ+{Bonus:diff()}。<br>**EN**: Gain {Overheal:diff()} [gold]Overheal[/gold].<br>Your next Attack this turn deals +{Bonus:diff()} damage.<br>*注: 仮死中の火力ブーストとも好相性* | `Overheal`: 5(8), `Bonus`: 4(6) | A/C | `OverhealPower` |
| 35 | `VeiledReload` | 煙中の装填<br>`Veiled Reload` | Skill | `1` | Self | Exhaust（UG: なし） | **JP**: {Block:diff()}[gold]ブロック[/gold]を得る。<br>[gold]ルース[/gold]を手札に戻す（毎ターン1回上限を共有）。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold].<br>Return [gold]Ruse[/gold] to hand (shares the 1/turn cap).<br>*注: UGで廃棄が外れる* | `Block`: 5(8) | B | `ControlCountPower` |
| 36 | `GraveRaffle` | 墓前の賭け<br>`Grave Raffle` | Skill | `1` | Self | — | **JP**: [gold]仮HP[/gold]を3消費してカードを{Cards:diff()}枚引く。<br>その後、[gold]手札[/gold]を1枚選んで[gold]廃棄[/gold]する。<br>**EN**: Spend 3 [gold]Overheal[/gold] to draw {Cards:diff()} cards.<br>Then [gold]Exhaust[/gold] 1 card in hand.<br>*注: A軸とB軸を結ぶ混成札* | `Cards`: 2(3) | A/B | `OverhealPower`, `ControlCountPower` |
| 37 | `CasketKick` | 棺蹴り<br>`Casket Kick` | Attack | `2` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>ミニオン以外の敵を倒すと[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>**EN**: Deal {Damage:diff()} damage.<br>If this kills a non-Minion, gain {Overheal:diff()} [gold]Overheal[/gold].<br>*注: 複数戦・トドメ用高打点（単体戦でも素打点あり）* | `Damage`: 16(22), `Overheal`: 8(12) | A/C | `OverhealPower` |
| 38 | `ShatteredGlass` | 砕けた砂時計<br>`Cracked Glass` | Skill | `1` | RandomEnemy | Exhaust | **JP**: [gold]仮HP[/gold]をすべて消費し、1につきランダムな敵に{Damage:diff()}ダメージ（最大{Cap:diff()}）。<br>**EN**: Spend ALL [gold]Overheal[/gold]. Deal {Damage:diff()} damage to random enemies per point (max {Cap:diff()}).<br>*注: 仮HP全放出のフィニッシャー（砂時計欠片とも連動）* | `Damage`: 2(3), `Cap`: 30(45) | A/C | `OverhealPower`, `ControlCountPower` |

### 8.4 Rare（30種）

| # | ID | 日本語名 / 英語名 | 種別 | コスト | 対象 | キーワード | 通常 / UG説明（SmartFormat原典） | SmartFormat変数 | ビルド軸 | 参照パワー |
| ---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `Metamorphosis` | ローズ・メタモルフォーゼ<br>`Rose Metamorphosis` | Power | `2(1)` | Self | — | **JP**: ターン開始時、[gold]仮HP[/gold]を4消費して[gold]筋力[/gold]1を得てカードを1枚引く。<br>**EN**: At turn start, spend 4 [gold]Overheal[/gold] to gain 1 [gold]Strength[/gold] and draw 1 card.<br>*注: バニラ『Metamorphosis / 羽化』回避のため表示名変更* | — | A | `OverhealPower`, `ControlCountPower`, `MetamorphosisPower` |
| 2 | `BeyondTheGrave` | 墓場の向こうから<br>`Beyond the Grave` | Power | `2(1)` | Self | — | **JP**: 各ターン最初の{Count:diff()}枚の[gold]死後[/gold]効果が追加で1回発動する。<br>**EN**: Your first {Count:diff()} [gold]Afterlife[/gold] cards each turn trigger 1 extra time.<br>*注: 再帰なし・回数上限付き死後倍化* | `Count`: 2(3) | B | `BeyondTheGravePower` |
| 3 | `DefyDeath` | 死への反逆<br>`Defy Death` | Skill | `1` | Self | Exhaust | **JP**: このターン致死ダメージを受けたとき、HP1で耐え[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>（1戦1回・[gold]仮死[/gold]より先に発動する）<br>**EN**: This turn, fatal damage leaves you at 1 HP and grants {Overheal:diff()} [gold]Overheal[/gold].<br>(1/combat; triggers before [gold]Not Dead Yet[/gold].)<br>*注: ULTトークン非生成の生存保険* | `Overheal`: 8(12) | C | `OverhealPower`, `DefyDeathPower` |
| 4 | `ShanghaiTripleSmoke` | 上海トリプルスモーク<br>`Shanghai Triple Smoke` | Skill | `2(1)` | Self | Exhaust | **JP**: [gold]手札[/gold]を最大2枚[gold]廃棄[/gold]する。<br>[gold]廃棄[/gold]札の[gold]死後[/gold]を最大3枚まで即時発動する。<br>**EN**: [gold]Exhaust[/gold] up to 2 cards in hand.<br>Immediately trigger up to 3 [gold]Afterlife[/gold] cards in Exhaust.<br>*注: VCT Masters Shanghai舞台着想（個別選手・試合は未特定として§2明記）* | — | B | `ControlCountPower` |
| 5 | `SeoulLotusClutch` | ソウル・ロータスクラッチ<br>`Seoul Lotus Clutch` | Attack | `2` | AllEnemies | — | **JP**: 敵全体に{Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]を4消費するたび（最大8）、1エナジーと+{Bonus:diff()}ダメージ。<br>**EN**: Deal {Damage:diff()} damage to ALL enemies.<br>Up to twice, spend 4 [gold]Overheal[/gold] for 1 Energy and +{Bonus:diff()} damage.<br>*注: VCT Champions Seoul/Lotus舞台着想（個別試合は未特定として§2明記）* | `Damage`: 10(14), `Bonus`: 4(6) | A/C | `OverhealPower`, `ControlCountPower` |
| 6 | `ImmortalPistolEco` | 不滅のピストルエコ<br>`Immortal Pistol Eco` | Attack | `0` | AnyEnemy | Exhaust | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]エコ[/gold]装備中なら[gold]仮HP[/gold]{Overheal:diff()}と{Creds:diff()}クレジットを得る（上限500）。<br>**EN**: Deal {Damage:diff()} damage.<br>With [gold]Eco[/gold], gain {Overheal:diff()} [gold]Overheal[/gold] and {Creds:diff()} Creds (max 500).<br>*注: ランク・大会ピストルエコ着想（個別試合は未特定として§2明記）* | `Damage`: 8(12), `Overheal`: 6(9), `Creds`: 250(500) | 経済/A | `CloveEcoPower`, `OverhealPower` |
| 7 | `MyTurnNow` | 今度はボクの番<br>`My Turn Now` | Attack | `2` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]仮死[/gold]中ならダメージが2倍になる。<br>**EN**: Deal {Damage:diff()} damage.<br>Deals double damage during [gold]Not Dead Yet[/gold].<br>*注: 公式ULT敵側セリフ由来* | `Damage`: 20(28) | C | `NotDeadYetPower` |
| 8 | `BackLikeNeverLeft` | ただいま、死神さん<br>`Back Like Never Left` | Skill | `1` | Self | Exhaust | **JP**: 自身の[gold]弱体[/gold]と[gold]脱力[/gold]をすべて解除し、[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>**EN**: Remove all [gold]Vulnerable[/gold] and [gold]Weak[/gold] from yourself. Gain {Overheal:diff()} [gold]Overheal[/gold].<br>*注: 公式蘇生セリフ由来（本HP回復なし）* | `Overheal`: 10(15) | A/C | `OverhealPower` |
| 9 | `CrimsonCocoon` | 深紅の繭<br>`Crimson Cocoon` | Power | `2(1)` | Self | — | **JP**: [gold]死後[/gold]カードを[gold]廃棄[/gold]するたび、[gold]仮HP[/gold]{Overheal:diff()}を得る（毎ターン3回まで）。<br>**EN**: Whenever you [gold]Exhaust[/gold] an [gold]Afterlife[/gold] card, gain {Overheal:diff()} [gold]Overheal[/gold] (max 3/turn).<br>*注: B軸からA軸への橋渡しレア* | `Overheal`: 4(6) | A/B | `OverhealPower`, `CrimsonCocoonPower` |
| 10 | `EternalBloom` | 永遠の開花<br>`Eternal Bloom` | Power | `2(1)` | Self | — | **JP**: ターン開始時、[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>ターン終了時、[gold]ブロック[/gold]を最大{Keep:diff()}持ち越す。<br>**EN**: At turn start, gain {Overheal:diff()} [gold]Overheal[/gold].<br>At turn end, keep up to {Keep:diff()} [gold]Block[/gold].<br>*注: 長期戦安定パワー* | `Overheal`: 4(6), `Keep`: 5(8) | A/共通 | `OverhealPower`, `EternalBloomPower` |
| 11 | `Heartstopper` | ハートストッパー<br>`Heartstopper` | Attack | `2` | AnyEnemy | — | **JP**: 本HPを4失う（[gold]仮HP[/gold]無視）。<br>{Damage:diff()}ダメージと[gold]弱体[/gold]{Vulnerable:diff()}を付与する。<br>**EN**: Lose 4 real HP (bypasses [gold]Overheal[/gold]).<br>Deal {Damage:diff()} damage and apply {Vulnerable:diff()} [gold]Vulnerable[/gold].<br>*注: 直接HP喪失のリスク・リターン砲* | `Damage`: 18(24), `Vulnerable`: 3(4) | C | — |
| 12 | `SpectralWaltz` | 霊体のワルツ<br>`Spectral Waltz` | Skill | `2` | Self | Exhaust | **JP**: [gold]霊体[/gold]{IntangiblePower:diff()}を得る。<br>カードを1枚引く。<br>**EN**: Gain {IntangiblePower:diff()} [gold]Intangible[/gold].<br>Draw 1 card.<br>*注: バニラ霊体付与＋ドロー* | `IntangiblePower`: 1(2) | C | `IntangiblePower` |
| 13 | `NoRestForTheDead` | 死者に安息なし<br>`No Rest for the Dead` | Skill | `1` | Self | Exhaust | **JP**: [gold]廃棄[/gold]札の[gold]死後[/gold]カードを最大{Count:diff()}枚まで今すぐ発動する。<br>**EN**: Trigger up to {Count:diff()} [gold]Afterlife[/gold] cards in Exhaust right now.<br>*注: 死後軸の大型フィニッシャー* | `Count`: 5(7) | B | — |
| 14 | `MothQueen` | 蛾の女王<br>`Moth Queen` | Power | `3(2)` | Self | — | **JP**: [gold]仮HP[/gold]を得るたび、ランダムな敵1体に{Damage:diff()}ダメージを与える（毎ターン4回まで）。<br>**EN**: Whenever you gain [gold]Overheal[/gold], deal {Damage:diff()} damage to a random enemy (max 4/turn).<br>*注: 仮HP供給を直接火力へ変換* | `Damage`: 3(4) | A | `OverhealPower`, `MothQueenPower` |
| 15 | `BorrowedHeart` | 借り物の心臓<br>`Borrowed Heart` | Skill | `1` | Self | Exhaust | **JP**: [gold]仮HP[/gold]をすべて消費し、5消費ごとにエナジー1（最大3）を得てカードを{Cards:diff()}枚引く。<br>**EN**: Spend ALL [gold]Overheal[/gold]. Gain 1 Energy per 5 spent (max 3) and draw {Cards:diff()} cards.<br>*注: 大量仮HPのバースト変換* | `Cards`: 2(3) | A | `OverhealPower`, `ControlCountPower` |
| 16 | `RoseThorns` | 棘の王冠<br>`Crown of Thorns` | Attack | `2` | AllEnemies | — | **JP**: 本HPを{HpLoss:diff()}失い（[gold]仮HP[/gold]無視）、敵全体に{Damage:diff()}ダメージ。<br>[gold]仮死[/gold]中なら2回与える。<br>**EN**: Lose {HpLoss:diff()} real HP (bypasses [gold]Overheal[/gold]). Deal {Damage:diff()} damage to ALL enemies.<br>Hits twice during [gold]Not Dead Yet[/gold].<br>*注: 仮死中の全体スイープ* | `HpLoss`: 3(2), `Damage`: 14(18) | C | `NotDeadYetPower` |
| 17 | `GhostlyEncore` | 亡霊のアンコール<br>`Ghostly Encore` | Skill | `1(0)` | Self | Exhaust | **JP**: 捨て札からランダムな[gold]死後[/gold]カードを最大{Count:diff()}枚[gold]廃棄[/gold]札へ送る。<br>**EN**: Move up to {Count:diff()} random [gold]Afterlife[/gold] cards from Discard to Exhaust.<br>*注: 捨て札の死後を即座に起動圏内へ* | `Count`: 2(3) | B | `ControlCountPower` |
| 18 | `SoulBurn` | 魂の燃焼<br>`Soul Burn` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]を最大10消費し、1につき+{Bonus:diff()}ダメージ。<br>**EN**: Deal {Damage:diff()} damage.<br>Spend up to 10 [gold]Overheal[/gold] for +{Bonus:diff()} damage per point.<br>*注: 単体向け燃料フィニッシャー* | `Damage`: 12(16), `Bonus`: 2(3) | A | `OverhealPower`, `ControlCountPower` |
| 19 | `UndyingGrin` | 不敵な笑み<br>`Undying Grin` | Power | `2(1)` | Self | — | **JP**: [gold]仮HP[/gold]6を得る。<br>[gold]仮死[/gold]中、すべてのアタックのダメージ+{Bonus:diff()}。<br>**EN**: Gain 6 [gold]Overheal[/gold].<br>During [gold]Not Dead Yet[/gold], your Attacks deal +{Bonus:diff()} damage.<br>*注: 仮死生還を一気に近づけるパワー* | `Bonus`: 5(8) | C | `OverhealPower`, `NotDeadYetPower`, `UndyingGrinPower` |
| 20 | `VioletTempest` | 紫煙の嵐<br>`Violet Tempest` | Skill | `2` | AllEnemies | Exhaust・Afterlife | **JP**: 敵全体に[gold]脱力[/gold]{Weak:diff()}と[gold]弱体[/gold]{Vulnerable:diff()}を付与する。<br>[gold]死後[/gold]：ランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。<br>**EN**: Apply {Weak:diff()} [gold]Weak[/gold] and {Vulnerable:diff()} [gold]Vulnerable[/gold] to ALL enemies.<br>[gold]Afterlife[/gold]: Deal {AfterlifeDamage:diff()} damage to a random enemy.<br>*注: 死後効果は控えめ単体ダメージ* | `Weak`: 2(3), `Vulnerable`: 2(3), `AfterlifeDamage`: 3(4) | B/共通 | `ControlCountPower` |
| 21 | `ButterflyKnifeDance` | 蝶舞の乱撃<br>`Fluttering Volley` | Attack | `X` | RandomEnemy | — | **JP**: ランダムな敵に6ダメージを与え、[gold]仮HP[/gold]2を得る。<br>これを{IfUpgraded:show:X+1\|X}回繰り返す。<br>**EN**: Deal 6 damage to a random enemy and gain 2 [gold]Overheal[/gold].<br>Repeat {IfUpgraded:show:X+1\|X} times.<br>*注: Xコスト（UGでX+1・X=0でもUG時は1回発動）* | — | A | `OverhealPower` |
| 22 | `BloodPrice` | 血の対価<br>`Blood Price` | Skill | `0` | Self | Exhaust | **JP**: 本HPを{HpLoss:diff()}失う（[gold]仮HP[/gold]無視）。<br>エナジー{Energy:energyIcons()}を得る。<br>**EN**: Lose {HpLoss:diff()} real HP (bypasses [gold]Overheal[/gold]).<br>Gain {Energy:energyIcons()}.<br>*注: 爆発力のある直接HPコスト札* | `HpLoss`: 5(3), `Energy`: 2 | C | — |
| 23 | `AshenSovereign` | 灰の支配者<br>`Ashen Sovereign` | Power | `2` | Self | — | **JP**: [gold]支配カウント[/gold]の閾値が1になる（毎ターン1回上限は維持）。<br>[gold]ルース[/gold]復帰時、[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>**EN**: [gold]Control Count[/gold] threshold becomes 1 (still 1/turn max).<br>When [gold]Ruse[/gold] returns, gain {Overheal:diff()} [gold]Overheal[/gold].<br>*注: シグネチャー復帰の安定化* | `Overheal`: 4(7) | B/共通 | `ControlCountPower`, `OverhealPower`, `AshenSovereignPower` |
| 24 | `DeadlyJoke` | 命がけの冗談<br>`Deadly Joke` | Attack | `1` | AnyEnemy | — | **JP**: HP10以下か[gold]仮死[/gold]中ならコスト0。<br>{Damage:diff()}ダメージを与える。条件達成時は追加で+{Bonus:diff()}ダメージ。<br>**EN**: Costs 0 at 10 HP or less or in [gold]Not Dead Yet[/gold].<br>Deal {Damage:diff()} damage (+{Bonus:diff()} if active).<br>*注: ドローなしのためループ不可* | `Damage`: 14(19), `Bonus`: 6(8) | C | `NotDeadYetPower` |
| 25 | `FunerealBloom` | 葬列の花<br>`Funereal Bloom` | Skill | `2` | Self | Exhaust | **JP**: [gold]手札[/gold]のスキルを最大{Count:diff()}枚[gold]廃棄[/gold]する。<br>廃棄1枚につき{Block:diff()}[gold]ブロック[/gold]と[gold]仮HP[/gold]{Overheal:diff()}を得る。<br>**EN**: [gold]Exhaust[/gold] up to {Count:diff()} Skills in hand.<br>Gain {Block:diff()} [gold]Block[/gold] and {Overheal:diff()} [gold]Overheal[/gold] per Skill.<br>*注: 大量廃棄から攻防転換* | `Count`: 4(5), `Block`: 6(8), `Overheal`: 4(5) | B/A | `OverhealPower`, `ControlCountPower` |
| 26 | `ScottishGrit` | スコティッシュの意地<br>`Scottish Grit` | Power | `1` | Self | — | **JP**: ターン終了時、残った[gold]ブロック[/gold]を最大{Cap:diff()}まで[gold]仮HP[/gold]に変換する。<br>**EN**: At end of turn, convert up to {Cap:diff()} unused [gold]Block[/gold] into [gold]Overheal[/gold].<br>*注: ブロック軸と仮HP軸の架け橋* | `Cap`: 5(8) | A/共通 | `OverhealPower`, `ScottishGritPower` |
| 27 | `LastLaugh` | 最後の笑い<br>`Last Laugh` | Attack | `2` | AllEnemies | — | **JP**: 敵全体に{Damage:diff()}ダメージを与える。<br>[gold]廃棄[/gold]札1枚につき+{Bonus:diff()}ダメージ（最大+{Cap:diff()}）。<br>**EN**: Deal {Damage:diff()} damage to ALL enemies.<br>+{Bonus:diff()} damage per card in Exhaust (max +{Cap:diff()}).<br>*注: 廃棄軸の全体フィニッシャー* | `Damage`: 16(22), `Bonus`: 1(2), `Cap`: 15(25) | B | — |
| 28 | `SpectralAegis` | 霊体の守護<br>`Spectral Aegis` | Skill | `2` | Self | Exhaust | **JP**: {Block:diff()}[gold]ブロック[/gold]と[gold]霊体[/gold]{IntangiblePower}を得る。<br>**EN**: Gain {Block:diff()} [gold]Block[/gold] and {IntangiblePower} [gold]Intangible[/gold].<br>*注: バニラ霊体とブロックの複合防御* | `Block`: 10(16), `IntangiblePower`: 1 | C | `IntangiblePower` |
| 29 | `DyingLight` | 消えゆく灯火<br>`Dying Light` | Skill | `1` | Self | Exhaust | **JP**: 本HPを3失う（[gold]仮HP[/gold]無視）。<br>ULTポイントを{Ult:diff()}得る（[gold]仮死[/gold]中は無効）。<br>**EN**: Lose 3 real HP (bypasses [gold]Overheal[/gold]).<br>Gain {Ult:diff()} ULT (disabled during [gold]Not Dead Yet[/gold]).<br>*注: 仮死を急ぐ高リスク加速札* | `Ult`: 3(4) | C | `NotDeadYetPower` |
| 30 | `SovereignSmoke` | 霧の戴冠<br>`Crown of Smoke` | Power | `1` | Self | — | **JP**: [gold]ルース[/gold]の[gold]死後[/gold]が発動するたび、[gold]仮HP[/gold]{Overheal:diff()}を得てランダムな敵1体に{Damage:diff()}ダメージを与える。<br>**EN**: Whenever [gold]Ruse[/gold]'s [gold]Afterlife[/gold] triggers, gain {Overheal:diff()} [gold]Overheal[/gold] and deal {Damage:diff()} damage to a random enemy.<br>*注: シグネチャー死後特化パワー* | `Overheal`: 2(3), `Damage`: 2(3) | B | `OverhealPower`, `SovereignSmokePower` |

### 8.5 Ancient（2種）

| # | ID | 日本語名 / 英語名 | 種別 | コスト | 対象 | キーワード | 通常 / UG説明（SmartFormat原典） | SmartFormat変数 | ビルド軸 | 参照パワー |
| ---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `ButterflyAscension` | 蝶の昇天<br>`Butterfly Ascension` | Attack | `1` | AnyEnemy | — | **JP**: {Damage:diff()}ダメージを与える。<br>[gold]仮HP[/gold]{Overheal:diff()}を得てカードを1枚引く。<br>**EN**: Deal {Damage:diff()} damage.<br>Gain {Overheal:diff()} [gold]Overheal[/gold] and draw 1 card.<br>*注: 古代の牙：PickMeUpから変化（強化引継）* | `Damage`: 10(14), `Overheal`: 8(12) | A/共通 | `OverhealPower` |
| 2 | `ImmortalGrimoire` | 不滅の魔導書<br>`Immortal Grimoire` | Skill | `1` | Self | Exhaust・Afterlife | **JP**: [gold]仮HP[/gold]{Overheal:diff()}を得て[gold]死後[/gold]を最大{Count:diff()}枚即時発動する。<br>[gold]死後[/gold]：[gold]仮HP[/gold]{AfterlifeOverheal:diff()}を得てランダムな敵1体に{AfterlifeDamage:diff()}ダメージを与える。<br>**EN**: Gain {Overheal:diff()} [gold]Overheal[/gold] and trigger up to {Count:diff()} [gold]Afterlife[/gold] cards.<br>[gold]Afterlife[/gold]: Gain {AfterlifeOverheal:diff()} [gold]Overheal[/gold] and deal {AfterlifeDamage:diff()} damage to a random enemy.<br>*注: 薄汚れた本（ITomeCard・強化済み入手）* | `Overheal`: 6(9), `Count`: 2(3), `AfterlifeOverheal`: 3(4), `AfterlifeDamage`: 3(4) | B/A | `OverhealPower`, `ControlCountPower` |

### 8.6 Token（1種）

| # | ID | 日本語名 / 英語名 | 種別 | コスト | 対象 | キーワード | 通常 / UG説明（SmartFormat原典） | SmartFormat変数 | ビルド軸 | 参照パワー |
| ---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `NotDeadYet` | ノット・デッド・イェット<br>`Not Dead Yet` | Skill | `-1` | Self | Unplayable・Retain・Exhaust | **JP**: 致死ダメージで自動発動する。HP1で2ターンの[gold]仮死[/gold]に入る。<br>[gold]霊体[/gold]{IntangiblePower}と[gold]仮HP[/gold]{Overheal:diff()}を得て[gold]ブロック[/gold]系カードを[gold]廃棄[/gold]札へ退避する。<br>**EN**: Auto-triggers on lethal damage: enter [gold]Not Dead Yet[/gold] at 1 HP for 2 turns.<br>Gain {IntangiblePower} [gold]Intangible[/gold] and {Overheal:diff()} [gold]Overheal[/gold]; banish [gold]Block[/gold] cards.<br>*注: ULTカード（生還時に霊体終了・クリサリス時は追加仮HP5・必要7pt）* | `IntangiblePower`: 2, `Overheal`: 10(15) | C | `NotDeadYetPower`, `IntangiblePower`, `OverhealPower` |

### 8.7 Buy（4種）

| # | ID | 日本語名 / 英語名 | 種別 | コスト | 対象 | キーワード | 通常 / UG説明（SmartFormat原典） | SmartFormat変数 | ビルド軸 | 参照パワー |
| ---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `CloveBuyEco` | エコ<br>`Eco` | Skill | `0` | Self | — | **JP**: 0クレジット。効果はない。<br>[gold]エコ・スモーク[/gold]のコストが0になる。<br>**EN**: 0 Creds. No combat effect.<br>[gold]Eco Smoke[/gold] costs 0.<br>*注: WeaponTier.Eco (0)* | — | 経済 | `CloveEcoPower` |
| 2 | `CloveBuyShorty` | ショーティー<br>`Shorty` | Skill | `0` | Self | — | **JP**: 1000クレジット。開幕に[gold]仮HP[/gold]6を得る。<br>[gold]仮HP[/gold]がある間、各ターン最初のアタックダメージが+3される。<br>**EN**: 1000 Creds. Start with 6 [gold]Overheal[/gold].<br>While you have [gold]Overheal[/gold], your first Attack each turn deals +3 damage.<br>*注: WeaponTier.Shorty = 9* | — | 経済/A | `CloveShortyPower`, `OverhealPower` |
| 3 | `CloveBuySpectre` | スペクター<br>`Spectre` | Skill | `0` | Self | — | **JP**: 2000クレジット。[gold]仮HP[/gold]がある間、全アタックダメージが+2される。<br>カードを[gold]廃棄[/gold]するたび、[gold]仮HP[/gold]1を得る（毎ターン3回まで）。<br>**EN**: 2000 Creds. While you have [gold]Overheal[/gold], ALL Attacks deal +2 damage.<br>Gain 1 [gold]Overheal[/gold] on [gold]Exhaust[/gold] (max 3/turn).<br>*注: WeaponTier.Spectre = 10* | — | 経済/A/B | `CloveSpectrePower`, `OverhealPower` |
| 4 | `CloveBuyJudge` | ジャッジ<br>`Judge` | Skill | `0` | Self | — | **JP**: 3000クレジット（[gold]クリサリス[/gold]で解禁）。<br>ターン終了時、[gold]死後[/gold]発動のたび敵全体に2ダメージと[gold]仮HP[/gold]1を得る（最大5回）。<br>**EN**: 3000 Creds (needs [gold]Chrysalis[/gold]).<br>End of turn: each [gold]Afterlife[/gold] trigger deals 2 damage to ALL and grants 1 [gold]Overheal[/gold] (max 5).<br>*注: WeaponTier.Judge = 11* | — | 経済/B | `CloveJudgePower`, `OverhealPower` |

---

## 9. ローカライズ確定定義

### 9.1 `characters.json`（`STSVALOMOD-CLOVE_CHARACTER` 全15キー）

選択画面紹介文（`.description`）は2行以内に収めています。

| キー | 日本語（`jpn/characters.json`） | 英語（`eng/characters.json`） |
| :--- | :--- | :--- |
| `STSVALOMOD-CLOVE_CHARACTER.title` | クローヴ | Clove |
| `STSVALOMOD-CLOVE_CHARACTER.titleObject` | クローヴ | Clove |
| `STSVALOMOD-CLOVE_CHARACTER.shortTitle` | クローヴ | Clove |
| `STSVALOMOD-CLOVE_CHARACTER.description` | 仮HPを燃料に攻め、廃棄札で死後を発動する。<br>致死ダメージで仮死に入り、条件達成で生還する。 | Spend Overheal as fuel and trigger Afterlife from Exhaust.<br>Fatal damage triggers Not Dead Yet; survive to heal back. |
| `STSVALOMOD-CLOVE_CHARACTER.pronounObject` | 彼ら | them |
| `STSVALOMOD-CLOVE_CHARACTER.possessiveAdjective` | 彼らの | their |
| `STSVALOMOD-CLOVE_CHARACTER.pronounPossessive` | 彼らのもの | theirs |
| `STSVALOMOD-CLOVE_CHARACTER.pronounSubject` | 彼ら | they |
| `STSVALOMOD-CLOVE_CHARACTER.goldMonologue` | へえ、ピカピカのコインだ。エディンバラでも使えるかな？ | Oh, shiny coins! Reckon these spend back in Edinburgh? |
| `STSVALOMOD-CLOVE_CHARACTER.eventDeathPrevention` | おっと、まだ終わらないよ！ ボク、しぶといんだ。 | Och, not done yet! I’m a stubborn sort. |
| `STSVALOMOD-CLOVE_CHARACTER.aromaPrinciple` | 雨上がりのスモークと、少し焦げた蝶の羽の香り。 | Smoke after rain and a faint whiff of singed wings. |
| `STSVALOMOD-CLOVE_CHARACTER.cardsModifierTitle` | クローヴのカード | Clove Cards |
| `STSVALOMOD-CLOVE_CHARACTER.cardsModifierDescription` | 仮HPと死後を扱うクローヴのカードを報酬に追加する。 | Add Clove's Overheal and Afterlife cards to the reward pool. |
| `STSVALOMOD-CLOVE_CHARACTER.banter.alive.endTurnPing` | 早く行こうよ、退屈で死んじゃうって。 | Come on, I’m dying of boredom here! |
| `STSVALOMOD-CLOVE_CHARACTER.banter.dead.endTurnPing` | 大丈夫、スモークはボクが焚くから勝ってきて！ | Don’t worry, I’ve got the smokes—go win the round! |

### 9.2 `ancients.json`（建築家掛け合い 全4キー）

| キー | 日本語（`jpn/ancients.json`） | 英語（`eng/ancients.json`） |
| :--- | :--- | :--- |
| `THE_ARCHITECT.talk.STSVALOMOD-CLOVE_CHARACTER.0-0r.char` | やあ、この塔おもしろいね。死んでもやり直せる？ | Hullo! Neat spire. Do I get another go if I pop off? |
| `THE_ARCHITECT.talk.STSVALOMOD-CLOVE_CHARACTER.0-0r.next` | 死を弄ぶ者に、永遠は重かろう。 | Eternity weighs heavy on one who toys with death. |
| `THE_ARCHITECT.talk.STSVALOMOD-CLOVE_CHARACTER.0-1r.ancient` | ならば、本当に終わらせてみせよう。 | Then let me show you a proper ending. |
| `THE_ARCHITECT.talk.STSVALOMOD-CLOVE_CHARACTER.0-attack` | やられたと思った？ 次はボクの番！ | You had your fun, my turn! |

### 9.3 `static_hover_tips.json`（4種 / 全8キー）

| キープレフィックス | `title`（JP / EN） | `description`（JP / EN） |
| :--- | :--- | :--- |
| `STSVALOMOD-AFTERLIFE` | `死後` / `Afterlife` | **JP**: [gold]廃棄[/gold]札にある間だけ有効。ターン終了時に毎回1回ずつ自動発動する。捨て札や山札では発動しない。<br>**EN**: Active only in the [gold]Exhaust[/gold] pile. Auto-triggers once at end of each turn. Inactive in Discard or Draw. |
| `STSVALOMOD-OVERHEAL` | `仮HP` / `Overheal` | **JP**: 被弾時、[gold]ブロック[/gold]の次・本HPより先にダメージを吸収する。ターン跨ぎで減衰しない。カード効果の自動燃料として消費でき、本HP直接喪失は防げない。<br>**EN**: Absorbs damage after [gold]Block[/gold] and before real HP. Does not decay between turns. Spent automatically as fuel; bypassed by direct HP loss. |
| `STSVALOMOD-NOT_DEAD_YET` | `仮死` / `Not Dead Yet` | **JP**: 致死ダメージで2ターンの[gold]仮死[/gold]に入る。毎ターン[E]+1、[gold]霊体[/gold]を獲得し、[gold]ブロック[/gold]系カードを[gold]廃棄[/gold]札へ退避。敵1体撃破かHPバー上の目標ゲージ達成で生還し、[gold]霊体[/gold]も終了する（本HP回復50%切り上げは1戦1回）。未達なら死亡。<br>**EN**: Fatal damage starts 2 turns of [gold]Not Dead Yet[/gold]: +1 [E]/turn, [gold]Intangible[/gold], and Block cards banished to Exhaust. Kill 1 enemy or fill the goal gauge above your HP bar to survive and end [gold]Intangible[/gold] (50% Max HP heal once/combat), or die. |
| `STSVALOMOD-CLOVE_ULT` | `ノット・デッド・イェット` / `Not Dead Yet (ULT)` | **JP**: 毎ターン初めて[gold]仮HP[/gold]を消費すると1ポイント、ミニオン以外の撃破は本人2・味方1（自然上限は毎ターン2）。7で[gold]ノット・デッド・イェット[/gold]を手札に得る。[gold]仮死[/gold]中は一切たまらない。<br>**EN**: First [gold]Overheal[/gold] spend each turn grants 1 point; non-Minion kills grant 2 (1 to allies). Natural cap 2/turn. At 7, gain [gold]Not Dead Yet[/gold]. All gain stops during [gold]Not Dead Yet[/gold]. |

---

## 10. 共通基盤（`Core/`）拡張点・安全境界

### 10.1 拡張対象ファイル

1. **`StSValoModCode/Core/Rules/ValoCombatRules.cs`**:
   - `WeaponTier` へ `Shorty = 9`、`Spectre = 10`、`Judge = 11` を追加し、`GetWeaponCost` と `CanSelectWeapon`（`WeaponTier.Judge` を `hasOperatorUnlock` 対象に追加）を更新する。
   - `ControlState`（閾値2、`AshenSovereign` 中は1、毎ターン復帰上限1）を `DefenseState` / `ReconState` と並列の純粋ルールクラスとして追加する。
   - `UltChargeState` へクローヴ用の自然獲得入口（初仮HP消費 `+1`、`仮死` 中の自然・直接すべて拒否フラグ `IsSuspendedDeath`）を追加する。
2. **`StSValoModCode/Core/ValoPlayerData.cs`**:
   - `CombatTurnFlags` へクローヴ固有状態（`Control`、`OverhealSpentThisTurn`、`OverhealSpendCount`、`ExhaustTriggersThisTurn`、`DefyDeathTriggeredThisCombat`、`NotDeadYetRevivedThisCombat`、`NotDeadYetDamageDealt`、`BanishedDefenseCards`、`BanishingDefense`、`ShortyUsedThisTurn`、`SpectreTriggersThisTurn`、`JudgeTriggersThisTurn`、`MetalWingsTriggersThisTurn`、`SoulFuelTriggersThisTurn`、`RestlessAshTriggersThisTurn`、`CrimsonCocoonTriggersThisTurn`、`MothQueenTriggersThisTurn`、`EdinburghGrimoireUsedThisCombat`、`HourglassShardUsedThisTurn`）をプレイヤー単位で分離保持する。
3. **`StSValoModCode/Core/Economy/BuyMenuHelper.cs`**:
   - `CloveCharacter` 分岐を追加し、Jett・Chamber・Fade の既存分岐を変更しない。
4. **`StSValoModCode/Core/ValoCombatDirector.cs`**:
   - `CloveCharacter` 時は攻撃ブロック破壊・単発10+の汎用 ULT 獲得をスキップする。
   - `ShouldDie` / `AfterPreventingDeath` フックで `DefyDeathPower` → `NotDeadYet` の優先順を安全に解決する。
   - `BeforeSideTurnEnd` で廃棄札の `Afterlife` カードを順次解決し、`BeyondTheGravePower` はターン終了時の自動発動にのみ適用する（手動発動カードとの再帰爆発を防ぐ）。

### 10.2 安全境界・エッジケース

- **手札上限10枚**: `ULT（NotDeadYet） → シグネチャー（Ruse） → その他` の優先順で `PendingCardReturns` から空き発生時に復帰する。`NotDeadYet` が既に手札にあれば複製しない。
- **Co-op 分離**: `仮HP`・`霊殻`・`仮死`・`支配カウント`・`BanishedDefenseCards`・`NotDeadYetRevivedThisCombat`・各種回数上限はすべて `Player` 単位で独立管理する。
- **無限ループ防止**: `Ruse` 自身の廃棄では `ControlCount`・`RestlessAsh` を進めない。`NotDeadYet` のブロック退避中は `BanishingDefense = true` として連鎖トリガーを止める。
- **仮死×本HP直接喪失**: 仮死中（本HP1）で `血の対価` などの本HP直接喪失を使うと、0以下になり死亡判定へ進むため、`霊殻` がある場合は本HP喪失と被弾ダメージの扱いをテストで明示固定する（本仕様では直接HP喪失は `霊殻` もバイパスする）。
- **Harmony パッチ Null ガード**: `NotDeadYet` 特別枠、仮死インジケータ、仮HPバー表示などの Postfix 先頭で `IsNodeReady()`・`Model`・`Body` の null チェックを必須とする。
- **Xコスト境界**: `ButterflyKnifeDance` は消費エナジーを `X` として数え、UG 時は `X = 0` でも `1` 回発動する。

---

## 11. 演出・ビジュアル・音声・必須コンテンツ基準

- **テーマ色とUI**:
  - カード枠・ペン色・エナジー記号（コスト用 / 説明文用 `24x24`）をローズマゼンタ `#ec4899`、仮死・霊殻HUDをシアン `#5eead4`、死後スモークエフェクトをバイオレット `#7c3aed` で統一する。
  - マップマーカー（`49x64`）は蝶の羽を象った下向きピン。胸像切り抜きは使わない。
- **非戦闘シーン・死亡演出**:
  - 休憩所（`clove_rest_site.tscn` / `NRestSiteCharacter`）とショップ（`clove_merchant.tscn` / `NMerchantCharacter`）に必須子ノードとグループを揃える。
  - 死亡・ダウン・蘇生（`clove_fall.png` 3×3）を実装し、`仮死` 突入時の倒れ→起き上がり演出および生還時の復帰を同期する。
- **ULTカットイン・特別枠**:
  - 満タン時にローズマゼンタとシアンの斬線・蝶の鱗粉・鋭い視線を重ねた複数レイヤーカットインを発火する。
  - `NotDeadYet` カードに専用光沢・粒子・明滅を付与する。
- **画像寸法・画風**:
  - 通常カード・バイ選択肢: `250x190` / `big/500x380` RGB（VALORANT 公式エージェントアート調）。本人登場カードはピンクのクロップドフードジャケット・銀ピン付き黒ビーニー・シアン瞳・蝶柄レギンス・黄色厚底ブーツ・蝶の指輪・紫ピンクの煙など公式立ち絵と厳密に一致させる。
  - レリック: `128x128` / `big/256x256` / `_outline 128x128` RGBA（アルファ extrema `(0,255)`）。`ButterflyRings` と `Chrysalis` は48px縮小で差が分かる造形にする。
  - パワーアイコン: `64x64` / `big/256x256` RGBA（アルファ extrema `(0,255)`）。
  - 公式モチーフ（`Flutter Ghost`、`Metal Wings`、`Gloomheart`、`Wee Punk`、`Leith Mural`、アビリティアイコン）は着手前に `playvalorant.com` / `valorant-api.com` 等で実形状を確認する。
- **ボイス素材（収録済み）**: 無断合成・AI生成は行わず、ユーザー提供の公式日本語 ULT ボイス集から以下2本を抽出・直接聴取・ラウドネス計測（基準 `-19.0 LUFS`）済み。
  - `StSValoMod/audio/clove_not_dead_yet_ally.mp3`（「やられたと思った？」, `1.85s`, `-26.5 LUFS`, **`GainDb = 7.5f`**）
  - `StSValoMod/audio/clove_not_dead_yet_enemy.mp3`（「今度はこっちの番だよ！」, `2.04s`, `-25.5 LUFS`, **`GainDb = 6.5f`**）

---

## 12. 検証結果・未検証事項

### 12.1 設計データの機械検証結果

Python 検証スクリプトにより、`SlayTheSpire2.pck`（カード745・パワー324・レリック329）および現行 Mod（`StSValoMod/localization/{jpn,eng}/` カード335・レリック19・パワー74）と照合済みです。

- **枚数内訳**: `Basic: 5 / Common: 20 / Uncommon: 38 / Rare: 30 / Ancient: 2 / Token: 1 / Buy: 4`（合計 **100枚**）— **OK**
- **レリック / パワー**: レリック **6種**、パワー **23種**、死後カード **14枚** — **OK**
- **内部ID / `snake_case` ファイル名衝突**: 既存 Mod ロカライズキーおよび `StSValoMod/images/` 既存PNGとの重複 **0件** — **OK**
- **日英表示名衝突**:
  - 意図しない重複 **0件** — **OK**（`SpectralPower` も日本語名を **`霊殻`** へ統一し、バニラ `INTANGIBLE_POWER`「霊体」との重複を **0件化** 済み）
  - リポジトリ既定の共有名例外（§2記載）: `CloveStrike`/`CloveDefend`（`ストライク`/`防御`・`Strike`/`Defend`）、`CloveBuyEco`/`CloveEcoPower`（`エコ`/`Eco`）。
- **SmartFormat・UG差・表記規約**:
  - 全カード・全パワーの日英 `Ellipsis` 変数集合一致 — **OK**
  - 全非Buyカード（96枚）の UG 差分確認 — **OK**
  - 全カード説明文 `<= 3` 行、`[gold]` / `[/gold]` 閉じ整合、必須キーワード強調、`脆弱` 0件 — **OK**
  - クレジット獲得カード上限 `<= 500`（Buy価格除く）— **OK**
  - 0コストのリスク札（ドロー/エネ/回収/ULT）の `Exhaust` 確認 — **OK**
  - 全参照パワーが §7 パワー一覧に存在 — **OK**

### 12.2 未検証事項（実装・後続工程で確認）

- C# 実装、隔離戦闘テスト（日英×通常/UG の200通り）、境界値・無限ループ・Co-op 実機動作。
- `StartingHp = 40` ＋開幕 `仮HP 10`（上限＝最大HP）、目標ダメージ `40/55/65` の実戦完走率と本家キャラクター比較。
- VCT 象徴プレイ3枚の個別選手・試合クリップ特定とアート構図確定。
- 収録済み公式ボイス2本（`clove_not_dead_yet_ally.mp3` / `clove_not_dead_yet_enemy.mp3`）のゲーム内カットイン同期実再生（切り出し・LUFS計測は完了済み）。
