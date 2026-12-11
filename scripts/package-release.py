import argparse
import gzip
import hashlib
import subprocess
import tarfile
import tempfile
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "src" / "WoodRun.Host" / "WoodRun.Host.csproj"


def publish(runtime, destination, build):
    subprocess.run([
        "dotnet", "publish", str(PROJECT), "-c", "Release", "-r", runtime,
        "--self-contained", "false", "--artifacts-path", str(build), "-o", str(destination)
    ], cwd=ROOT, check=True)


def verify_notices(published):
    notices = [ROOT / "LICENSE", ROOT / "NOTICE"]
    notices.extend(path for path in (ROOT / "licenses").rglob("*") if path.is_file())
    for source in notices:
        relative = source.relative_to(ROOT)
        if (published / relative).read_bytes() != source.read_bytes():
            raise ValueError(f"Published license differs from {relative}")


def archive(published, destination, name):
    with destination.open("wb") as raw, gzip.GzipFile(filename="", fileobj=raw, mode="wb", mtime=0) as compressed:
        with tarfile.open(fileobj=compressed, mode="w|") as package:
            for source in sorted(published.rglob("*")):
                if not source.is_file():
                    continue
                info = tarfile.TarInfo((Path(name) / source.relative_to(published)).as_posix())
                info.size = source.stat().st_size
                info.mode = 0o755 if source.stat().st_mode & 0o111 else 0o644
                with source.open("rb") as content:
                    package.addfile(info, content)


def main():
    parser = argparse.ArgumentParser(description="Package the framework-dependent WoodRun gateway.")
    parser.add_argument("runtime", help="Target .NET runtime identifier, for example linux-arm64")
    parser.add_argument("output", type=Path, help="Directory for the release archive")
    args = parser.parse_args()
    version = subprocess.check_output([
        "dotnet", "msbuild", str(PROJECT), "-nologo", "-getProperty:Version"
    ], cwd=ROOT, text=True).strip()
    name = f"woodrun-{version}-{args.runtime}"
    with tempfile.TemporaryDirectory(prefix="woodrun-package-") as directory:
        work = Path(directory)
        published = work / "publish"
        publish(args.runtime, published, work / "build")
        verify_notices(published)
        args.output.mkdir(parents=True, exist_ok=True)
        filename = name + ".tar.gz"
        with tempfile.NamedTemporaryFile(dir=args.output, delete=False) as staged:
            partial = Path(staged.name)
        try:
            archive(published, partial, name)
            partial.chmod(0o644)
            partial.replace(args.output / filename)
        finally:
            partial.unlink(missing_ok=True)
        digest = hashlib.sha256((args.output / filename).read_bytes()).hexdigest()
        print(f"{digest}  {filename}")


if __name__ == "__main__":
    main()
