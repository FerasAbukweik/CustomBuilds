"""Art-directed 60 fps DualSense product shots built from the storefront's original artwork."""

import json
import subprocess
from pathlib import Path
from functools import cache
from tempfile import TemporaryDirectory
from urllib.request import urlopen

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

from generate_voiceover import unmarked
from press_shots import PressShot

ROOT = Path(__file__).resolve().parent
PUBLIC = ROOT.parent / "FrontEnd/public"
W, H, FPS = 1920, 1080, 60
_IMAGE_MANIFEST = ROOT.parent / "Infrastructure/CustomBuilds.Persistence/Import/catalog-images.json"
_IMAGE_CACHE = TemporaryDirectory(prefix="custombuilds-artwork-")


@cache
def image_asset(path):
    """Resolve storefront artwork for the offline rendering tools."""
    urls = {entry["path"]: entry["url"] for entry in json.loads(_IMAGE_MANIFEST.read_text())}
    destination = Path(_IMAGE_CACHE.name) / path
    destination.parent.mkdir(parents=True, exist_ok=True)
    with urlopen(urls[path], timeout=20) as image:
        destination.write_bytes(image.read())
    return destination


class EditTiming:
    """Quantize speech-driven cuts and sound effects to the same 60 fps grid."""

    def __init__(self, words):
        def cue(text, edge="start"):
            match = next(w for w in words if unmarked(w["text"]) == text)
            return round(match[edge] * FPS) / FPS

        self.customize = cue("عدل")
        self.rise = cue("قدامك", "end")
        self.blue = cue("لون")
        self.pattern = cue("التصميم")
        self.buttons = cue("وبدك")
        self.triggers = cue("التريغرز")
        self.listen = cue("اسمع")
        silence = cue("هالتكة", "end")
        self.sticks = cue("حتى")
        gap_frames = round((self.sticks - silence) * FPS)
        if gap_frames < 26:
            raise ValueError("Insufficient speech break for both mouse clicks")
        click_scale = min(1, gap_frames / 48)
        self.face_click = silence + round(11 * click_scale) / FPS
        self.trigger_cut = silence + round(24 * click_scale) / FPS
        self.trigger_click = silence + round(37 * click_scale) / FPS
        self.white = cue("ستيكس")
        self.red = cue("لونها")
        self.accessories = cue("وكملها")
        self.outro = cue("صمم")
        self.cta_brand = next(
            w["start"]
            for w in words
            if w["start"] >= self.outro and unmarked(w["text"]) == "مع"
        )


def get_looks(*options):
    manifest = json.loads(
        subprocess.check_output(["node", ROOT / "product_layers.mjs", *options])
    )
    looks = {}
    for name, layers in manifest.items():
        plate = Image.new("RGBA", (1016, 714))
        for layer in layers:
            part = Image.open(image_asset(layer["src"])).convert("RGBA")
            if "clip" in layer:
                right = layer["clip"] == "inset(0 50% 0 0)"
                part.paste(
                    (0, 0, 0, 0), (508, 0, 1016, 714) if right else (0, 0, 508, 714)
                )
            plate.alpha_composite(part)
        # Some catalogue sprites also carry a floating thumbnail of the loose stick.
        # Use the physical body silhouette for a clean product-only frame.
        arr = np.array(plate)
        if name in ("white", "red"):
            alpha = arr[510:, :, 3]
            np.minimum(alpha, looks["stock"][510:, :, 3], out=alpha)
        # Interpolate premultiplied colors to avoid light edges around rotated cutouts.
        arr[:, :, :3] = np.rint(arr[:, :, :3] * (arr[:, :, 3:4] / 255))
        looks[name] = cv2.cvtColor(arr, cv2.COLOR_RGBA2BGRA)
    return looks


def backdrop(shade, lit, key_x, size):
    width, height = size
    # A broad, fixed softbox and a fine matte surface shared by the entire shot.
    yy, xx = np.mgrid[0:height, 0:width].astype(np.float32)
    falloff = np.exp(
        -1.2 * ((xx / width - key_x) / 0.73) ** 2 - ((yy / height - 0.26) / 0.93) ** 2
    )
    grain = np.random.default_rng(42).normal(0, 0.65, (height, width))
    frame = np.empty((height, width, 3), np.uint8)
    for ch in range(3):
        frame[:, :, 2 - ch] = np.clip(
            shade[ch] + (lit[ch] - shade[ch]) * falloff + grain, 0, 255
        )
    return frame


def contact_shadow(frame, x, y, width):
    # The two ends of the grip touch the surface. Keep the shadow tied to them.
    height, frame_width = frame.shape[:2]
    yy, xx = np.ogrid[:height, :frame_width]
    dx, dy = (xx - x) / width, (yy - y) / width
    shadow = 0.18 * np.exp(-((dx / 0.49) ** 2) - (dy / 0.021) ** 2)
    for grip in (-0.407, 0.407):
        shadow += 0.18 * np.exp(-(((dx - grip) / 0.072) ** 2) - (dy / 0.009) ** 2)
    return np.rint(frame * (1 - shadow[:, :, None])).astype(np.uint8)


def place(frame, sprite, xy, width, anchor=(508, 357), angle=0):
    scale = width / sprite.shape[1]
    matrix = cv2.getRotationMatrix2D(anchor, angle, scale)
    matrix[:, 2] = np.array(xy) - matrix[:, :2] @ np.array(anchor)
    # Only resample and composite the visible destination rectangle.
    h, w = sprite.shape[:2]
    corners = (
        np.array([[0, 0], [w, 0], [0, h], [w, h]]) @ matrix[:, :2].T + matrix[:, 2]
    )
    x0, y0 = np.maximum((0, 0), np.floor(corners.min(axis=0)).astype(int))
    x1, y1 = np.minimum(frame.shape[1::-1], np.ceil(corners.max(axis=0)).astype(int))
    if x0 >= x1 or y0 >= y1:
        return
    matrix[:, 2] -= (x0, y0)
    layer = cv2.warpAffine(sprite, matrix, (x1 - x0, y1 - y0), flags=cv2.INTER_LINEAR)
    target = frame[y0:y1, x0:x1]
    bg = cv2.multiply(
        target, cv2.cvtColor(255 - layer[:, :, 3], cv2.COLOR_GRAY2BGR), scale=1 / 255
    )
    target[:] = cv2.add(bg, layer[:, :, :3])


class ProductFilm:
    def __init__(self, timing, size=(W, H)):
        width, height = size
        self.vertical = height > width
        self.cues = timing
        self.looks = get_looks()
        self.face = PressShot(PUBLIC / "assets/dualsense-ps5.mp4", trigger=False)
        self.trigger = PressShot(PUBLIC / "assets/dualsense-ps5.mp4", trigger=True)
        self.pages = {}
        raw = ROOT / "raw_clips"
        if self.vertical:
            raw = raw / "vertical"
        for route in ("customize", "accessories"):
            page = cv2.imread(str(raw / f"{route}.png"))
            if page is None or page.shape[:2] != (height, width):
                raise ValueError(f"Record the full-HD {route} page before rendering")
            self.pages[route] = page
        # Reframe the actual store capture around the heading and first row of products.
        if not self.vertical:
            grid = self.pages["accessories"][92:983, 168:1752]
            self.pages["accessories"] = cv2.resize(
                grid, size, interpolation=cv2.INTER_LANCZOS4
            )

        self.paper = backdrop((169, 167, 158), (236, 234, 223), 0.38, size)
        self.center = (540, 890) if self.vertical else (960, 487)
        self.width = 930 if self.vertical else 1090
        self.stage = contact_shadow(
            self.paper,
            self.center[0],
            self.center[1] + self.width * 350 / 1016,
            self.width,
        )
        self.plates = {}
        for name, sprite in self.looks.items():
            frame = self.stage.copy()
            place(frame, sprite, self.center, self.width)
            self.plates[name] = frame

        end_x, end_y, end_width = (540, 900, 914) if self.vertical else (590, 489, 1005)
        shadow_y = end_y + end_width * 350 / 1016 if self.vertical else 840
        end = contact_shadow(
            backdrop((22, 23, 25), (78, 78, 77), 0.30, size), end_x, shadow_y, end_width
        )
        place(end, self.looks["red"], (end_x, end_y), end_width)
        card = Image.fromarray(cv2.cvtColor(end, cv2.COLOR_BGR2RGB))
        draw = ImageDraw.Draw(card)
        fonts = Path("/usr/share/fonts/truetype")
        brand = ImageFont.truetype(str(fonts / "ubuntu/Ubuntu-B.ttf"), 53)
        headline = ImageFont.truetype(str(fonts / "noto/NotoSansArabic-Bold.ttf"), 92)
        anchor = "ms" if self.vertical else "rs"
        draw.text(
            (540, 455) if self.vertical else (1780, 452),
            "CustomBuilds",
            font=brand,
            fill=(247, 246, 239),
            anchor=anchor,
        )
        draw.text(
            (540, 1420) if self.vertical else (1780, 592),
            "صمّم كنترولرك",
            font=headline,
            fill=(246, 202, 66),
            direction="rtl",
            language="ar",
            anchor=anchor,
        )
        self.end = cv2.cvtColor(np.asarray(card), cv2.COLOR_RGB2BGR)

    def press_frame(self, shot, t, click=None):
        frame = shot.frame(t, click)
        if self.vertical:
            # Keep the moving control in the centre of a full-height optical crop.
            center = 1120 if shot is self.face else 852
            frame = cv2.resize(
                frame[:, center - 304 : center + 304],
                (1080, 1920),
                interpolation=cv2.INTER_CUBIC,
            )
        return frame

    def frame(self, t):
        c = self.cues
        if t < c.customize:
            raise ValueError("Use the captured storefront for the home insert")
        if t < c.rise:
            return self.pages["customize"]
        if t < c.rise + 0.55:
            rise = 1 - (1 - min(1.0, (t - c.rise) / 0.55)) ** 3
            frame = cv2.addWeighted(self.paper, 1 - rise, self.stage, rise, 0)
            x, y = self.center
            place(
                frame,
                self.looks["stock"],
                (x, y + round((1330 if self.vertical else 865) * (1 - rise))),
                self.width,
            )
            return frame
        if t < c.blue:
            return self.plates["stock"]
        if t < c.pattern:
            return self.plates["blue"]
        if t < c.buttons:
            return self.plates["graphic"]
        if t < c.triggers:
            return self.press_frame(self.face, t)
        if t < c.listen:
            return self.press_frame(self.trigger, t)
        if t < c.trigger_cut:
            return self.press_frame(self.face, t, c.face_click)
        if t < c.sticks:
            return self.press_frame(self.trigger, t, c.trigger_click)
        if t < c.white:
            return self.plates["graphic"]
        if t < c.red:
            return self.plates["white"]
        if t < c.accessories:
            return self.plates["red"]
        if t < c.outro:
            return self.pages["accessories"]
        return self.end
