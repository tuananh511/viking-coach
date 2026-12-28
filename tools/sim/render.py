"""Dựng docs/demo.gif từ lệnh vẽ của Hud.cs thật (chạy trong tools/sim).
Cần .NET 8 SDK, ffmpeg, `pip install playwright` và `playwright install chromium`. Chạy từ gốc repo: python tools/sim/render.py"""
import base64, json, pathlib, subprocess, sys
from playwright.sync_api import sync_playwright

out = subprocess.run(["dotnet", "run", "--project", "tools/sim", "--", "demo"], capture_output=True, text=True, encoding="utf-8")
if out.returncode: sys.exit(out.stdout + out.stderr)
data = json.loads(out.stdout.strip().splitlines()[-1])
stills = pathlib.Path(sys.argv[1]) if len(sys.argv) > 1 else None   # tùy chọn: thư mục lưu vài khung hình PNG để soi

ff = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "image2pipe", "-c:v", "mjpeg", "-r", str(data["fps"]), "-i", "-", "-vf",
    "split[a][b];[a]palettegen=max_colors=200:stats_mode=full[p];[b][p]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle", "docs/demo.gif"], stdin=subprocess.PIPE)
with sync_playwright() as p:
    page = p.chromium.launch().new_page()
    page.goto(pathlib.Path("tools/sim/scene.html").resolve().as_uri())
    page.evaluate("([w,h])=>init(w,h)", [data["width"], data["height"]])
    for i, frame in enumerate(data["frames"]):
        url = page.evaluate("f=>{draw(f);return c.toDataURL('image/jpeg',.97)}", frame)
        ff.stdin.write(base64.b64decode(url.split(",")[1]))
        if stills and i in (20, 65, 118, 175):
            (stills / f"{i}.png").write_bytes(base64.b64decode(page.evaluate("c.toDataURL()").split(",")[1]))
ff.stdin.close()
sys.exit(ff.wait())
