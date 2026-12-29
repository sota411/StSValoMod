"""Check the mod's shipped portraits, icons and translations without raw assets."""
import json
from pathlib import Path

from PIL import Image

MOD = Path(__file__).resolve().parents[1] / "StSValoMod"
errors = []
expected_by_dir: dict[Path, set[str]] = {}
for kind, folder, count, small, big in (
    ("cards", "card_portraits", 101, (250, 190), (500, 380)),
    ("relics", "relics", 6, (128, 128), (256, 256)),
    ("powers", "powers", 31, (64, 64), (256, 256)),
):
    eng, jpn = [
        json.loads((MOD / "localization" / lang / f"{kind}.json").read_text(encoding="utf-8"))
        for lang in ("eng", "jpn")
    ]
    assert eng.keys() == jpn.keys(), eng.keys() ^ jpn.keys()
    ids = [k.removesuffix(".title") for k in eng if k.endswith(".title")]
    assert len(ids) == count, (kind, len(ids))
    fallback = {"cards": "card.png", "relics": "relic.png", "powers": "power.png"}[kind]
    for parent in (MOD / "images" / folder, MOD / "images" / folder / "big"):
        expected_by_dir.setdefault(parent, set()).add(fallback)
    if kind == "cards":
        for loc in (eng, jpn):
            if "{Ult" not in loc["STSVALOMOD-OPERATOR_SHOT.description"]:
                errors.append("Missing Ultimate Point reward on Operator Shot")
    for key in ids:
        assert all(loc[f"{key}.title"] and loc[f"{key}.description"] for loc in (eng, jpn)), key
        name = key.removeprefix("STSVALOMOD-").lower()
        paths = {f"{name}.png": small, f"big/{name}.png": big}
        if kind == "relics":
            paths[f"{name}_outline.png"] = small
        for path, size in paths.items():
            file = MOD / "images" / folder / path
            expected_by_dir.setdefault(file.parent, set()).add(file.name)
            if not file.exists():
                errors.append(f"Missing {folder}/{path}")
                continue
            with Image.open(file) as im:
                im.load()
                assert im.size == size, (file, im.size)
                if kind != "cards":
                    assert im.getchannel("A").getextrema() == (0, 255), file
    print(kind, len(ids))
for folder, expected in expected_by_dir.items():
    for extra in sorted({p.name for p in folder.glob("*.png")} - expected):
        errors.append(f"Unused {folder.relative_to(MOD / 'images')}/{extra}")

charui = MOD / "images" / "charui"
references = "\n".join(
    path.read_text(encoding="utf-8")
    for root in (MOD, MOD.parent / "StSValoModCode")
    for path in root.rglob("*")
    if path.is_file() and path.suffix in {".cs", ".tscn", ".gdshader", ".json"}
)
for image in sorted(charui.glob("*.png")):
    if image.name not in references:
        errors.append(f"Unused charui/{image.name}")
if errors:
    raise SystemExit(f"{len(errors)} errors\n" + "\n".join(errors))
