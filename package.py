"""Package the Godot Windows export together with its redistributable notices."""
from configparser import ConfigParser
import json
import os
import re
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED

root = Path(__file__).resolve().parent
build = root / "build"
game = build / "Duskroll"
data = game / "data_Duskroll_windows_x86_64"
runtime = json.loads((data / "Duskroll.runtimeconfig.json").read_text(encoding="utf-8"))
version = runtime["runtimeOptions"]["includedFrameworks"][0]["version"]
cache = Path(os.getenv("NUGET_PACKAGES", Path.home() / ".nuget" / "packages"))
notices = cache / "microsoft.netcore.app.runtime.win-x64" / version
project = ConfigParser()
with (root / "project.godot").open(encoding="utf-8") as settings:
    project.read_string("[global]\n" + settings.read())
game_version = project["application"]["config/version"].strip('"')
if not re.fullmatch(r"\d+\.\d+\.\d+", game_version):
    raise ValueError("Expected a numeric game version")
# Only ship runtime files declared by the .NET publish manifest. Ignore stale exports,
# symbols, local configuration and unrelated files even if copied into the data folder.
manifest = json.loads((data / "Duskroll.deps.json").read_text(encoding="utf-8"))
target = manifest["targets"][manifest["runtimeTarget"]["name"]]
files = {"Duskroll.deps.json", "Duskroll.runtimeconfig.json"}
for package in target.values():
    for group in ("runtime", "native"):
        for path in package.get(group, {}):
            name = Path(path).name
            if not re.fullmatch(r"[\w.-]+\.dll|createdump\.exe", name):
                raise ValueError(f"Unexpected runtime artifact: {path}")
            files.add(name)
for file in [game / "Duskroll.exe", game / "Duskroll.pck", *(data / name for name in files)]:
    if not file.is_file() or file.is_symlink() or not file.resolve().is_relative_to(game.resolve()):
        raise ValueError(f"Missing or unsafe export file: {file}")
output = build / f"Duskroll-v{game_version}-win-x64.zip"
with ZipFile(output, "w", ZIP_DEFLATED, compresslevel=7) as archive:
    for name in ["Duskroll.exe", "Duskroll.pck"]:
        archive.write(game / name, f"Duskroll/{name}")
    for name in sorted(files):
        archive.write(data / name, (data / name).relative_to(build))
    for name in ["Godot-LICENSE.txt", "Godot-COPYRIGHT.txt", "Cinzel-OFL.txt", "AlegreyaSans-OFL.txt"]:
        file = root / "art" / name
        archive.write(file, f"Duskroll/notices/{file.name}")
    for name in ["LICENSE.TXT", "THIRD-PARTY-NOTICES.TXT"]:
        archive.write(notices / name, f"Duskroll/notices/dotnet-{name}")
    for name in ["README.md", "SECURITY.md"]:
        archive.write(root / name, f"Duskroll/{name}")
    for name in ["design.md", "crossroads.png", "routes.png", "arena.png", "dice.png", "hand.png",
                 "strike.png", "choices.png", "equipment.png", "city.png", "gifts.png", "bestiary.png",
                 "guardian.png", "warning.png", "finish.png"]:
        archive.write(root / "docs" / name, f"Duskroll/docs/{name}")
print(output)
