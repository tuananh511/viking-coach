"""Dựng docs/demo.gif và docs/demo-chat.gif từ lệnh vẽ thật của mod (chạy trong tools/sim).
Cần .NET 8 SDK, ffmpeg, `pip install playwright` và `playwright install chromium`.
Chạy từ gốc repo: python tools/sim/render.py [--stills THƯ_MỤC]   (--stills lưu thêm vài khung hình PNG để soi)"""
import base64, json, pathlib, subprocess, sys
from playwright.sync_api import sync_playwright

stills = pathlib.Path(sys.argv[sys.argv.index("--stills") + 1]) if "--stills" in sys.argv else None

def render(page, scenario, target):
    out = subprocess.run(["dotnet", "run", "--project", "tools/sim", "--", scenario], capture_output=True, text=True, encoding="utf-8")
    if out.returncode: sys.exit(out.stdout + out.stderr)
    data = json.loads(out.stdout.strip().splitlines()[-1])
    page.goto(pathlib.Path("tools/sim/scene.html").resolve().as_uri())
    page.evaluate("([w,h])=>init(w,h)", [data["width"], data["height"]])
    ff = subprocess.Popen(["ffmpeg", "-y", "-loglevel", "error", "-f", "image2pipe", "-c:v", "mjpeg", "-r", str(data["fps"]), "-i", "-", "-vf",
        "split[a][b];[a]palettegen=max_colors=200:stats_mode=full[p];[b][p]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle", target], stdin=subprocess.PIPE)
    frames = data["frames"]
    for i, frame in enumerate(frames):
        url = page.evaluate("([f,n])=>{draw(f,n);return c.toDataURL('image/jpeg',.97)}", [frame, data.get("note")])
        ff.stdin.write(base64.b64decode(url.split(",")[1]))
        # Khung cuối của mỗi đoạn, là lúc nội dung đã đầy đủ.
        if stills and (i + 1 == len(frames) or frames[i + 1]["caption"] != frame["caption"]):
            (stills / f"{scenario}-{i:03}.png").write_bytes(base64.b64decode(page.evaluate("c.toDataURL()").split(",")[1]))
    ff.stdin.close()
    if ff.wait(): sys.exit("ffmpeg lỗi")

with sync_playwright() as p:
    page = p.chromium.launch().new_page()
    render(page, "demo", "docs/demo.gif")
    render(page, "demo-chat", "docs/demo-chat.gif")
