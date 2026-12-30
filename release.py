"""Publish and test a Native AOT package on its target OS."""
import hashlib
from pathlib import Path
import platform
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parent
OUTPUT = ROOT / "artifacts"
APP = "SL2Bonfire-Rekindled"


def publish(project, rid, destination):
    subprocess.run([
        "dotnet", "publish", project, "-c", "Release", "-r", rid,
        "-p:PublishAot=true", "-o", str(destination), "-m:1",
    ], cwd=ROOT, check=True)


def main():
    if platform.machine().lower() not in ("amd64", "x86_64"):
        raise SystemExit("Run this script on an x64 host")
    if platform.system() == "Windows":
        rid, archive_format, suffix = "win-x64", "zip", ".exe"
    elif platform.system() == "Linux":
        rid, archive_format, suffix = "linux-x64", "gztar", ""
    else:
        raise SystemExit("Run this script on Windows or Linux")

    OUTPUT.mkdir(exist_ok=True)
    name = f"{APP}-{rid}"
    with tempfile.TemporaryDirectory() as temp:
        tests = Path(temp) / "tests"
        publish("SmokeTests", rid, tests)
        subprocess.run([tests / f"SmokeTests{suffix}", "--require-aot"], check=True, timeout=120)

        folder = Path(temp) / name
        publish(APP, rid, folder)
        for file in folder.iterdir():
            if file.suffix.lower() in (".dbg", ".pdb"):
                file.unlink()
        for source in [ROOT / "LICENSE.txt", *(ROOT / "profiles").glob("*.bin")]:
            if (folder / source.relative_to(ROOT)).read_bytes() != source.read_bytes():
                raise RuntimeError(f"Incorrect package content: {source.name}")
        subprocess.run([folder / f"{APP}{suffix}", "--verify-profiles"], check=True, timeout=30)
        archive = Path(shutil.make_archive(str(OUTPUT / name), archive_format, temp, name))

    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    (OUTPUT / f"{rid}.sha256").write_bytes(f"{digest}  {archive.name}\n".encode("ascii"))
    print(f"Verified Native AOT package: {archive}")


if __name__ == "__main__":
    main()
