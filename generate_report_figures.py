# -*- coding: utf-8 -*-
"""Генерирует PNG для отчёта (таблицы БД, Mermaid через Kroki). Скриншоты тестов не генерируются."""
from __future__ import annotations

import shutil
from pathlib import Path

import matplotlib.pyplot as plt
import requests

ROOT = Path(__file__).resolve().parent
OUT_DIR = ROOT / "report_figures"
KROKI_URL = "https://kroki.io/mermaid/png"


def kroki_png(source: str) -> bytes:
    r = requests.post(
        KROKI_URL,
        data=source.encode("utf-8"),
        headers={"Content-Type": "text/plain; charset=utf-8"},
        timeout=120,
    )
    r.raise_for_status()
    return r.content


def save_png(name: str, data: bytes) -> Path:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    path = OUT_DIR / name
    path.write_bytes(data)
    return path


def table_png(
    filename: str,
    title: str,
    headers: list[str],
    rows: list[list[str]],
    figsize=(9.0, 2.4),
) -> Path:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    path = OUT_DIR / filename
    fig, ax = plt.subplots(figsize=figsize)
    ax.axis("off")
    data = [headers] + rows
    tbl = ax.table(cellText=data, loc="center", cellLoc="left", colWidths=[1.0 / len(headers)] * len(headers))
    tbl.auto_set_font_size(False)
    tbl.set_fontsize(8)
    tbl.scale(1.0, 1.85)
    fig.suptitle(title, fontsize=11, y=0.98)
    fig.savefig(path, dpi=160, bbox_inches="tight", facecolor="white", pad_inches=0.15)
    plt.close(fig)
    return path


def main() -> None:
    # Таблицы 1–5
    table_png(
        "fig_01.png",
        "Таблица users (фрагмент)",
        ["id", "username", "role", "full_name", "is_active"],
        [
            ["1", "admin", "2", "Администратор", "1"],
            ["2", "operator1", "1", "Иванов И.И.", "1"],
            ["3", "guest_01", "0", "Петров П.П.", "1"],
        ],
    )
    table_png(
        "fig_02.png",
        "Таблица zones (фрагмент)",
        ["id", "name", "hourly_rate", "color"],
        [
            ["1", "VIP-зона", "150.0", "#9b59b6"],
            ["2", "Стандарт", "100.0", "#3498db"],
        ],
        figsize=(8.0, 1.8),
    )
    table_png(
        "fig_03.png",
        "Таблица computers (фрагмент)",
        ["id", "name", "zone_id", "status"],
        [
            ["1", "PC-01", "2", "0"],
            ["2", "PC-02", "2", "1"],
            ["3", "PC-VIP-1", "1", "0"],
        ],
    )
    table_png(
        "fig_04.png",
        "Таблица sessions (фрагмент)",
        ["id", "user_id", "computer_id", "tariff_id", "start_time", "status"],
        [
            ["1", "3", "1", "1", "2026-04-17 10:05:00", "1"],
            ["2", "3", "2", "2", "2026-04-17 12:00:00", "0"],
        ],
        figsize=(10.0, 2.0),
    )
    table_png(
        "fig_05.png",
        "Таблица products (фрагмент)",
        ["id", "name", "category", "price", "stock_quantity"],
        [
            ["1", "Вода 0.5л", "Напитки", "50", "24"],
            ["2", "Энергетик", "Напитки", "120", "18"],
            ["3", "Снек", "Еда", "80", "30"],
        ],
    )

    er = """erDiagram
  ZONES ||--o{ COMPUTERS : zone
  ZONES ||--o{ TARIFFS : zone
  USERS ||--o{ SHIFTS : admin
  USERS ||--o{ SESSIONS : user
  COMPUTERS ||--o{ SESSIONS : pc
  TARIFFS ||--o{ SESSIONS : tariff
  SHIFTS ||--o{ SESSIONS : shift
  USERS ||--o{ TRANSACTIONS : user
  SHIFTS ||--o{ TRANSACTIONS : shift
  PRODUCTS ||--o{ PRODUCT_SALES : product
  USERS ||--o{ PRODUCT_SALES : user
"""
    save_png("fig_06.png", kroki_png(er))
    shutil.copyfile(OUT_DIR / "fig_06.png", OUT_DIR / "fig_19.png")

    modules = """flowchart TB
  LW[LoginWindow] --> MW[MainWindow]
  MW --> CV[ClientsView]
  MW --> SH[ShopView]
  MW --> CM[ClubMapView]
  MW --> IV[InventoryView]
  MW --> TV[TariffsView]
  MW --> AV[AdminView]
  MW --> ST[StatisticsView]
"""
    save_png("fig_07.png", kroki_png(modules))

    deploy = """flowchart LR
  subgraph client[" "]
    WPF["WPF-клиент\nPCClubManager"]
  end
  subgraph storage[" "]
    DB[("SQLite\npcclub.db")]
  end
  WPF --> DB
"""
    save_png("fig_20.png", kroki_png(deploy))

    usecase = """flowchart TB
  OP((Оператор))
  AD((Администратор))
  GS((Гость))
  subgraph sys["ИС клуба"]
    A[Аутентификация]
    B[Сессии и карта зала]
    C[Клиенты и депозит]
    D[Магазин и склад]
    E[Смены и статистика]
  end
  OP --> A
  AD --> A
  OP --> B
  OP --> C
  OP --> D
  AD --> E
  GS --> B
  GS --> D
"""
    save_png("fig_21.png", kroki_png(usecase))

    sequence = """sequenceDiagram
  participant U as Пользователь
  participant A as AuthService
  participant M as MainWindow
  U->>A: логин и пароль
  A-->>M: успешная сессия
  M-->>U: отображение главного окна
"""
    save_png("fig_22.png", kroki_png(sequence))

    activity = """flowchart TD
  start([Начало продажи]) --> check{Остаток на складе}
  check -->|достаточно| sale[Списание quantity]
  sale --> rec[Запись product_sales]
  rec --> tr[Обновление transactions при необходимости]
  tr --> endok([Конец])
  check -->|недостаточно| cancel([Отмена операции])
"""
    save_png("fig_23.png", kroki_png(activity))

    print("Сохранено в", OUT_DIR)


if __name__ == "__main__":
    main()
