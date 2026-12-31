"""Package the Godot Windows export together with its redistributable notices."""
from configparser import ConfigParser
import json
import os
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
output = build / f"Duskroll-v{game_version}-win-x64.zip"
with ZipFile(output, "w", ZIP_DEFLATED, compresslevel=7) as archive:
    for name in ["Duskroll.exe", "Duskroll.pck"]:
        archive.write(game / name, f"Duskroll/{name}")
    for file in sorted(data.rglob("*")):
        if file.is_file() and file.suffix.lower() != ".pdb":
            archive.write(file, file.relative_to(build))
    for file in sorted((root / "art").glob("*.txt")):
        archive.write(file, f"Duskroll/notices/{file.name}")
    for name in ["LICENSE.TXT", "THIRD-PARTY-NOTICES.TXT"]:
        archive.write(notices / name, f"Duskroll/notices/dotnet-{name}")
    archive.write(root / "README.md", "Duskroll/README.md")
print(output)
