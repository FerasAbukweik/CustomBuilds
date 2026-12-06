"""Refresh the approved commercial's storefront insert from the running app."""

import json
import os
import re
import subprocess
from contextlib import nullcontext
from pathlib import Path
from tempfile import TemporaryDirectory
from urllib.parse import urlsplit

import cv2
from PIL import ImageFont
from playwright.sync_api import expect, sync_playwright

from record_scenes import catalog, storefront
from render_commercial import (
    ARABIC,
    FPS,
    H,
    NARRATION_CAPTIONS,
    ROOT,
    W,
    caption_sprite,
    ffmpeg,
    graphics,
    phone_screen,
    place,
    smooth,
)
from render_reference_theme import wash

SOURCE = ROOT / "custombuilds_commercial_trigger_restored.mp4"
OUTPUT = ROOT / "custombuilds_commercial_bf6_phantom.mp4"
START, STOP = 456, 768
STUDIO = "customize"
SHOTS = (
    (456, "playstation"),
    (477, "silver"),
    (546, "frostline"),
    (621, "bf6-phantom"),
)


def capture(folder):
    existing_url = os.getenv("CUSTOMBUILDS_CAPTURE_URL")
    server = nullcontext(existing_url) if existing_url else storefront()
    with server as url, catalog(url) as api, sync_playwright() as pw:
        browser = pw.chromium.launch(channel="chrome", args=["--no-sandbox"])
        page = browser.new_page(
            viewport={"width": 540, "height": 960},
            device_scale_factor=2,
            color_scheme="light",
        )
        if api:

            def forward(route):
                request = urlsplit(route.request.url)
                upstream = (
                    api + request.path + ("?" + request.query if request.query else "")
                )
                route.fulfill(response=route.fetch(url=upstream))

            page.route("**/api/**", forward)
        page.route_web_socket(re.compile(r"/(\?token=|ng-cli-ws)"), lambda ws: None)

        def capture_page(name):
            page.evaluate("""async () => {
                await document.fonts.ready;
                const images = [...document.images].filter(image => {
                    const box = image.getBoundingClientRect();
                    return box.width && box.top < innerHeight && box.bottom > 0;
                });
                for (const image of images) image.loading = 'eager';
                await Promise.allSettled(images.map(image => image.decode()));
            }""")
            page.wait_for_timeout(400)
            page.screenshot(path=folder / f"{name}.png", animations="disabled")

        inventory = {
            row["key"]: row["options"]
            for row in page.request.get(f"{api or url}/api/controller-parts").json()
        }
        playstation_parts = {
            "Front shell": 0,
            "Center trim": 1,
            "Action buttons": 2,
            "D-pad": 3,
            "Share / Options": 4,
            "Touchpad": 10,
            "Rear paddles": 11,
        }

        def capture_build(name, finishes, active_part, *, platform="playstation"):
            if platform == "xbox":
                indices = {
                    "Front shell": 0,
                    "Share / Options": 3,
                    "Triggers & bumpers": 4,
                    "Rear paddles": 11,
                }
                storage_key = "cb.xbox.aim.draft"
            else:
                indices = playstation_parts
                storage_key = "cb.dualsense.aim.draft"
            draft = [None] * (max(indices.values()) + 1)
            for part, finish in {**finishes, "Rear paddles": "None"}.items():
                options = inventory[f"{platform}:{part}"]
                draft[indices[part]] = next(
                    i for i, option in enumerate(options) if option["name"] == finish
                )
            # Restore saved selections in a disposable browser, including showcase finishes
            # that may currently be out of stock.
            page.evaluate(
                """([platform, key, draft]) => {
                localStorage.setItem('cb.platform', platform);
                localStorage.setItem(key, JSON.stringify(draft));
            }""",
                [platform, storage_key, draft],
            )
            page.reload(wait_until="domcontentloaded")
            option = page.locator(".finish").filter(
                has=page.get_by_text(finishes[active_part], exact=True)
            )
            page.get_by_role("button", name=active_part, exact=True).click()
            expect(option).to_have_attribute("aria-pressed", "true")
            option.scroll_into_view_if_needed()
            capture_page(name)

        page.goto(f"{url}/{STUDIO}", wait_until="domcontentloaded")
        page.locator(".controller-layers img").first.wait_for()
        page.locator(".finish:enabled").first.wait_for()
        capture_page("playstation")
        capture_build(
            "silver",
            {
                "Front shell": "Silver Hologram",
                "Center trim": "Shadow Grey",
                "Touchpad": "Black",
                "Action buttons": "Shadow Grey",
                "D-pad": "Shadow Grey",
            },
            "Front shell",
        )
        catalog_data = json.loads((ROOT / "DesignCatalog.json").read_text())
        frostline = next(
            preset
            for preset in catalog_data["playstation"]
            if preset["id"] == "frostline"
        )
        capture_build("frostline", frostline["finishes"], "Action buttons")
        phantom = next(
            preset for preset in catalog_data["xbox"] if preset["id"] == "bf6-phantom"
        )
        capture_build(
            phantom["id"], phantom["finishes"], "Front shell", platform="xbox"
        )
        browser.close()


def insert(folder):
    backdrop = wash()
    title = graphics(("اختار. عدّل. صمّم.",), studio=True, light=True)
    screens = {
        name: phone_screen(cv2.imread(str(folder / f"{name}.png"))) for _, name in SHOTS
    }
    font = ImageFont.truetype(ARABIC, 59)
    captions = [
        (
            round(a * FPS) - 228,
            round(b * FPS) - 228,
            caption_sprite(s, font, light=True),
        )
        for a, b, s in NARRATION_CAPTIONS
        if 11.4 <= a < 16.6
    ]
    command = [
        "ffmpeg",
        "-v",
        "error",
        "-f",
        "rawvideo",
        "-pix_fmt",
        "bgr24",
        "-s",
        f"{W}x{H}",
        "-r",
        str(FPS),
        "-i",
        "-",
        "-vf",
        "scale=out_color_matrix=bt709,format=yuv420p,setsar=1",
        "-c:v",
        "libx264",
        "-threads",
        "6",
        "-preset",
        "fast",
        "-crf",
        "16",
        "-colorspace",
        "bt709",
        "-color_trc",
        "bt709",
        "-color_primaries",
        "bt709",
        str(folder / "insert.mp4"),
    ]
    with subprocess.Popen(command, stdin=subprocess.PIPE) as encoder:
        for index in range(START, STOP):
            name = next(n for mark, n in reversed(SHOTS) if index >= mark)
            screen = screens[name]
            elapsed = (index - START) / FPS
            progress = smooth(elapsed / 2.8)
            frame = backdrop.copy()
            place(
                frame,
                screen,
                (540, 979 + 11 * progress),
                694 + 55 * progress,
                anchor=(432, 757),
                angle=-1.7 + 2.2 * progress,
            )
            place(frame, title, (W / 2, H / 2), W, anchor=(W / 2, H / 2))
            for start, end, layer in captions:
                if start <= index < end:
                    h, w = layer.shape[:2]
                    place(frame, layer, (540, 1715), w, anchor=(w / 2, h / 2))
            encoder.stdin.write(memoryview(frame))
        encoder.stdin.close()
        if encoder.wait():
            raise RuntimeError("Storefront insert encoding failed")


def main():
    cv2.setNumThreads(3)
    with TemporaryDirectory(dir=ROOT) as directory:
        folder = Path(directory)
        capture(folder)
        insert(folder)
        # Both boundaries are IDR frames in the approved edit.
        ffmpeg(
            "-i",
            SOURCE,
            "-an",
            "-frames:v",
            START,
            "-c:v",
            "copy",
            folder / "opening.mp4",
        )
        ffmpeg(
            "-ss",
            STOP / FPS,
            "-i",
            SOURCE,
            "-an",
            "-c:v",
            "copy",
            folder / "ending.mp4",
        )
        playlist = folder / "parts.ffconcat"
        playlist.write_text(
            "ffconcat version 1.0\nfile opening.mp4\nfile insert.mp4\nfile ending.mp4\n"
        )
        ffmpeg(
            "-f",
            "concat",
            "-safe",
            0,
            "-i",
            playlist,
            "-i",
            SOURCE,
            "-map",
            "0:v",
            "-map",
            "1:a",
            "-c",
            "copy",
            "-movflags",
            "+faststart",
            folder / "ad.mp4",
        )
        (folder / "ad.mp4").replace(OUTPUT)


if __name__ == "__main__":
    main()
