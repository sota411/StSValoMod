"""Exercise the staged patch-note checks without touching the developer's index."""
import subprocess
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

from PIL import Image

CHECK = Path(__file__).resolve().parents[1] / "scripts/patch_notes.py"


def main():
    with TemporaryDirectory() as tmp:
        def git(*args):
            subprocess.run(["git", *args], cwd=tmp, check=True, stdout=subprocess.DEVNULL)

        def check(ok, *args):
            result = subprocess.run([sys.executable, CHECK, *args], cwd=tmp, capture_output=True, text=True)
            assert (result.returncode == 0) == ok, (args, result.stderr, ok)

        git("init", "-q")
        git("config", "user.email", "test@example.org")
        git("config", "user.name", "Test")
        git("config", "core.hooksPath", "/dev/null")
        docs = Path(tmp) / "docs"
        cards = docs / "cards"
        cards.mkdir(parents=True)
        page = cards / "jett.md"
        page.write_text("![旧、調整](sheet.jpg)")
        Image.new("RGB", (2008, 721)).save(cards / "sheet.jpg")
        locale = Path(tmp) / "StSValoMod/localization/jpn"
        locale.mkdir(parents=True)
        (locale / "cards.json").write_text('{"A.title":"ただいま、死神さん"}')
        (cards / "clove.md").write_text("![ただいま、死神さん、永遠の開花、甲、乙](sheet.jpg)")
        git("add", ".")
        git("commit", "-qm", "base")
        notes = docs / "patches"
        images = notes / "02"
        images.mkdir(parents=True)
        (notes / "README.md").write_text("[02](02.md)")
        note = notes / "02.md"
        row = "| HUD | なし | 点灯 | 残量を示す | <!-- @Hud -->\n"
        note.write_text(row)
        git("add", ".")
        check(False)
        shot = images / "Hud.gif"
        note.write_text(row + "![点灯](02/Hud.gif)\n")
        Image.new("RGB", (32, 32)).save(shot)
        git("add", "docs/patches/02.md")
        check(False)  # Untracked image.
        git("add", ".")
        check(True)
        shot.write_bytes(b"broken")
        git("add", ".")
        check(False)
        Image.new("RGB", (32, 32)).save(shot)
        page.write_text("![新、調整](sheet.jpg)")
        note.write_text(note.read_text() + "\n## ジェット\n\n"
                        "| 旧 | 1ダメージ | なし | 削除 | <!-- Old -->\n"
                        "| 調整 | 2ダメージ | 3ダメージ | 強化 | <!-- Buff -->\n"
                        "| 新 | なし | 2ダメージ | 追加 | <!-- New -->\n"
                        "\n## クローヴ\n\n| 永遠の開花 | 4 | 3 | 補充を抑える | <!-- EternalBloom -->\n")
        git("add", ".")
        check(True, "--prepare")
        check(True)
        assert (images / "EternalBloom.jpg").is_file()
        with Image.open(images / "Buff.jpg") as image:
            assert image.size == (980, 673)
        for name in ("New", "Old"):
            with Image.open(images / f"{name}.jpg") as image:
                assert image.size == (490, 673)
        git("commit", "-qm", "notes")
        check(True, "--base", "HEAD^", "--commit", "HEAD")
        git("rm", "docs/patches/02/Hud.gif")
        check(False)
    print("OK: patch note images")


if __name__ == "__main__":
    main()
