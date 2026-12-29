"""Check the mod's shipped portraits, icons and translations without raw assets."""
import json
from pathlib import Path

from PIL import Image

MOD = Path(__file__).resolve().parents[1] / "StSValoMod"
errors = []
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
            if not file.exists():
                errors.append(f"Missing {folder}/{path}")
                continue
            with Image.open(file) as im:
                im.load()
                assert im.size == size, (file, im.size)
                if kind != "cards":
                    assert im.getchannel("A").getextrema() == (0, 255), file
    print(kind, len(ids))
if errors:
    raise SystemExit(f"{len(errors)} errors\n" + "\n".join(errors))
