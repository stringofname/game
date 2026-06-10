#!/usr/bin/env python3
"""Lightweight Unity project precheck for local use and Jenkins pipelines."""

from __future__ import annotations

import argparse
import json
import re
import sys
from dataclasses import asdict, dataclass
from datetime import datetime, timezone
from pathlib import Path


CJK_RE = re.compile(r"[\u3400-\u4dbf\u4e00-\u9fff\uf900-\ufaff]")
RISKY_PATH_RE = re.compile(r"[^A-Za-z0-9_\-./]")

IGNORED_DIRS = {
    ".git",
    ".idea",
    ".vs",
    "Library",
    "Logs",
    "Obj",
    "Temp",
    "UserSettings",
    "build",
    "BuildReports",
}


@dataclass(frozen=True)
class Issue:
    severity: str
    code: str
    path: str
    message: str


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Run static checks before Unity batchmode build.")
    parser.add_argument(
        "--project-root",
        default=".",
        help="Unity project root. Default: current directory.",
    )
    parser.add_argument(
        "--max-file-mb",
        type=float,
        default=50.0,
        help="Warn when a project file is larger than this size. Default: 50 MB.",
    )
    parser.add_argument(
        "--fail-on-warning",
        action="store_true",
        help="Return a non-zero exit code when warnings are found.",
    )
    return parser.parse_args()


def normalize(path: Path) -> str:
    return path.as_posix()


def relative(path: Path, root: Path) -> str:
    try:
        return normalize(path.relative_to(root))
    except ValueError:
        return normalize(path)


def is_ignored(path: Path, root: Path) -> bool:
    rel_parts = path.relative_to(root).parts
    return any(part in IGNORED_DIRS for part in rel_parts)


def iter_project_paths(root: Path) -> list[Path]:
    paths: list[Path] = []
    for path in sorted(root.rglob("*"), key=lambda item: item.as_posix().lower()):
        if is_ignored(path, root):
            continue
        paths.append(path)
    return paths


def add_issue(issues: list[Issue], severity: str, code: str, path: Path | str, root: Path, message: str) -> None:
    display_path = relative(path, root) if isinstance(path, Path) else path
    issues.append(Issue(severity=severity, code=code, path=display_path, message=message))


def check_project_layout(root: Path, issues: list[Issue]) -> None:
    required_dirs = ["Assets", "ProjectSettings"]
    optional_dirs = ["Packages"]

    for directory in required_dirs:
        path = root / directory
        if not path.is_dir():
            add_issue(issues, "Error", "MISSING_PROJECT_DIR", directory, root, f"Required Unity directory is missing: {directory}.")

    for directory in optional_dirs:
        path = root / directory
        if not path.is_dir():
            add_issue(issues, "Warning", "MISSING_OPTIONAL_DIR", directory, root, f"Common Unity directory is missing: {directory}.")


def check_paths(root: Path, paths: list[Path], issues: list[Issue]) -> None:
    for path in paths:
        rel = relative(path, root)
        if " " in rel:
            add_issue(issues, "Warning", "SPACE_IN_PATH", path, root, "Path contains spaces, which can be fragile in CI scripts.")
        if CJK_RE.search(rel):
            add_issue(issues, "Warning", "CJK_IN_PATH", path, root, "Path contains Chinese/CJK characters.")
        if RISKY_PATH_RE.search(rel):
            add_issue(
                issues,
                "Warning",
                "SPECIAL_CHAR_IN_PATH",
                path,
                root,
                "Path contains characters outside letters, numbers, underscore, hyphen, dot, and slash.",
            )


def meta_target(meta_path: Path) -> Path:
    return Path(str(meta_path)[: -len(".meta")])


def check_meta_files(root: Path, issues: list[Issue]) -> None:
    assets_root = root / "Assets"
    if not assets_root.exists():
        return

    asset_paths = [
        path
        for path in sorted(assets_root.rglob("*"), key=lambda item: item.as_posix().lower())
        if not is_ignored(path, root)
    ]
    path_set = set(asset_paths)

    for path in asset_paths:
        if path.name.endswith(".meta"):
            target = meta_target(path)
            if target not in path_set and not target.exists():
                add_issue(issues, "Warning", "ORPHAN_META", path, root, ".meta file has no matching asset.")
            continue

        expected_meta = Path(str(path) + ".meta")
        if expected_meta not in path_set and not expected_meta.exists():
            add_issue(issues, "Error", "MISSING_META", path, root, "Asset or folder is missing its Unity .meta file.")


def check_large_files(root: Path, paths: list[Path], max_file_mb: float, issues: list[Issue]) -> None:
    max_bytes = max_file_mb * 1024 * 1024
    for path in paths:
        if not path.is_file() or path.name.endswith(".meta"):
            continue
        try:
            size_bytes = path.stat().st_size
        except OSError as exc:
            add_issue(issues, "Warning", "FILE_STAT_FAILED", path, root, f"Could not inspect file size: {exc}.")
            continue

        if size_bytes > max_bytes:
            add_issue(
                issues,
                "Warning",
                "LARGE_FILE",
                path,
                root,
                f"File is {size_bytes / 1024 / 1024:.1f} MB, above the {max_file_mb:.1f} MB threshold.",
            )


def check_resources_usage(root: Path, paths: list[Path], issues: list[Issue]) -> None:
    for path in paths:
        rel = relative(path, root)
        parts = rel.split("/")
        if "Resources" in parts:
            add_issue(
                issues,
                "Warning",
                "RESOURCES_FOLDER",
                path,
                root,
                "Resources folder assets are always included in builds; keep this folder small.",
            )


def build_report(issues: list[Issue]) -> dict[str, object]:
    return {
        "generated_at_utc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "error_count": sum(1 for issue in issues if issue.severity == "Error"),
        "warning_count": sum(1 for issue in issues if issue.severity == "Warning"),
        "issues": [asdict(issue) for issue in issues],
    }


def write_reports(root: Path, report: dict[str, object]) -> None:
    report_dir = root / "BuildReports"
    report_dir.mkdir(parents=True, exist_ok=True)

    (report_dir / "precheck_report.json").write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding="utf-8")
    (report_dir / "precheck_report.md").write_text(build_markdown(report), encoding="utf-8")


def build_markdown(report: dict[str, object]) -> str:
    lines = [
        "# Unity Project Precheck Report",
        "",
        f"- Generated UTC: {report['generated_at_utc']}",
        f"- Errors: {report['error_count']}",
        f"- Warnings: {report['warning_count']}",
        "",
    ]

    issues = report["issues"]
    if not issues:
        lines.append("No precheck issues found.")
    else:
        lines.extend(["| Severity | Code | Path | Message |", "| --- | --- | --- | --- |"])
        for issue in issues:
            message = str(issue["message"]).replace("|", "\\|").replace("\n", " ")
            lines.append(f"| {issue['severity']} | {issue['code']} | `{issue['path']}` | {message} |")

    lines.append("")
    return "\n".join(lines)


def print_summary(report: dict[str, object]) -> None:
    print(f"Unity project precheck: {report['error_count']} error(s), {report['warning_count']} warning(s).")
    for issue in report["issues"]:
        print(f"[{issue['severity']}] {issue['code']} {issue['path']} - {issue['message']}")


def main() -> int:
    args = parse_args()
    root = Path(args.project_root).resolve()
    issues: list[Issue] = []

    if not root.exists():
        print(f"Project root does not exist: {root}", file=sys.stderr)
        return 2

    paths = iter_project_paths(root)
    check_project_layout(root, issues)
    check_paths(root, paths, issues)
    check_meta_files(root, issues)
    check_large_files(root, paths, args.max_file_mb, issues)
    check_resources_usage(root, paths, issues)

    issues.sort(key=lambda issue: (issue.severity != "Error", issue.path.lower(), issue.code))
    report = build_report(issues)
    write_reports(root, report)
    print_summary(report)

    has_errors = report["error_count"] > 0
    has_warnings = report["warning_count"] > 0
    if has_errors or (args.fail_on_warning and has_warnings):
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
