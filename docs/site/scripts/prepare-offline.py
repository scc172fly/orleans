"""Adapt a built documentation site for opening with file://."""

from concurrent.futures import ThreadPoolExecutor
from functools import lru_cache
from html import unescape
import json
import os
from pathlib import Path
import re
import shutil
from urllib.parse import quote, unquote, urlsplit

SITE = Path(__file__).resolve().parent.parent
DIST = SITE / "dist"
SCRIPT = SITE / "scripts" / "offline-search.js"
if not (DIST / "index.html").is_file():
    raise SystemExit("请先构建文档站点。")


@lru_cache(maxsize=30000)
def resolve_link(value):
    parts = urlsplit(value)
    target = DIST / unquote(parts.path.removeprefix("/orleans/"))
    if target.is_dir():
        target /= "index.html"
    return target, parts


def adapt(page):
    source = page.read_text(encoding="utf-8")
    main = re.search(r"<main\b[^>]*>(.*?)</main>", source, re.DOTALL)
    entry = None
    if main and page.is_relative_to(DIST / "docs"):
        body = re.sub(r"<(?:script|style)\b[^>]*>.*?</(?:script|style)>", " ", main.group(1), flags=re.DOTALL)
        body = unescape(re.sub(r"<[^>]+>", " ", body))
        body = re.sub(r"\s+", " ", body).strip()
        title = re.search(r"<h1\b[^>]*>(.*?)</h1>", main.group(1), re.DOTALL)
        title = unescape(re.sub(r"<[^>]+>", "", title.group(1))).strip() if title else page.parent.name
        entry = [title, page.relative_to(DIST).as_posix(), body.lower()]

    def link(match):
        target, parts = resolve_link(match.group(2))
        relative = os.path.relpath(target, page.parent).replace(os.sep, "/")
        suffix = ("?" + parts.query if parts.query else "") + ("#" + parts.fragment if parts.fragment else "")
        return match.group(1) + quote(relative, safe="/.-_~") + suffix + match.group(3)

    source = re.sub(r'((?:href|src)=["\'])(/orleans/[^"\']*)(["\'])', link, source)
    source = re.sub(r'<script\b[^>]*type="module"[^>]*>.*?</script>', "", source, flags=re.DOTALL)
    source = source.replace('<details class="', '<details open class="')
    root = os.path.relpath(DIST, page.parent).replace(os.sep, "/") + "/"
    button = f'<button type="button" style="white-space:nowrap" data-offline-search data-root="{root}" data-index="{root}offline-search-index.js">搜索文档</button>'
    source = re.sub(r'<site-search\b.*?</site-search>', lambda _: button, source, flags=re.DOTALL)
    source = source.replace('<span style="font-size:0.85rem">离线浏览 · 站内搜索不可用</span>', button)
    source = re.sub(r'<button\b[^>]*data-offline-search[^>]*>搜索文档</button>', lambda _: button, source)
    source = re.sub(r'<script src="[^"]*offline-search\.js"></script>', "", source)
    source = source.replace("</body>", f'<script src="{root}offline-search.js"></script></body>')
    page.write_text(source, encoding="utf-8")
    return entry


pages = list(DIST.rglob("*.html"))
with ThreadPoolExecutor(max_workers=8) as executor:
    entries = [entry for entry in executor.map(adapt, pages) if entry]
(DIST / "offline-search-index.js").write_text(
    "window.orleansOfflineSearchIndex=" + json.dumps(entries, ensure_ascii=False, separators=(",", ":")) + ";",
    encoding="utf-8",
)
shutil.copyfile(SCRIPT, DIST / "offline-search.js")
print(f"已处理 {len(pages)} 个页面，搜索索引包含 {len(entries)} 个页面。")
