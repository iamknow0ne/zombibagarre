"""Restore only the arcade parts of a web build. No network or game execution."""
import json
import re
import sys
from pathlib import Path
from html.parser import HTMLParser

ASSETS = Path(__file__).resolve().parent / "files"
MANIFEST = "manifest.json" if (ASSETS / "manifest.json").exists() else "manifest.webmanifest"
LOADER = "/vitrail/saves/game-v1.js"


class Head(HTMLParser):
    def __init__(self, html):
        super().__init__()
        self.tags = []
        self.end = len(html)
        self.lines = [0] + [m.end() for m in re.finditer("\n", html)]
        self.feed(html)

    def position(self):
        line, col = self.getpos()
        return self.lines[line - 1] + col

    def handle_starttag(self, name, attrs):
        if name == "body":
            self.end = min(self.end, self.position())
        if self.position() < self.end:
            self.tags.append((name, dict(attrs), self.position(), self.get_starttag_text()))

    def handle_endtag(self, name):
        if name == "head":
            self.end = min(self.end, self.position())


def integrate(html):
    head = Head(html)
    point = next((pos + len(tag) for name, _, pos, tag in head.tags if name == "head"), None)
    if point is None:
        raise ValueError("Missing HTML head")
    scripts = [item for item in head.tags if item[0] == "script"]
    first = scripts[0][2] if scripts else head.end
    edits, found = [], set()
    for name, attrs, pos, tag in head.tags:
        if name == "meta" and pos < first and ("charset" in attrs or attrs.get("name") == "viewport"):
            point = pos + len(tag)
        key = attrs.get("rel") if name == "link" else attrs.get("name") if name == "meta" else None
        if key in ("manifest", "apple-touch-icon"):
            expected = MANIFEST if key == "manifest" else "home-180.png"
            if key in found or attrs.get("href") not in (expected, "./" + expected):
                edits.append((pos, pos + len(tag), ""))
                continue
        if key:
            found.add(key)
    cloud = [attrs for _, attrs, _, _ in scripts
             if "data-hostin-sync" in attrs or attrs.get("src") == LOADER]
    if cloud and (len(cloud) != 1 or cloud[0].get("src") != LOADER
                  or "defer" not in cloud[0] or "window.__hostinStart" not in html[:head.end]):
        raise ValueError("Check existing Cloud loader before publishing")
    extra = []
    for line in (ASSETS / "tags.html").read_text(encoding="utf-8").splitlines():
        _, attrs, _, _ = Head(line).tags[0]
        if (attrs.get("name") or attrs.get("rel")) not in found:
            extra.append(line)
    if not cloud:
        extra.append((ASSETS / "cloud.html").read_text(encoding="utf-8").strip())
    if extra:
        edits.append((point, point, "\n" + "\n".join(extra) + "\n"))
    for start, end, value in sorted(edits, reverse=True):
        html = html[:start] + value + html[end:]
    return html


def files():
    return ["index.html"] + [p.relative_to(ASSETS).as_posix() for p in ASSETS.rglob("*")
                             if p.is_file() and p.name not in ("tags.html", "cloud.html")]


def prepare(site):
    site = site.resolve()
    changed = {}
    for name in files():
        path = site / name
        if path.is_symlink() or path.resolve() != path:
            raise ValueError("Refusing link in " + name)
        previous = path.read_bytes() if path.exists() else None
        if name == "index.html":
            if not previous:
                raise ValueError("Build has no index.html")
            page = integrate(previous.decode("utf-8"))
            if integrate(page) != page:
                raise ValueError("Ambiguous head metadata")
            data = page.encode("utf-8")
        else:
            data = (ASSETS / name).read_bytes()
            if previous:
                if name == MANIFEST:
                    defaults = json.loads(data)
                    app = {**defaults, **json.loads(previous)}
                    for key in ("id", "scope", "start_url", "icons"):
                        app[key] = defaults[key]
                    if app.get("display") not in ("fullscreen", "standalone"):
                        app["display"] = defaults["display"]
                    if app == json.loads(previous):
                        continue
                    data = (json.dumps(app, indent=2, ensure_ascii=False) + "\n").encode()
                elif name == "install.html":
                    text = previous.decode("utf-8")
                    if "beforeinstallprompt" in text and MANIFEST in text and 'id="qr"' in text:
                        text = text.replace("et saisis ton code privé. Sans code,",
                                            "et scanne ton QR code ou saisis ton code privé. Sans code,")
                        data = text.encode("utf-8")
                elif name.startswith("saves/"):
                    # Never roll a newer shared client back to the recovery snapshot.
                    if b"Scanner un QR code" not in previous:
                        raise ValueError("Review shared Cloud client " + name)
                    continue
                elif previous.startswith(b"\x89PNG\r\n\x1a\n"):
                    size = int(name[5:8]).to_bytes(4, "big")
                    if previous[16:24] == size * 2:
                        continue
        if data != previous:
            changed[name] = data
    for name, data in changed.items():
        path = site / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)
    print("Arcade:", ", ".join(sorted(changed)) or "already integrated")
    return changed


if __name__ == "__main__":
    prepare(Path(sys.argv[1]))
