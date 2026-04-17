# -*- coding: utf-8 -*-
"""
Вставляет сгенерированные PNG в отчёт после fill_report_like_example.py.
Подпись «Рисунок N – …» остаётся под рисунком (изображение — в абзаце над подписью).

Рисунки 8–14 (окна WPF) и 15–18 (скриншоты тестов) не трогает — вставляет пользователь.

Перед первым запуском добавляет блок «Рисунок 7» перед разделом 5.3 (идемпотентно).
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

from docx import Document
from docx.oxml import OxmlElement
from docx.text.paragraph import Paragraph
from docx.shared import Inches

ROOT = Path(__file__).resolve().parent
OUT_DOCX = ROOT / "Отчет_производственная_практика_PCClubManager.docx"
FIG_DIR = ROOT / "report_figures"

CAPTION_RE = re.compile(r"^Рисунок\s+(\d+)\s*[–-]\s*(.*)$", re.UNICODE)
SKIP_FIGURES = {8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18}
IMG_WIDTH = Inches(5.9)
W_NS = "http://schemas.openxmlformats.org/wordprocessingml/2006/main"
W_P = f"{{{W_NS}}}p"


def paragraph_has_drawing(paragraph) -> bool:
    return paragraph._element.find(f".//{{{W_NS}}}drawing") is not None


def clear_paragraph(paragraph) -> None:
    el = paragraph._element
    for child in list(el):
        el.remove(child)


def insert_figure_seven_block(doc: Document) -> None:
    marker = "Рисунок 7 – Логическая схема навигации основных модулей WPF"
    for p in doc.paragraphs:
        if p.text.strip() == marker:
            return
    for p in doc.paragraphs:
        t = p.text.strip()
        if t.startswith("5.3.") and "Реализация основных функций" in t:
            # Сверху вниз: пустой абзац под рисунок, затем подпись, затем 5.3
            p.insert_paragraph_before(marker)
            p.insert_paragraph_before("")
            return
    raise RuntimeError("Не найден заголовок раздела 5.3 для вставки рисунка 7.")


def figure_path(n: int) -> Path | None:
    p = FIG_DIR / f"fig_{n:02d}.png"
    return p if p.is_file() else None


def embed_image_above_caption(caption_paragraph, image_path: Path) -> None:
    """Рисунок в абзаце непосредственно над подписью; подпись (текущий абзац) не меняется."""
    parent_body = caption_paragraph._parent
    prev_el = caption_paragraph._element.getprevious()
    if prev_el is not None and prev_el.tag == W_P:
        prev_p = Paragraph(prev_el, parent_body)
        if paragraph_has_drawing(prev_p) and not prev_p.text.strip():
            return
        if not prev_p.text.strip() and not paragraph_has_drawing(prev_p):
            clear_paragraph(prev_p)
            run = prev_p.add_run()
            run.add_picture(str(image_path), width=IMG_WIDTH)
            return

    new_el = OxmlElement("w:p")
    caption_paragraph._element.addprevious(new_el)
    new_p = Paragraph(new_el, parent_body)
    run = new_p.add_run()
    run.add_picture(str(image_path), width=IMG_WIDTH)


def main() -> None:
    doc_path = Path(sys.argv[1]) if len(sys.argv) > 1 else OUT_DOCX
    if not doc_path.is_file():
        raise SystemExit(f"Нет файла: {doc_path}")

    doc = Document(str(doc_path))
    insert_figure_seven_block(doc)

    candidates: list[tuple[int, object, int, Path]] = []
    for i, p in enumerate(doc.paragraphs):
        m = CAPTION_RE.match(p.text.strip())
        if not m:
            continue
        n = int(m.group(1))
        if n in SKIP_FIGURES:
            continue
        prev_el = p._element.getprevious()
        if prev_el is not None and prev_el.tag == W_P:
            prev_p = Paragraph(prev_el, p._parent)
            if paragraph_has_drawing(prev_p) and not prev_p.text.strip():
                continue
        path = figure_path(n)
        if path is None:
            print("Предупреждение: нет файла для рисунка", n)
            continue
        candidates.append((i, p, n, path))

    for _i, p, _n, path in sorted(candidates, key=lambda x: -x[0]):
        embed_image_above_caption(p, path)

    doc.save(str(doc_path))
    print("Рисунки вставлены:", doc_path)


if __name__ == "__main__":
    main()
