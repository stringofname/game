#!/usr/bin/env python3
"""Verify that a Unity build artifact exists and looks sane."""

from __future__ import annotations

import argparse
import json
import sys
from dataclasses import asdict, dataclass
from datetime import datetime, timezone
from pathlib import Path


@dataclass(frozen=True)
class VerifyIssue:
    severity: str
    code: str
    path: str
    message: str


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Verify Unity build output after batchmode build.")
    parser.add_argument("--artifact", required=True, help="Build output file or directory to verify.")
    parser.add_argument("--version", default="", help="Expected version string in artifact file or directory name.")
    parser.add_argument("--build-number", default="", help="Optional build number expected in artifact name.")
    parser.add_argument("--min-size-mb", type=float, default=1.0, help="Minimum acceptable artifact size. Default: 1 MB.")
    parser.add_argument("--project-root", default=".", help="Project root used for BuildReports output. Default: current directory.")
    return parser.parse_args()


def add_issue(issues: list[VerifyIssue], severity: str, code: str, path: Path | str, message: str) -> None:
    issues.append(VerifyIssue(severity=severity, code=code, path=str(path), message=message))


def directory_size(path: Path) -> int:
    total = 0
    for child in path.rglob("*"):
        if child.is_file():
            try:
                total += child.stat().st_size
            except OSError:
                continue
    return total


def verify_artifact(artifact: Path, version: str, build_number: str, min_size_mb: float) -> tuple[int, list[VerifyIssue]]:
    issues: list[VerifyIssue] = []

    if not artifact.exists():
        add_issue(issues, "Error", "MISSING_ARTIFACT", artifact, "Build artifact path does not exist.")
        return 0, issues

    if artifact.is_file():
        size_bytes = artifact.stat().st_size
        display_name = artifact.name
    elif artifact.is_dir():
        size_bytes = directory_size(artifact)
        display_name = artifact.name
    else:
        add_issue(issues, "Error", "INVALID_ARTIFACT", artifact, "Artifact is neither a file nor a directory.")
        return 0, issues

    if size_bytes <= 0:
        add_issue(issues, "Error", "EMPTY_ARTIFACT", artifact, "Artifact size is 0 bytes.")

    min_bytes = min_size_mb * 1024 * 1024
    if size_bytes < min_bytes:
        add_issue(
            issues,
            "Error",
            "ARTIFACT_TOO_SMALL",
            artifact,
            f"Artifact is {size_bytes / 1024 / 1024:.2f} MB, below the {min_size_mb:.2f} MB threshold.",
        )

    expected_tokens = [token for token in [version, build_number] if token]
    if expected_tokens and not any(token in display_name for token in expected_tokens):
        add_issue(
            issues,
            "Warning",
            "VERSION_NOT_IN_NAME",
            artifact,
            "Artifact name does not include the expected version or build number.",
        )

    return size_bytes, issues


def build_report(artifact: Path, size_bytes: int, issues: list[VerifyIssue]) -> dict[str, object]:
    return {
        "generated_at_utc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "artifact": str(artifact),
        "size_mb": round(size_bytes / 1024 / 1024, 3),
        "error_count": sum(1 for issue in issues if issue.severity == "Error"),
        "warning_count": sum(1 for issue in issues if issue.severity == "Warning"),
        "issues": [asdict(issue) for issue in issues],
    }


def write_reports(root: Path, report: dict[str, object]) -> None:
    report_dir = root / "BuildReports"
    report_dir.mkdir(parents=True, exist_ok=True)
    (report_dir / "artifact_verify_report.json").write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding="utf-8")
    (report_dir / "artifact_verify_report.md").write_text(build_markdown(report), encoding="utf-8")


def build_markdown(report: dict[str, object]) -> str:
    lines = [
        "# Build Artifact Verification Report",
        "",
        f"- Generated UTC: {report['generated_at_utc']}",
        f"- Artifact: `{report['artifact']}`",
        f"- Size: {report['size_mb']} MB",
        f"- Errors: {report['error_count']}",
        f"- Warnings: {report['warning_count']}",
        "",
    ]

    issues = report["issues"]
    if not issues:
        lines.append("Build artifact verification passed.")
    else:
        lines.extend(["| Severity | Code | Path | Message |", "| --- | --- | --- | --- |"])
        for issue in issues:
            message = str(issue["message"]).replace("|", "\\|").replace("\n", " ")
            lines.append(f"| {issue['severity']} | {issue['code']} | `{issue['path']}` | {message} |")

    lines.append("")
    return "\n".join(lines)


def print_summary(report: dict[str, object]) -> None:
    print(
        f"Artifact verification: {report['error_count']} error(s), "
        f"{report['warning_count']} warning(s), size={report['size_mb']} MB."
    )
    for issue in report["issues"]:
        print(f"[{issue['severity']}] {issue['code']} {issue['path']} - {issue['message']}")


def main() -> int:
    args = parse_args()
    root = Path(args.project_root).resolve()
    artifact = Path(args.artifact).resolve()

    size_bytes, issues = verify_artifact(artifact, args.version, args.build_number, args.min_size_mb)
    report = build_report(artifact, size_bytes, issues)
    write_reports(root, report)
    print_summary(report)

    return 1 if report["error_count"] > 0 else 0


if __name__ == "__main__":
    sys.exit(main())
