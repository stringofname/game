#!/usr/bin/env python3
"""Extract a short failure summary from Unity Editor.log."""

from __future__ import annotations

import argparse
import json
import re
import sys
from dataclasses import asdict, dataclass
from datetime import datetime, timezone
from pathlib import Path


PATTERNS: list[tuple[str, str, re.Pattern[str]]] = [
    ("Error", "CS_COMPILE_ERROR", re.compile(r"\berror CS\d{4}\b", re.IGNORECASE)),
    ("Error", "BUILD_FAILED_EXCEPTION", re.compile(r"\bBuildFailedException\b", re.IGNORECASE)),
    ("Error", "MISSING_SCRIPT", re.compile(r"missing (mono )?script|missing script", re.IGNORECASE)),
    ("Error", "SDK_ERROR", re.compile(r"\b(Android SDK|iOS SDK|JDK|Gradle|NDK|Xcode)\b.*\b(error|failed|not found|missing)\b", re.IGNORECASE)),
    ("Error", "LICENSE_ERROR", re.compile(r"\b(license|licensing)\b.*\b(error|failed|invalid|not activated)\b", re.IGNORECASE)),
    ("Error", "PERMISSION_ERROR", re.compile(r"\b(access denied|permission denied|unauthorized|sharing violation)\b", re.IGNORECASE)),
    ("Error", "EXCEPTION", re.compile(r"\b[A-Za-z0-9_.]*Exception\b", re.IGNORECASE)),
    ("Error", "GENERIC_ERROR", re.compile(r"(^|\s)(error|fatal error)\s*[:\]]", re.IGNORECASE)),
]


@dataclass(frozen=True)
class LogIssue:
    severity: str
    category: str
    line: int
    text: str


def parse_args() -> argparse.Namespace:
    parser = argparse.ArgumentParser(description="Parse Unity Editor.log and write a compact summary.")
    parser.add_argument(
        "--log",
        required=True,
        help="Path to Unity Editor.log or the file passed to Unity -logFile.",
    )
    parser.add_argument(
        "--project-root",
        default=".",
        help="Project root used for BuildReports output. Default: current directory.",
    )
    parser.add_argument(
        "--max-lines",
        type=int,
        default=80,
        help="Maximum number of matched lines to include. Default: 80.",
    )
    return parser.parse_args()


def find_issues(log_path: Path, max_lines: int) -> list[LogIssue]:
    issues: list[LogIssue] = []
    seen: set[tuple[str, str]] = set()

    with log_path.open("r", encoding="utf-8", errors="replace") as handle:
        for line_number, raw_line in enumerate(handle, start=1):
            line = raw_line.strip()
            if not line:
                continue

            for severity, category, pattern in PATTERNS:
                if not pattern.search(line):
                    continue

                key = (category, line)
                if key in seen:
                    break
                seen.add(key)
                issues.append(LogIssue(severity=severity, category=category, line=line_number, text=line[:500]))
                break

            if len(issues) >= max_lines:
                break

    return issues


def build_report(log_path: Path, issues: list[LogIssue]) -> dict[str, object]:
    return {
        "generated_at_utc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "log_path": str(log_path),
        "error_count": sum(1 for issue in issues if issue.severity == "Error"),
        "issues": [asdict(issue) for issue in issues],
    }


def write_reports(root: Path, report: dict[str, object]) -> None:
    report_dir = root / "BuildReports"
    report_dir.mkdir(parents=True, exist_ok=True)
    (report_dir / "log_summary.json").write_text(json.dumps(report, indent=2, ensure_ascii=False), encoding="utf-8")
    (report_dir / "log_summary.md").write_text(build_markdown(report), encoding="utf-8")


def build_markdown(report: dict[str, object]) -> str:
    lines = [
        "# Unity Log Summary",
        "",
        f"- Generated UTC: {report['generated_at_utc']}",
        f"- Log: `{report['log_path']}`",
        f"- Errors: {report['error_count']}",
        "",
    ]

    issues = report["issues"]
    if not issues:
        lines.append("No blocking Unity log issues were detected by the parser.")
    else:
        lines.extend(["| Severity | Category | Line | Text |", "| --- | --- | --- | --- |"])
        for issue in issues:
            text = str(issue["text"]).replace("|", "\\|").replace("\n", " ")
            lines.append(f"| {issue['severity']} | {issue['category']} | {issue['line']} | {text} |")

    lines.append("")
    return "\n".join(lines)


def print_summary(report: dict[str, object]) -> None:
    print(f"Unity log parser: {report['error_count']} error line(s) detected.")
    for issue in report["issues"]:
        print(f"[{issue['category']}] line {issue['line']}: {issue['text']}")


def main() -> int:
    args = parse_args()
    root = Path(args.project_root).resolve()
    log_path = Path(args.log).resolve()

    if not log_path.is_file():
        print(f"Unity log file does not exist: {log_path}", file=sys.stderr)
        return 2

    issues = find_issues(log_path, args.max_lines)
    report = build_report(log_path, issues)
    write_reports(root, report)
    print_summary(report)

    return 1 if report["error_count"] > 0 else 0


if __name__ == "__main__":
    sys.exit(main())
