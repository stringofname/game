#!/usr/bin/env python3
"""Check Unity Assets paths for naming, suffix, and portability issues."""

from __future__ import annotations

import argparse
import json
import re
import sys
from dataclasses import asdict, dataclass
from pathlib import Path


# Project convention: folders and asset filenames use PascalCase, with optional
# PascalCase underscore segments for names such as UI_Button_Normal.
DIR_NAME_RE = re.compile(r"^[A-Z][A-Za-z0-9]*$")
FILE_STEM_RE = re.compile(r"^[A-Z][A-Za-z0-9]*(?:_[A-Z0-9][A-Za-z0-9]*)*$")
CJK_RE = re.compile(r"[\u3400-\u4dbf\u4e00-\u9fff\uf900-\ufaff]")

IGNORED_DIRS = {
    ".git",
    ".svn",
    ".hg",
    "Library",
    "Logs",
    "Obj",
    "Temp",
    "UserSettings",
}

ALLOWED_EXTENSIONS = {
    ".ai",
    ".aif",
    ".aiff",
    ".anim",
    ".asmdef",
    ".asmref",
    ".asset",
    ".avi",
    ".blend",
    ".bmp",
    ".bytes",
    ".cginc",
    ".compute",
    ".controller",
    ".cs",
    ".csv",
    ".dae",
    ".dll",
    ".exr",
    ".fbx",
    ".flac",
    ".fontsettings",
    ".gif",
    ".hdr",
    ".hlsl",
    ".jar",
    ".jpeg",
    ".jpg",
    ".json",
    ".mat",
    ".meta",
    ".mov",
    ".mp3",
    ".mp4",
    ".obj",
    ".ogg",
    ".otf",
    ".overridecontroller",
    ".physicmaterial",
    ".physicsmaterial2d",
    ".png",
    ".prefab",
    ".psb",
    ".psd",
    ".rendertexture",
    ".shader",
    ".spriteatlas",
    ".svg",
    ".tga",
    ".tif",
    ".tiff",
    ".ttf",
    ".txt",
    ".unity",
    ".uss",
    ".uxml",
    ".wav",
    ".webm",
    ".webp",
    ".xml",
}


@dataclass(frozen=True)
class Issue:
    code: str
    path: str
    message: str


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description="Check Unity Assets directories and asset files.",
    )
    parser.add_argument(
        "roots",
        nargs="*",
        help="Assets directories to scan. Default: this project's Assets directory.",
    )
    parser.add_argument(
        "--json",
        action="store_true",
        help="Print machine-readable JSON instead of text.",
    )
    parser.add_argument(
        "--no-meta-check",
        action="store_true",
        help="Skip missing/orphan .meta checks.",
    )
    parser.add_argument(
        "--allow-extension",
        action="append",
        default=[],
        metavar=".ext",
        help="Add an allowed extension. Can be passed multiple times.",
    )
    return parser.parse_args()


def get_project_root() -> Path:
    return Path(__file__).resolve().parents[1]


def resolve_scan_root(root_arg: str, project_root: Path) -> Path:
    root = Path(root_arg)
    if root.is_absolute():
        return root

    cwd_root = Path.cwd() / root
    project_root_candidate = project_root / root
    if cwd_root.exists() or not project_root_candidate.exists():
        return cwd_root
    return project_root_candidate


def to_posix_relative(path: Path, base: Path) -> str:
    try:
        return path.relative_to(base).as_posix()
    except ValueError:
        return path.as_posix()


def is_ignored_dir(path: Path) -> bool:
    return any(part in IGNORED_DIRS for part in path.parts)


def iter_paths(root: Path) -> list[Path]:
    paths: list[Path] = []
    for path in sorted(root.rglob("*"), key=lambda item: item.as_posix().lower()):
        if is_ignored_dir(path.relative_to(root)):
            continue
        paths.append(path)
    return paths


def add_issue(issues: list[Issue], code: str, path: Path, root: Path, message: str) -> None:
    issues.append(Issue(code=code, path=to_posix_relative(path, root.parent), message=message))


def check_path_text(path: Path, root: Path, issues: list[Issue]) -> None:
    rel = to_posix_relative(path, root.parent)
    if CJK_RE.search(rel):
        add_issue(issues, "CJK_PATH", path, root, "Path contains Chinese/CJK characters.")
    if any(" " in part for part in path.relative_to(root.parent).parts):
        add_issue(issues, "SPACE_PATH", path, root, "Path contains spaces.")


def check_name(path: Path, root: Path, issues: list[Issue]) -> None:
    if path.is_dir():
        if path == root:
            return
        if not DIR_NAME_RE.fullmatch(path.name):
            add_issue(
                issues,
                "BAD_DIR_NAME",
                path,
                root,
                "Directory name should use PascalCase letters/numbers.",
            )
        return

    if path.name.endswith(".meta"):
        return

    if not FILE_STEM_RE.fullmatch(path.stem):
        add_issue(
            issues,
            "BAD_FILE_NAME",
            path,
            root,
            "File name should use PascalCase, optionally with PascalCase underscore segments.",
        )


def check_extension(
    path: Path,
    root: Path,
    issues: list[Issue],
    allowed_extensions: set[str],
) -> None:
    if not path.is_file():
        return

    if path.name.endswith(".meta"):
        actual_extension = ".meta"
    else:
        actual_extension = path.suffix

    normalized_extension = actual_extension.lower()
    if not actual_extension:
        add_issue(issues, "MISSING_EXTENSION", path, root, "File has no extension.")
        return

    if actual_extension != normalized_extension:
        add_issue(issues, "EXTENSION_CASE", path, root, "File extension should be lowercase.")

    if normalized_extension not in allowed_extensions:
        add_issue(issues, "BAD_EXTENSION", path, root, "File extension is not in the allowlist.")


def target_for_meta(meta_path: Path) -> Path:
    raw = str(meta_path)
    return Path(raw[: -len(".meta")])


def check_meta_files(root: Path, paths: list[Path], issues: list[Issue]) -> None:
    all_paths = set(paths)

    for path in paths:
        if path.name.endswith(".meta"):
            target = target_for_meta(path)
            if target not in all_paths and not target.exists():
                add_issue(issues, "ORPHAN_META", path, root, ".meta file has no matching asset.")
            continue

        expected_meta = Path(str(path) + ".meta")
        if expected_meta not in all_paths and not expected_meta.exists():
            add_issue(issues, "MISSING_META", path, root, "Asset is missing its .meta file.")


def check_case_collisions(root: Path, paths: list[Path], issues: list[Issue]) -> None:
    by_parent: dict[Path, dict[str, list[Path]]] = {}
    for path in paths:
        bucket = by_parent.setdefault(path.parent, {})
        bucket.setdefault(path.name.lower(), []).append(path)

    for children in by_parent.values():
        for matches in children.values():
            if len(matches) < 2:
                continue
            display = ", ".join(to_posix_relative(match, root.parent) for match in matches)
            for match in matches:
                add_issue(
                    issues,
                    "CASE_COLLISION",
                    match,
                    root,
                    f"Name only differs by case from another path: {display}",
                )


def check_root(
    root: Path,
    allowed_extensions: set[str],
    meta_check: bool,
) -> list[Issue]:
    issues: list[Issue] = []
    if not root.exists():
        return [
            Issue(
                code="MISSING_ROOT",
                path=root.as_posix(),
                message="Assets root does not exist.",
            )
        ]

    if not root.is_dir():
        return [
            Issue(
                code="INVALID_ROOT",
                path=root.as_posix(),
                message="Assets root is not a directory.",
            )
        ]

    paths = iter_paths(root)
    for path in paths:
        check_path_text(path, root, issues)
        check_name(path, root, issues)
        check_extension(path, root, issues, allowed_extensions)

    check_case_collisions(root, paths, issues)
    if meta_check:
        check_meta_files(root, paths, issues)

    return issues


def print_text(issues: list[Issue]) -> None:
    if not issues:
        print("OK: no Unity Assets resource issues found.")
        return

    print(f"Found {len(issues)} Unity Assets resource issue(s):")
    for issue in issues:
        print(f"[{issue.code}] {issue.path} - {issue.message}")


def main() -> int:
    args = parse_args()
    project_root = get_project_root()
    roots = (
        [project_root / "Assets"]
        if not args.roots
        else [resolve_scan_root(root_arg, project_root) for root_arg in args.roots]
    )
    allowed_extensions = set(ALLOWED_EXTENSIONS)
    for extension in args.allow_extension:
        if not extension.startswith("."):
            extension = "." + extension
        allowed_extensions.add(extension.lower())

    issues: list[Issue] = []
    for root in roots:
        issues.extend(
            check_root(
                root=root,
                allowed_extensions=allowed_extensions,
                meta_check=not args.no_meta_check,
            )
        )

    issues.sort(key=lambda issue: (issue.path.lower(), issue.code))
    if args.json:
        print(json.dumps([asdict(issue) for issue in issues], indent=2))
    else:
        print_text(issues)

    return 1 if issues else 0


if __name__ == "__main__":
    sys.exit(main())
