"""Record the PlayStation homepage opener in a disposable browser context."""

import argparse
import json
import os
import re
import signal
import socket
import subprocess
import time
from contextlib import contextmanager
from pathlib import Path
from tempfile import TemporaryDirectory
from urllib.error import URLError
from urllib.parse import urlsplit
from urllib.request import urlopen

from playwright.sync_api import expect, sync_playwright
from PIL import Image

ROOT = Path(__file__).resolve().parent
FRONTEND = ROOT.parent / "FrontEnd"
RAW = ROOT / "raw_clips"
SIZE = dict(width=1920, height=1080)
os.environ.setdefault("PLAYWRIGHT_BROWSERS_PATH", "0")


def is_store(url):
    try:
        with urlopen(url, timeout=2) as response:
            return b"CustomBuilds" in response.read(65536)
    except (URLError, OSError):
        return False


@contextmanager
def storefront():
    url = "http://127.0.0.1:4200"
    if is_store(url):
        yield url
        return
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        port = sock.getsockname()[1]
    url = f"http://127.0.0.1:{port}"
    ng = FRONTEND / "node_modules/.bin/ng"
    if not ng.exists():
        subprocess.run(["npm", "ci"], cwd=FRONTEND, check=True)
    with (ROOT / "server.log").open("w") as log:
        proc = subprocess.Popen(
            [
                ng,
                "serve",
                "--host",
                "127.0.0.1",
                "--port",
                str(port),
                "--live-reload=false",
                "--hmr=false",
            ],
            cwd=FRONTEND,
            env={**os.environ, "NG_CLI_ANALYTICS": "false"},
            stdout=log,
            stderr=subprocess.STDOUT,
            start_new_session=True,
        )
        try:
            for _ in range(150):
                if is_store(url):
                    break
                if proc.poll() is not None:
                    raise RuntimeError("Angular exited. See promo_ad/server.log")
                time.sleep(1)
            else:
                raise RuntimeError("Angular startup timed out. See promo_ad/server.log")
            yield url
        finally:
            if proc.poll() is None:
                os.killpg(proc.pid, signal.SIGTERM)
                proc.wait(timeout=15)


def catalog_ready(url):
    try:
        with urlopen(url + "/api/controller-parts", timeout=2) as res:
            parts = json.load(res)
        return bool(parts and parts[0]["options"])
    except (URLError, OSError, ValueError, KeyError, TypeError):
        return False


@contextmanager
def catalog(front):
    if catalog_ready(front):
        yield None
        return
    # A running frontend may predate its proxy configuration. Forward the browser's
    # requests to the actual project API, using a fresh seeded DB if it is offline.
    api = "http://127.0.0.1:5090"
    if catalog_ready(api):
        yield api
        return
    with socket.socket() as sock:
        sock.bind(("127.0.0.1", 0))
        api = f"http://127.0.0.1:{sock.getsockname()[1]}"
    project = ROOT.parent / "API/CustomBuilds.Api/CustomBuilds.Api.csproj"
    with TemporaryDirectory(dir=ROOT) as directory, (ROOT / "api.log").open("w") as log:
        build = Path(directory) / "build"
        subprocess.run(
            ["dotnet", "build", project, "-o", build],
            check=True,
            stdout=log,
            stderr=subprocess.STDOUT,
        )
        proc = subprocess.Popen(
            [
                "dotnet",
                build / "CustomBuilds.Api.dll",
                "--urls",
                api,
                "--ConnectionStrings:Application=",
                "--ConnectionStrings:Security=",
            ],
            cwd=directory,
            stdout=log,
            stderr=subprocess.STDOUT,
        )
        try:
            for _ in range(60):
                if catalog_ready(api):
                    break
                if proc.poll() is not None:
                    raise RuntimeError("Catalog API exited. See promo_ad/api.log")
                time.sleep(0.5)
            else:
                raise RuntimeError("Catalog API did not start. See promo_ad/api.log")
            yield api
        finally:
            if proc.poll() is None:
                proc.terminate()
                proc.wait(timeout=15)


def capture_home(page):
    expect(page.locator("h1")).to_contain_text("PlayStation")
    page.locator('[data-purpose="halo-promo-card"] img').wait_for()
    page.wait_for_function("document.querySelector('#film')?.readyState >= 2")
    page.wait_for_timeout(1800)
    page.evaluate("""async () => {
        await document.fonts.ready;
        await Promise.all([...document.images].filter(i => i.clientWidth).map(i => i.decode()));
        const slate = document.createElement('i');
        slate.id = 'promo-slate';
        slate.style.cssText = 'position:fixed;inset:0 auto auto 0;width:32px;height:32px;background:magenta;z-index:2147483647';
        document.body.append(slate);
        const film = document.querySelector('#film');
        film.pause();
        await new Promise(resolve => {
            film.addEventListener('seeked', resolve, {once:true});
            film.currentTime = 0.12;
        });
    }""")
    page.wait_for_timeout(400)
    page.evaluate("""() => {
        document.querySelector('#promo-slate').hidden = true;
        return document.querySelector('#film').play();
    }""")
    page.wait_for_timeout(5400)
    page.locator("#promo-slate").evaluate("e => e.hidden = false")
    page.wait_for_timeout(450)


def capture_mobile_editor(page, url, folder):
    """Capture one continuous real build, including the state before every tap."""
    folder.mkdir(parents=True, exist_ok=True)
    page.goto(f"{url}/customize", wait_until="domcontentloaded")
    page.locator(".controller-layers img").first.wait_for()
    theme = page.get_by_role("button", name="Dark theme")
    if theme.get_attribute("aria-pressed") != "true":
        theme.click()
    expect(theme).to_have_attribute("aria-pressed", "true")
    page.evaluate("document.fonts.ready")
    coords = {}

    def save(name, target):
        page.locator(".controller-layers img, .finish img").evaluate_all(
            """async images => {
                for (const i of images) i.loading = 'eager';
                await Promise.all(images.map(i => i.decode()));
            }"""
        )
        page.wait_for_timeout(200)
        rect = target.bounding_box()
        coords[name] = [
            round(3 * (rect["x"] + rect["width"] / 2)),
            round(3 * (rect["y"] + rect["height"] / 2)),
        ]
        page.screenshot(path=folder / f"{name}.png", animations="disabled")

    mw4 = page.locator(".finish").filter(has=page.get_by_text("MW4", exact=True))
    mw4.evaluate("e => e.scrollIntoView({block:'center', behavior:'instant'})")
    save("stock", mw4.locator(".swatch"))
    mw4.click()
    expect(mw4).to_have_attribute("aria-pressed", "true")
    save("mw4", mw4.locator(".swatch"))
    buttons = page.get_by_role("button", name="Action buttons", exact=True)
    buttons.click()
    expect(buttons).to_have_attribute("aria-pressed", "true")
    save("controls", buttons)
    yellow = page.locator(".finish").filter(has=page.get_by_text("Yellow", exact=True))
    pane = page.locator(".build-options")
    initial_scroll = pane.evaluate("e => e.scrollTop")
    yellow.scroll_into_view_if_needed()
    final_scroll = pane.evaluate("e => e.scrollTop")
    save("palette", yellow.locator(".swatch"))
    box = pane.bounding_box()
    coords["scroll"] = {
        "box": [round(3 * box[k]) for k in ("x", "y", "width", "height")],
        "delta": round(3 * (final_scroll - initial_scroll)),
    }
    yellow.click()
    expect(yellow).to_have_attribute("aria-pressed", "true")
    save("yellow", yellow.locator(".swatch"))
    (folder / "taps.json").write_text(json.dumps(coords))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--vertical", action="store_true")
    parser.add_argument(
        "--commercial",
        action="store_true",
        help="Capture the studio selections used in the short ad",
    )
    parser.add_argument(
        "--shadow-grey-buttons",
        action="store_true",
        help="Capture the commercial studio using Shadow Grey buttons",
    )
    shell_options = parser.add_mutually_exclusive_group()
    shell_options.add_argument(
        "--plasma-purple",
        dest="studio_shell",
        action="store_const",
        const=("Plasma Purple", "plasma-purple", "purple"),
    )
    shell_options.add_argument(
        "--titan-silver",
        dest="studio_shell",
        action="store_const",
        const=("Titan Silver", "titan-silver", "silver"),
    )
    parser.add_argument(
        "--designs",
        action="store_true",
        help="Capture the three approved ad studio states",
    )
    parser.add_argument(
        "--mobile-editor",
        action="store_true",
        help="Capture the actual mobile editor for the studio cut",
    )
    options = parser.parse_args()
    options.shadow_grey_buttons |= options.studio_shell is not None
    options.commercial |= options.shadow_grey_buttons or options.designs
    vertical = options.vertical or options.commercial
    raw = RAW / "vertical" if vertical else RAW
    if options.designs:
        raw /= "designs"
    elif options.studio_shell:
        raw /= options.studio_shell[1]
    elif options.shadow_grey_buttons:
        raw /= "shadow-grey"
    raw.mkdir(parents=True, exist_ok=True)
    viewport = dict(width=540, height=960) if vertical else SIZE
    with storefront() as url, catalog(url) as api, sync_playwright() as pw:
        browser = pw.chromium.launch(
            channel="chromium", args=["--autoplay-policy=no-user-gesture-required"]
        )

        def prepare_context(**options):
            ctx = browser.new_context(color_scheme="light", **options)
            if api:

                def forward(route):
                    request = urlsplit(route.request.url)
                    upstream = (
                        api
                        + request.path
                        + ("?" + request.query if request.query else "")
                    )
                    route.fulfill(response=route.fetch(url=upstream))

                ctx.route("**/api/**", forward)
            ctx.route_web_socket(re.compile(r"/(\?token=|ng-cli-ws)"), lambda ws: None)
            return ctx

        if options.mobile_editor:
            ctx = prepare_context(
                viewport=dict(width=390, height=850), device_scale_factor=3
            )
            try:
                capture_mobile_editor(ctx.new_page(), url, RAW / "mobile-editor")
            finally:
                ctx.close()
                browser.close()
            return
        home = RAW / "home.webm"
        if not options.commercial and (not vertical or not home.exists()):
            ctx = prepare_context(
                viewport=SIZE,
                device_scale_factor=1,
                record_video_dir=RAW,
                record_video_size=SIZE,
                record_video_fps=60,
            )
            page = ctx.new_page()
            video = page.video
            try:
                page.goto(url, wait_until="domcontentloaded")
                page.add_style_tag(
                    content="vite-error-overlay { display: none !important }"
                )
                capture_home(page)
            except BaseException:
                ctx.close()
                video.delete()
                raise
            ctx.close()
            video.path().replace(home)

        ctx = prepare_context(
            viewport=viewport, device_scale_factor=2 if vertical else 1
        )
        page = ctx.new_page()
        try:
            # Navigate directly. Each insert is a single frame from the fully loaded page.
            routes = [("customize", ".controller-layers img")]
            if not options.commercial:
                routes.append(("accessories", "article.product-card img"))
            for route, selector in routes:
                if vertical and route == "accessories":
                    # The store uses its two-column grid from 640 CSS pixels.
                    page.set_viewport_size(dict(width=648, height=1152))
                page.goto(f"{url}/{route}", wait_until="domcontentloaded")
                page.locator(selector).first.wait_for()
                page.evaluate("""async () => {
                    await document.fonts.ready;
                    const images = [...document.images].filter(i => i.clientWidth);
                    for (const image of images) image.loading = 'eager';
                    await Promise.all(images.map(i => i.decode()));
                }""")
                page.wait_for_timeout(400)
                if options.commercial:
                    taps = {}
                    button_color = (
                        "Shadow Grey" if options.shadow_grey_buttons else "Yellow"
                    )
                    shell, _, shell_slug = options.studio_shell or (
                        "Black",
                        "",
                        "black",
                    )
                    states = [
                        ("stock", ()),
                        (shell_slug, (("Front shell", shell),)),
                        ("mw4", (("Front shell", "MW4"),)),
                        ("buttons", (("Action buttons", button_color),)),
                    ]
                    if options.designs:
                        states = [
                            ("stock", ()),
                            (
                                "black",
                                (
                                    ("Center trim", "Shadow Grey"),
                                    ("Touchpad", "Black"),
                                    ("Action buttons", "Shadow Grey"),
                                    ("D-pad", "Shadow Grey"),
                                    ("Front shell", "Silver Hologram"),
                                ),
                            ),
                            (
                                "mw4",
                                (
                                    ("Center trim", "Navy Blue"),
                                    ("Touchpad", "Standard"),
                                    ("Action buttons", "Standard White"),
                                    ("D-pad", "Standard White"),
                                    ("Front shell", "PrismX"),
                                ),
                            ),
                            (
                                "buttons",
                                (
                                    ("D-pad", "Navy Blue"),
                                    ("Action buttons", "Navy Blue"),
                                ),
                            ),
                        ]
                    for slug, selections in states:
                        catalog_preview = False
                        for part, choice in selections:
                            tab = page.get_by_role("button", name=part, exact=True)
                            if tab.get_attribute("aria-pressed") != "true":
                                tab.click()
                            expect(page.locator(".part-heading h2")).to_have_text(part)
                            option = page.locator(".finish").filter(
                                has=page.get_by_text(choice, exact=True)
                            )
                            if options.designs and option.is_disabled():
                                # Preview the design in a disposable browser draft, retaining the true stock state.
                                inventory = page.request.get(
                                    f"{api or url}/api/controller-parts"
                                ).json()
                                part_inventory = next(
                                    item
                                    for item in inventory
                                    if item["key"] == f"playstation:{part}"
                                )
                                finish = next(
                                    item
                                    for item in part_inventory["options"]
                                    if item["name"] == choice
                                )
                                part_index = {
                                    "Front shell": 0,
                                    "Center trim": 1,
                                    "Action buttons": 2,
                                    "D-pad": 3,
                                    "Touchpad": 10,
                                }[part]
                                page.evaluate(
                                    """([part, index]) => {
                                    const key = 'cb.dualsense.aim.draft';
                                    const draft = JSON.parse(localStorage.getItem(key)) || [];
                                    draft[part] = index;
                                    localStorage.setItem(key, JSON.stringify(draft));
                                }""",
                                    [part_index, finish["sourceIndex"]],
                                )
                                page.reload(wait_until="domcontentloaded")
                                if tab.get_attribute("aria-pressed") != "true":
                                    tab.click()
                                expect(page.locator(".part-heading h2")).to_have_text(
                                    part
                                )
                                option.scroll_into_view_if_needed()
                                catalog_preview = True
                            else:
                                option.click(timeout=5000)
                            expect(option).to_have_attribute("aria-pressed", "true")
                        if selections:
                            page.locator(".controller-layers img").evaluate_all(
                                "images => Promise.all(images.map(image => image.decode()))"
                            )
                            option.locator("img").evaluate_all(
                                "images => Promise.all(images.map(image => image.decode()))"
                            )
                            page.wait_for_timeout(250)
                            if not catalog_preview:
                                swatch = option.locator(".swatch").bounding_box()
                                taps[slug] = [
                                    round(2 * (swatch["x"] + swatch["width"] / 2)),
                                    round(2 * (swatch["y"] + swatch["height"] / 2)),
                                ]
                        page.screenshot(
                            path=raw / f"studio-{slug}.png", animations="disabled"
                        )
                    (raw / "studio-taps.json").write_text(json.dumps(taps))
                    continue
                shot = raw / f"{route}.png"
                page.screenshot(path=shot, animations="disabled")
                if vertical and route == "accessories":
                    with Image.open(shot) as image:
                        frame = image.resize((1080, 1920), Image.Resampling.LANCZOS)
                    frame.save(shot)
        finally:
            ctx.close()
        browser.close()


if __name__ == "__main__":
    main()
