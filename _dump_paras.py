# -*- coding: utf-8 -*-
from pathlib import Path

import zipfile
from docx import Document

ROOT = Path(r"c:\Users\rodio\Desktop\PP")
TPL = ROOT / "_tpl_example.docx"
out = ROOT / "_paragraphs_dump.txt"

if not TPL.exists():
    src = ROOT / "_report_template_unzipped"
    with zipfile.ZipFile(TPL, "w", zipfile.ZIP_DEFLATED) as z:
        for f in src.rglob("*"):
            if f.is_file():
                z.write(f, f.relative_to(src).as_posix())

d = Document(str(TPL))
lines = []
for i, p in enumerate(d.paragraphs):
    t = (p.text or "").replace("\r", "").replace("\n", " ").strip()
    lines.append(f"{i}\t{t}")

out.write_text("\n".join(lines), encoding="utf-8")
print("wrote", len(lines), "lines")
