# -*- coding: utf-8 -*-
"""Пересобирает текст отчёта, генерирует рисунки и вставляет их в .docx (кроме 8–14 WPF)."""
from __future__ import annotations

import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent


def run(cmd: list[str]) -> None:
    print("+", " ".join(cmd))
    r = subprocess.run(cmd, cwd=str(ROOT))
    if r.returncode != 0:
        raise SystemExit(r.returncode)


def main() -> None:
    run([sys.executable, str(ROOT / "fill_report_like_example.py")])
    run([sys.executable, str(ROOT / "generate_report_figures.py")])
    run([sys.executable, str(ROOT / "embed_report_figures.py")])


if __name__ == "__main__":
    main()
