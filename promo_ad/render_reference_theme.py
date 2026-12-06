"""Restyle the approved Arabic commercial as a light, card-based product explainer."""

import argparse
import json
import subprocess
from functools import lru_cache
from pathlib import Path
from tempfile import TemporaryDirectory

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont, features

from press_shots import PressShot
from product_film import PUBLIC, image_asset, ROOT, get_looks, place
from render_ad import ffmpeg
from render_commercial import (
    ARABIC,
    LATIN,
    W,
    H,
    FPS,
    GOLD,
    SITE,
    BUTTON_CHANGE,
    PATTERN_CHANGE,
    CUSTOM_START,
    PERFORMANCE_START,
    STUDIO_START,
    END_START,
    FACE_CLICK,
    TRIGGER_CUT,
    TRIGGER_CLICK,
    STUDIO_SELECTIONS,
    NARRATION_CAPTIONS,
    Commercial,
    crop,
    smooth,
    export_film,
)

BASE_EDIT = ROOT / "custombuilds_commercial_arabic_subtitles.mp4"
OUTPUT = "custombuilds_commercial_reference_theme.mp4"
INK = (25, 27, 37)
GREY = (91, 95, 111)
PAPER = (249, 250, 253)
LIGHT_GREY = (179, 185, 205)
REGULAR = ARABIC.replace("-Bold", "-Regular")
PW, PH = 904, 624


def rgba(image):
    """Return premultiplied BGRA for compositing without a pale fringe."""
    return cv2.cvtColor(np.array(image.convert("RGBa")), cv2.COLOR_RGBA2BGRA)


def paste(frame, sprite, x, y):
    h, w = sprite.shape[:2]
    x, y = round(x), round(y)
    left, top = max(-x, 0), max(-y, 0)
    right, bottom = min(w, frame.shape[1] - x), min(h, frame.shape[0] - y)
    if right <= left or bottom <= top:
        return
    fg = sprite[top:bottom, left:right]
    bg = frame[y + top : y + bottom, x + left : x + right]
    bg[:] = cv2.add(
        fg[:, :, :3],
        cv2.multiply(
            bg, cv2.cvtColor(255 - fg[:, :, 3], cv2.COLOR_GRAY2BGR), scale=1 / 255
        ),
    )


@lru_cache(maxsize=120)
def lettering(value, size, color, font=ARABIC):
    face = ImageFont.truetype(font, size)
    shape = {"direction": "rtl", "language": "ar"} if font in (ARABIC, REGULAR) else {}
    l, t, r, b = face.getbbox(value, **shape)
    canvas = Image.new("RGBA", (r - l + 26, b - t + 26))
    ImageDraw.Draw(canvas).text((13 - l, 13 - t), value, fill=color, font=face, **shape)
    return rgba(canvas)


def put_text(frame, value, x, y, size, color, *, font=ARABIC, right=False, enter=1):
    if enter <= 0:
        return
    image = lettering(value, size, color, font)
    h, w = image.shape[:2]
    if enter < 1:
        e = float(smooth(enter))
        sigma = 5 * (1 - e)
        if sigma > 0.28:
            image = cv2.GaussianBlur(image, (0, 0), sigma)
        image = cv2.convertScaleAbs(image, alpha=e)
        y += (1 - e) * 17
    paste(frame, image, x - w if right else x - w / 2, y - h / 2)


def wash(dark=False):
    y, x = np.ogrid[:H, :W]
    colors = (
        (
            (9, 13, 30),
            (
                (0.64, 0.36, 0.82, 0.47, (18, 23, 47)),
                (0.17, 0.18, 0.54, 0.45, (7, 9, 22)),
            ),
        )
        if dark
        else (
            (247, 248, 252),
            (
                (0.04, 0.085, 0.46, 0.29, (-21, -13, 3)),
                (0.98, 0.32, 0.43, 0.23, (-6, -19, -3)),
                (0.60, 1.04, 0.58, 0.24, (9, -11, -19)),
            ),
        )
    )
    base, fields = colors
    rgb = np.empty((H, W, 3), np.float32)
    rgb[:] = base
    for cx, cy, rx, ry, color in fields:
        strength = np.exp(-(((x / W - cx) / rx) ** 2) - ((y / H - cy) / ry) ** 2)
        rgb += strength[:, :, None] * color
    rng = np.random.default_rng(14)
    rgb += rng.uniform(-0.46, 0.46, (H, W, 1)).astype(np.float32)
    return np.ascontiguousarray(np.uint8(np.clip(rgb, 0, 255))[:, :, ::-1])


@lru_cache(maxsize=24)
def card_shape(w, h, r):
    mask = Image.new("L", (w, h))
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, w - 1, h - 1), radius=r, fill=255)
    alpha = np.array(mask)
    # Separate the close contact from the wider, lower ambient shadow.
    pad = 84
    stencil = cv2.copyMakeBorder(alpha, pad, pad, pad, pad, cv2.BORDER_CONSTANT)
    ambient = cv2.GaussianBlur(stencil, (0, 0), 23)
    contact = cv2.GaussianBlur(stencil, (0, 0), 6)
    opacity = cv2.addWeighted(ambient, 0.16, contact, 0.09, 0)
    shadow = np.zeros((*stencil.shape, 4), np.uint8)
    shadow[:, :, 3] = opacity
    shadow[:, :, :3] = np.rint(opacity[:, :, None] * np.array([65, 45, 37]) / 255)
    return alpha, shadow, pad


def card(frame, pixels, x, y, *, radius=32, reflection=False):
    h, w = pixels.shape[:2]
    alpha, shadow, pad = card_shape(w, h, radius)
    paste(frame, shadow, x - pad, y - pad + 16)
    sprite = cv2.cvtColor(pixels, cv2.COLOR_BGR2BGRA)
    sprite[:, :, :3] = cv2.multiply(
        pixels, cv2.cvtColor(alpha, cv2.COLOR_GRAY2BGR), scale=1 / 255
    )
    sprite[:, :, 3] = alpha
    if reflection:
        depth = min(122, h)
        taper = (0.16 * (1 - np.arange(depth) / depth) ** 2)[:, None, None]
        reflected = np.uint8(cv2.GaussianBlur(sprite[-depth:][::-1], (5, 5), 0) * taper)
        paste(frame, reflected, x, y + h + 9)
    paste(frame, sprite, x, y)


@lru_cache(maxsize=12)
def chapter_chip(label, dark):
    font = ImageFont.truetype(REGULAR, 32)
    tw = int(font.getlength(label, direction="rtl"))
    canvas = Image.new("RGBA", (tw + 85, 67))
    draw = ImageDraw.Draw(canvas)
    draw.rounded_rectangle(
        (1, 1, canvas.width - 2, 65),
        32,
        fill=(35, 40, 61) if dark else (255, 255, 255),
        outline=(64, 70, 88) if dark else (225, 227, 236),
        width=2,
    )
    draw.ellipse((21, 25, 38, 42), fill=GOLD)
    draw.text(
        (canvas.width - 21, 31),
        label,
        font=font,
        fill=PAPER if dark else INK,
        anchor="rm",
        direction="rtl",
        language="ar",
    )
    return rgba(canvas)


class ReferenceCut:
    def __init__(self, work):
        if not features.check_feature("raqm"):
            raise RuntimeError("Arabic captions require RAQM.")
        self.light, self.navy = wash(), wash(True)
        self.plates = get_looks("--commercial")
        # A grey photographic sweep separates the white body from the pastel page.
        y, x = np.ogrid[:PH, :PW]
        light = np.exp(-(((x / PW - 0.19) / 0.94) ** 2) - ((y / PH - 0.08) / 0.86) ** 2)
        ground = np.exp(-(((y / PH - 0.91) / 0.14) ** 2) - ((x / PW - 0.47) / 0.6) ** 2)
        contact = np.exp(
            -(((y / PH - 0.932) / 0.024) ** 2) - ((x / PW - 0.51) / 0.34) ** 2
        )
        for grip in (0.21, 0.79):
            contact += 0.46 * np.exp(
                -(((x / PW - grip) / 0.058) ** 2) - ((y / PH - 0.927) / 0.016) ** 2
            )
        self.sweep = np.uint8(
            np.clip(
                np.stack(
                    [
                        base + light * key + ground * 9 - contact * 30
                        for base, key in ((174, 61), (169, 62), (161, 63))
                    ],
                    axis=-1,
                ),
                0,
                255,
            )
        )
        self.face = PressShot(PUBLIC / "assets/dualsense-ps5.mp4", trigger=False)
        self.trigger = PressShot(PUBLIC / "assets/dualsense-ps5.mp4", trigger=True)
        logo = work / "custombuilds.png"
        ffmpeg(
            "-width",
            80,
            "-height",
            80,
            "-i",
            image_asset("assets/custombuilds.svg"),
            "-frames:v",
            1,
            logo,
        )
        with Image.open(logo) as icon:
            self.icon = rgba(icon.convert("RGBA"))
        self.chips = {
            label: chapter_chip(label, dark)
            for label, dark in (
                ("استوديو التخصيص", False),
                ("القشرة والأزرار", False),
                ("الأزرار والتريغرز", True),
                ("على الموقع", False),
                ("تصميمك", False),
            )
        }
        self.parts = {}
        manifest = json.loads(
            subprocess.check_output(
                ["node", ROOT / "product_layers.mjs", "--commercial"]
            )
        )
        for label, stage in (("القشرة", 0), ("الأزرار", 2)):
            (layer,) = [
                v
                for v in manifest["yellowButtons"]
                if v["key"].split(":")[0] == str(stage)
            ]
            with Image.open(image_asset(layer["src"])) as im:
                im = im.convert("RGBA")
                im = im.crop(im.getchannel("A").getbbox())
                im.thumbnail((128, 89), Image.Resampling.LANCZOS)
                tile = Image.new("RGB", (206, 160), "#fcfcfe")
                tile.paste(
                    im, ((tile.width - im.width) // 2, (99 - im.height) // 2 + 6), im
                )
            out = cv2.cvtColor(np.array(tile), cv2.COLOR_RGB2BGR)
            put_text(out, label, 103, 127, 35, INK)
            self.parts[label] = out
        self.load_website()
        self.cta = Image.new("RGBA", (592, 110))
        draw = ImageDraw.Draw(self.cta)
        draw.rounded_rectangle((0, 0, 591, 109), 54, fill=GOLD)
        draw.text(
            (296, 53),
            "ابدأ التصميم الآن",
            font=ImageFont.truetype(ARABIC, 54),
            fill=INK,
            anchor="mm",
            direction="rtl",
            language="ar",
        )
        self.cta = rgba(self.cta)

    def load_website(self):
        folder = ROOT / "raw_clips/vertical"
        self.taps = json.loads((folder / "studio-taps.json").read_text())
        self.pages, self.options = {}, {}
        labels = {
            "stock": ("القشرة", "الأبيض"),
            "black": ("القشرة", "أسود"),
            "mw4": ("القشرة", "MW4"),
            "buttons": ("الأزرار", "أصفر"),
        }
        for name, _ in STUDIO_SELECTIONS:
            page = cv2.imread(str(folder / f"studio-{name}.png"))
            if page is None or page.shape[:2] != (H, W):
                raise ValueError(f"Missing full mobile storefront capture for {name}")
            self.pages[name] = cv2.resize(
                page, (540, 960), interpolation=cv2.INTER_AREA
            )
            tx, ty = self.taps.get(name, (138, 1412))
            # Extract the chosen swatch and its native check from the actual UI.
            half = 72 if name == "mw4" else 57
            square = page[ty - half : ty + half, tx - half : tx + half]
            field = np.full((312, 280, 3), (254, 253, 252), np.uint8)
            part, value = labels[name]
            put_text(field, part, 140, 47, 37, GREY, font=REGULAR)
            swatch = cv2.resize(square, (144, 144), interpolation=cv2.INTER_CUBIC)
            card(field, swatch, 68, 85, radius=22)
            put_text(
                field, value, 140, 268, 45, INK, font=LATIN if name == "mw4" else ARABIC
            )
            self.options[name] = field

    def masthead(self, frame, label, dark=False):
        chip = self.chips[label]
        paste(frame, chip, 86, 171)
        name = lettering("CustomBuilds", 40, PAPER if dark else INK, LATIN)
        h, w = name.shape[:2]
        x = W - 86 - w
        paste(frame, name, x, 204 - h / 2)
        logo = cv2.resize(self.icon, (51, 51), interpolation=cv2.INTER_AREA)
        paste(frame, logo, x - 55, 179)

    def title(self, frame, lines, starts, t, *, center=False, dark=False):
        for i, (line, start) in enumerate(zip(lines, starts)):
            color = (
                (PAPER if dark else INK) if i == 0 else (LIGHT_GREY if dark else GREY)
            )
            put_text(
                frame,
                line,
                540 if center else 979,
                402 + 126 * i,
                92,
                color,
                font=ARABIC if i == 0 else REGULAR,
                right=not center,
                enter=(t - start) / 0.23,
            )

    def product_card(self, frame, t, *, end=False):
        if t <= PATTERN_CHANGE:
            plate = self.plates["stock"]
        elif t < BUTTON_CHANGE:
            v = smooth((t - PATTERN_CHANGE) / 0.48)
            plate = cv2.addWeighted(
                self.plates["stock"], 1 - v, self.plates["graphic"], v, 0
            )
        else:
            v = smooth((t - BUTTON_CHANGE) / 0.38)
            plate = cv2.addWeighted(
                self.plates["graphic"], 1 - v, self.plates["yellowButtons"], v, 0
            )
        panel = self.sweep.copy()
        # Maintain a fixed contact plane and preserve the catalogue's proportions.
        p = smooth((t - END_START) / 1.10) if end else smooth(t / 1.15)
        width = 776 + 12 * p
        place(panel, plate, (452, 310), width, angle=-0.95 + 0.72 * p)
        top = 647 + round(16 * (1 - p))
        card(frame, panel, 88, top, reflection=True)

    def macro_card(self, frame, t):
        if t < TRIGGER_CUT:
            shot, target, click = self.face, (1180, 482), FACE_CLICK
            part = "الأزرار"
            age = t - PERFORMANCE_START
            width = 1030 - 22 * smooth(age / 1.15)
        else:
            shot, target, click = self.trigger, (825, 508), TRIGGER_CLICK
            part = "التريغرز"
            age = t - TRIGGER_CUT
            width = 1155 - 22 * smooth(age / 0.55)
        photo = crop(shot.frame(t, click, tactile=True), target, width, size=(PW, PH))
        # The small media label identifies which physical press the viewer hears.
        label = chapter_chip(part, True)
        paste(photo, label, PW - label.shape[1] - 27, 25)
        card(
            frame,
            photo,
            88,
            699 + round(15 * (1 - smooth(age / 0.30))),
            reflection=True,
        )

    def website(self, frame, t):
        name, mark = next((n, s) for n, s in reversed(STUDIO_SELECTIONS) if t >= s)
        elapsed = t - mark
        page = self.pages[name]
        if name in self.taps and elapsed < 0.38:
            x, y = (round(v / 2) for v in self.taps[name])
            page = page.copy()
            layer = page.copy()
            p = elapsed / 0.38
            cv2.circle(
                layer, (x, y), round(19 + 20 * p), (46, 175, 244), 3, cv2.LINE_AA
            )
            page = cv2.addWeighted(layer, 1 - smooth(p), page, smooth(p), 0)
        card(frame, page, 452, 578, radius=29)
        rise = 17 * (1 - smooth(elapsed / 0.23))
        card(
            frame,
            self.options[name],
            100,
            915 + round(rise),
            radius=32,
            reflection=True,
        )

    def frame(self, t):
        dark = PERFORMANCE_START <= t < STUDIO_START
        frame = (self.navy if dark else self.light).copy()
        if t < CUSTOM_START:
            self.masthead(frame, "استوديو التخصيص")
            self.title(
                frame, ("ليش كنترولرك", "زي الكل؟"), (-0.25, 0.92), t, center=True
            )
            self.product_card(frame, t)
        elif t < PERFORMANCE_START:
            self.masthead(frame, "القشرة والأزرار")
            if t < 5.05:
                self.title(
                    frame,
                    ("قشرة جديدة.", "أزرار صفراء."),
                    (CUSTOM_START, BUTTON_CHANGE),
                    t,
                )
            else:
                self.title(frame, ("كل تفصيلة", "على ذوقك."), (5.05, 6.01), t)
            self.product_card(frame, t)
            for text, mark, x in (
                ("القشرة", PATTERN_CHANGE, 551),
                ("الأزرار", BUTTON_CHANGE, 323),
            ):
                age = t - mark
                if age >= 0:
                    # The reference's accessory tiles settle in following the spoken cue.
                    p = smooth(age / 0.28)
                    tile = self.parts[text]
                    w, h = round(206 * (0.83 + 0.17 * p)), round(
                        160 * (0.83 + 0.17 * p)
                    )
                    tile = cv2.resize(tile, (w, h), interpolation=cv2.INTER_AREA)
                    card(
                        frame,
                        tile,
                        x + (206 - w) // 2,
                        1313 + round((1 - p) * 36),
                        radius=25,
                    )
        elif dark:
            self.masthead(frame, "الأزرار والتريغرز", dark=True)
            self.title(
                frame,
                ("مش بس شكل...", "أداء كمان."),
                (PERFORMANCE_START, PERFORMANCE_START + 0.22),
                t,
                dark=True,
            )
            self.macro_card(frame, t)
        elif t < END_START:
            self.masthead(frame, "على الموقع")
            # Each successive word is pinned until the end of the studio shot.
            a, b, c = [s for _, s in STUDIO_SELECTIONS[1:]]
            right = 979
            for word, start in (("اختار.", a), ("عدّل.", b), ("صمّم.", c)):
                put_text(
                    frame,
                    word,
                    right,
                    430,
                    89,
                    INK if start == a else GREY,
                    right=True,
                    enter=(t - start + 0.03) / 0.15,
                )
                right -= lettering(word, 89, INK).shape[1] - 2
            self.website(frame, t)
        else:
            self.masthead(frame, "تصميمك")
            self.title(
                frame, ("كنترولرك.", "على ذوقك."), (END_START, 17.49), t, center=True
            )
            self.product_card(frame, t, end=True)
            paste(frame, self.cta, (W - self.cta.shape[1]) / 2, 1360)
            put_text(frame, SITE, 540, 1516, 47, INK, font=LATIN)

        # When the large title itself transcribes the voice, it serves as the caption.
        for start, stop, text in NARRATION_CAPTIONS:
            if start <= t < stop:
                already_in_title = (
                    t < CUSTOM_START
                    or 5.10 <= t < 6.67
                    or STUDIO_START <= t < 14.69
                    or END_START <= t < 18.52
                )
                if not already_in_title:
                    if start == 2.76:
                        if t < 3.56:
                            text = "غيّر القشرة"
                        else:
                            text, start = "ولون الأزرار.", 3.56
                    put_text(
                        frame,
                        text,
                        540,
                        1611 if t >= STUDIO_START else 1570,
                        53,
                        PAPER if dark else INK,
                        font=REGULAR,
                        enter=(t - start + 0.035) / 0.11,
                    )
                break
        return frame


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preview", type=Path)
    parser.add_argument(
        "--output-name",
        type=Path,
        metavar="FILENAME",
        help="Save the render under a different MP4 filename in promo_ad",
    )
    parser.add_argument(
        "--background-only",
        action="store_true",
        help="Apply the reference gradients to the approved commercial's original timeline",
    )
    parser.add_argument(
        "--shadow-grey-buttons",
        action="store_true",
        help="Render the studio-first edit with Shadow Grey buttons and original black trim",
    )
    shell_options = parser.add_mutually_exclusive_group()
    shell_options.add_argument(
        "--plasma-purple",
        dest="studio_shell",
        action="store_const",
        const=("plasma-purple", "purple"),
    )
    shell_options.add_argument(
        "--titan-silver",
        dest="studio_shell",
        action="store_const",
        const=("titan-silver", "silver"),
    )
    shell_options.add_argument(
        "--designs",
        action="store_true",
        help="Render the approved Silver Hologram, PrismX, and Yotei sequence",
    )
    args = parser.parse_args()
    if args.output_name and (
        args.output_name.name != str(args.output_name)
        or args.output_name.suffix != ".mp4"
    ):
        parser.error("--output-name must be a plain MP4 filename")
    cv2.setNumThreads(4)
    with TemporaryDirectory(dir=ROOT) as temp:
        work = Path(temp)
        audio = BASE_EDIT
        if args.designs:
            film = Commercial(
                work,
                captions=True,
                backgrounds=(wash(), wash(True)),
                shadow_grey_buttons=True,
                studio_first=True,
                designs=True,
            )
            dest = "custombuilds_commercial_designs.mp4"
            audio = ROOT / "custombuilds_commercial_titan_silver.mp4"
        elif args.shadow_grey_buttons or args.studio_shell:
            film = Commercial(
                work,
                captions=True,
                backgrounds=(wash(), wash(True)),
                shadow_grey_buttons=True,
                studio_first=True,
                studio_shell=args.studio_shell,
            )
            if args.studio_shell:
                dest = f"custombuilds_commercial_{args.studio_shell[0].replace('-', '_')}.mp4"
                audio = ROOT / "custombuilds_commercial_shadow_grey.mp4"
            else:
                dest = "custombuilds_commercial_shadow_grey.mp4"
                audio = ROOT / "custombuilds_commercial_yellow_buttons.mp4"
        elif args.background_only:
            film = Commercial(work, captions=True, backgrounds=(wash(), wash(True)))
            dest = "custombuilds_commercial_original_pastel.mp4"
        else:
            film = ReferenceCut(work)
            dest = OUTPUT
        if args.preview:
            times = (
                0.12,
                1.50,
                3.61,
                4.30,
                5.74,
                8.23,
                9.34,
                10.87,
                12.10,
                13.36,
                14.52,
                15.74,
                17.94,
                20.12,
                21.42,
            )
            tiles = [
                cv2.resize(film.frame(t), (220, 392), interpolation=cv2.INTER_AREA)
                for t in times
            ]
            cv2.imwrite(
                str(args.preview),
                np.vstack([np.hstack(tiles[n : n + 5]) for n in (0, 5, 10)]),
            )
            return
        export_film(
            film, work, work / (args.output_name or dest), copy_audio_from=audio
        )


if __name__ == "__main__":
    main()
