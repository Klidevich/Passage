"""Create a disposable editor project with the SDK's prepared Unity 6 packages."""
import argparse
import importlib.util
import shutil
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def detach_old_lighting(scene: Path):
    # materialize() has already checked the complete source scene by SHA-256.
    # Remove only its known Unity 2022 LightingData reference before import.
    ref = b"  m_LightingDataAsset: {fileID: 112000000, guid: f11c58b1a49e15348bab044657a24c30, type: 2}"
    data = scene.read_bytes()
    if data.count(ref) != 1:
        raise ValueError("Unexpected Passage scene lighting reference")
    scene.write_bytes(data.replace(ref, b"  m_LightingDataAsset: {fileID: 0}"))


def prepare(sdk: Path, job: Path):
    # Work in an empty directory. Never open a developer's editing project to build a map.
    if job.exists() or job.is_relative_to(sdk) or job.is_relative_to(ROOT / "Assets"):
        raise ValueError("Choose a new working directory outside the editor projects")
    if "m_EditorVersion: 6000.5.7f1" not in (sdk / "ProjectSettings/ProjectVersion.txt").read_text():
        raise ValueError("Expected the SPT 5.0.1 SDK for Unity 6000.5.7f1")
    if not (sdk / "Packages/com.meta.xr.sdk.audio/package.json").is_file():
        raise ValueError("Prepare the SDK packages before building")
    if not (sdk / "Assets/TarkovSDK/Editor/TarkovRenderStack.cs").is_file():
        raise ValueError("Use the Unity 6 SDK with the Factory Day render profile")
    project = job / ".build/Unity"
    job.mkdir(parents=True)
    for name in ("Packages", "ProjectSettings", "Assets"):
        # The two SDK examples are not dependencies of Passage.
        def skip(directory, names):
            rel = Path(directory).relative_to(sdk).as_posix()
            return {"Assets": ["Packs", "Packs.meta"], "Assets/Maps": [
                "sp_construct", "sp_construct.meta", "sdk_example", "sdk_example.meta"
            ]}.get(rel, [])
        shutil.copytree(sdk / name, project / name, ignore=skip)
    shutil.copytree(ROOT / "Assets/Passage/Sound", job / "Assets/Passage/Sound")
    for folder in ("Data", "tools", "Runtime"):
        shutil.copytree(ROOT / folder, job / folder,
                        ignore=shutil.ignore_patterns("bin", "obj", ".build", "__pycache__"))
    shutil.copytree(ROOT / "Assets", project / "Assets", dirs_exist_ok=True,
                    ignore=shutil.ignore_patterns("Passage-99 1", "Passage-99 1.meta"))
    editor = project / "Assets/Editor"
    for script in [*(ROOT / "tools").glob("Passazh*.cs"), ROOT / "Runtime/Contact104.cs",
                   ROOT / "tools/SPT5/PassageFactoryExport.cs"]:
        shutil.copy2(script, editor / script.name)
    spec = importlib.util.spec_from_file_location("build", ROOT / "build.py")
    build = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(build)
    build.PRJ = project
    build.materialize()
    detach_old_lighting(project / "Assets/Maps/passazh/passazh.unity")
    print("Prepared", project, "verified assets:", len(build.read(ROOT / "Packed/index.json")))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sdk-project", type=Path, required=True)
    parser.add_argument("--job", type=Path, required=True)
    options = parser.parse_args()
    prepare(options.sdk_project.resolve(), options.job.resolve())
