"""Build and smoke-test both self-contained desktop distributions."""
import hashlib
from pathlib import Path
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parent
OUTPUT = ROOT / "artifacts"


def dotnet(*args):
    subprocess.run(["dotnet", *args], cwd=ROOT, check=True)


def main():
    OUTPUT.mkdir(exist_ok=True)
    dotnet("build", "SL2Bonfire-Rekindled.slnx", "-c", "Release", "-m:1")
    dotnet("SmokeTests/bin/Release/net11.0/SmokeTests.dll")
    checksums = []
    for rid, archive_format in [("win-x64", "zip"), ("linux-x64", "gztar")]:
        name = f"SL2Bonfire-Rekindled-{rid}"
        with tempfile.TemporaryDirectory(dir=OUTPUT) as temp:
            folder = Path(temp) / name
            dotnet("publish", "SL2Bonfire-Rekindled", "-c", "Release", "-r", rid,
                   "--self-contained", "true", "-o", str(folder), "-m:1")
            archive = Path(shutil.make_archive(str(OUTPUT / name), archive_format, temp, name))
        digest = hashlib.sha256(archive.read_bytes()).hexdigest()
        checksums.append(f"{digest}  {archive.name}\n")
        print(archive)
    (OUTPUT / "SHA256SUMS").write_text("".join(checksums), encoding="ascii")


if __name__ == "__main__":
    main()
