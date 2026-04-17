# -*- coding: utf-8 -*-
"""Обновляет подписи к рисункам 8–18 в готовом .docx (скриншоты не трогает)."""
from __future__ import annotations

import re
import sys
from pathlib import Path

from docx import Document

ROOT = Path(__file__).resolve().parent
OUT_DOCX = ROOT / "Отчет_производственная_практика_PCClubManager.docx"

CAPTIONS: dict[int, str] = {
    8: "Рисунок 8 – Окно входа в систему (LoginWindow)",
    9: "Рисунок 9 – Главное окно приложения и навигация (MainWindow)",
    10: "Рисунок 10 – Раздел «Клиенты» (ClientsView)",
    11: "Рисунок 11 – Раздел «Магазин» (ShopView)",
    12: "Рисунок 12 – Карта клуба и учёт сессий (ClubMapView)",
    13: "Рисунок 13 – Раздел администрирования (AdminView)",
    14: "Рисунок 14 – Статистика и отчётность (StatisticsView)",
    15: "Рисунок 15 – Результат тестирования авторизации",
    16: "Рисунок 16 – Результат тестирования операций с данными (магазин, депозит)",
    17: "Рисунок 17 – Результат тестирования сессий на карте клуба",
    18: "Рисунок 18 – Результат тестирования отчётности за период",
}

PREFIX_RE = re.compile(r"^Рисунок\s+(\d+)\s*[–-]")


def replace_paragraph_text(paragraph, new_text: str) -> None:
    runs = paragraph.runs
    if not runs:
        paragraph.add_run(new_text)
        return
    runs[0].text = new_text
    for r in runs[1:]:
        r._element.getparent().remove(r._element)


def main() -> None:
    path = Path(sys.argv[1]) if len(sys.argv) > 1 else OUT_DOCX
    if not path.is_file():
        raise SystemExit(f"Нет файла: {path}")

    doc = Document(str(path))
    changed = 0
    for p in doc.paragraphs:
        t = p.text.strip()
        m = PREFIX_RE.match(t)
        if not m:
            continue
        n = int(m.group(1))
        if n not in CAPTIONS:
            continue
        if t == CAPTIONS[n]:
            continue
        replace_paragraph_text(p, CAPTIONS[n])
        changed += 1

    doc.save(str(path))
    print(f"Обновлено подписей: {changed}. Файл: {path}")


if __name__ == "__main__":
    main()
