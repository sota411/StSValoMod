# カード一覧の自動更新

Linuxで次のコマンドを一度実行すると、Modや描画スクリプトをコミットする際に[ジェット](../../docs/cards/jett.md)・[チェンバー](../../docs/cards/chamber.md)・[フェイド](../../docs/cards/fade.md)のカードとレリックの一覧も更新されます。既存のフックがある場合は、そこから `scripts/card_gallery/pre-commit` を呼び出してください。

```sh
ln -s ../../scripts/card_gallery/pre-commit .git/hooks/pre-commit
```

Gitの `core.hooksPath` を変更している場合は、設定先のフックが `.git/hooks/pre-commit` を呼び出すか確認してください。

## 必要な環境

- Steam版のSlay the Spire 2と、ワークショップ版のBaseLib
- .NET 9 SDK、Python 3、Pillow、`xvfb-run`、`xauth`、`timeout`

Steamの標準ライブラリ以外にインストールした場合は、環境変数 `Sts2Path` にゲーム本体のディレクトリ、`BASELIB_PATH` に `BaseLib.dll` があるディレクトリを指定します。

## 更新の仕組み

フックはステージしたファイルを一時ディレクトリに展開してModをビルドします。Steam接続を切った別プロセスで、作業用のセーブ領域とModフォルダーを使ってカードを描画します。

日本語のカード名と枚数を照合し、画像の寸法を検査してから、一覧の変更を同じコミットに含めます。生成に失敗するとコミットは中断します。原因を修正してからもう一度コミットしてください。

作業中の変更を含めて確認する場合は、リポジトリのルートで `python3 scripts/card_gallery/generate.py` を実行します。生成先は `docs/cards/` です。
