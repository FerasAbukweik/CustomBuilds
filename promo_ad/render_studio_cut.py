"""Render the vertical studio commercial using the live editor and catalogue artwork."""

import argparse
import json
from pathlib import Path
from tempfile import TemporaryDirectory

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont, features

from product_film import PUBLIC, image_asset, ROOT, get_looks, place
from render_ad import ffmpeg
from render_commercial import (
    ARABIC,
    FPS,
    GOLD,
    H,
    LATIN,
    SITE,
    W,
    WHITE,
    export_film,
    smooth,
    soundtrack,
)

BEAT = 60 / 112.5
SHOW, CARBON, GRAPHIC, BUTTONS = (beat * BEAT for beat in (4, 6, 8, 10))
DETAIL, STICK, STUDIO, END = (beat * BEAT for beat in (12, 15, 19, 30))
TAPS = (10.72, 12.08, 13.54)
# Source in/out in the user's clean recording, followed by destination time.
VOICE = (
    (0, 1.91, 0.04),
    (12.89, 14.75, 2.16),
    (2.16, 3.88, 4.29),
    (4.12, 5.80, 8.13),
    (8.55, 9.22, TAPS[0] - 0.05),
    (9.45, 10.12, TAPS[1] - 0.07),
    (10.19, 10.81, TAPS[2] - 0.13),
    (10.87, 12.53, 14.07),
    (12.89, 14.75, 16.18),
    (14.96, 17.23, 18.75),
)


def bgra(image):
    return cv2.cvtColor(np.asarray(image.convert("RGBa")), cv2.COLOR_RGBA2BGRA)


def studio_light(warm):
    y, x = np.ogrid[:H, :W]
    key = np.exp(-2 * ((x - 290) / 900) ** 2 - 1.8 * ((y - 804) / 855) ** 2)
    bounce = np.exp(-2 * ((x - 937) / 590) ** 2 - 2 * ((y - 1090) / 580) ** 2)
    floor = np.exp(-3 * ((y - 1280) / 248) ** 2 - 1.2 * ((x - 492) / 640) ** 2)
    grain = np.random.default_rng(43).normal(0, 0.55, (H, W))
    channels = [
        [10, 11, 13][i] + key * k + bounce * r + floor * f + grain
        for i, (k, r, f) in enumerate(
            zip((30, 31, 32), (12, 17, 25) if warm else (19, 16, 12), (10, 13, 16))
        )
    ]
    return np.uint8(np.clip(np.stack(channels, axis=-1), 0, 255))


def overlay(frame, sprite, x, y):
    """Fast, integer-aligned blend of a premultiplied overlay, centered on x/y."""
    h, w = sprite.shape[:2]
    x, y = round(x - w / 2), round(y - h / 2)
    target = frame[y : y + h, x : x + w]
    target[:] = cv2.add(
        cv2.multiply(
            target,
            cv2.cvtColor(255 - sprite[:, :, 3], cv2.COLOR_GRAY2BGR),
            scale=1 / 255,
        ),
        sprite[:, :, :3],
    )


def words(text, size, color=WHITE, *, latin=False):
    font = ImageFont.truetype(LATIN if latin else ARABIC, size)
    style = {} if latin else {"direction": "rtl", "language": "ar"}
    left, top, right, bottom = font.getbbox(text, **style)
    canvas = Image.new("RGBA", (right - left + 6, bottom - top + 6))
    ImageDraw.Draw(canvas).text(
        (3 - left, 3 - top), text, font=font, fill=color, **style
    )
    return bgra(canvas)


def studio_ui_frame(page, scroll, dy, progress):
    """Join two overlapping real viewport captures to replay the actual palette scroll."""
    x, y, w, h = scroll["box"]
    strip = np.vstack(
        (page[y : y + h, x : x + w], dy[y + h - scroll["delta"] : y + h, x : x + w])
    )
    offset = round(scroll["delta"] * progress)
    frame = page.copy()
    frame[y : y + h, x : x + w] = strip[offset : offset + h]
    return frame


class StudioCut:
    def __init__(self, work):
        if not features.check_feature("raqm"):
            raise RuntimeError("Arabic typography needs libraqm.")
        self.stage, self.hero = studio_light(False), studio_light(True)
        self.plates = get_looks("--studio-cut")
        # A soft directional key, constrained to the authentic sprite alpha.
        y, x = np.ogrid[-1:1:714j, -1:1:1016j]
        light = 0.94 + 0.13 * np.exp(
            -(((x + 0.4) / 0.82) ** 2) - ((y + 0.64) / 0.78) ** 2
        )
        for image in self.plates.values():
            image[:, :, :3] = np.minimum(
                image[:, :, :3] * light[:, :, None], image[:, :, 3:4]
            ).astype(np.uint8)
        self.sweep = np.arange(1016)[None, :] + 0.20 * np.arange(714)[:, None]
        sy, sx = np.ogrid[-1:1:120j, -1:1:900j]
        shadow = np.exp(-4 * sx * sx - 6 * sy * sy)
        for grip in [-0.76, 0.76]:
            shadow += 0.43 * np.exp(-(((sx - grip) / 0.1) ** 2) - (sy / 0.21) ** 2)
        self.shadow = np.zeros((120, 900, 4), np.uint8)
        self.shadow[:, :, 3] = (shadow * 122).astype(np.uint8)

        self.copy = {}
        icon = work / "studio-logo.png"
        ffmpeg(
            "-width",
            84,
            "-height",
            84,
            "-i",
            image_asset("assets/custombuilds.svg"),
            "-frames:v",
            1,
            icon,
        )
        with Image.open(icon) as im:
            name = words("CustomBuilds", 49, latin=True)
            lock = Image.new("RGBA", (im.width + 15 + name.shape[1], 84))
            lock.alpha_composite(im.convert("RGBA"), (0, 0))
            ImageDraw.Draw(lock).text(
                (im.width + 15, 42),
                "CustomBuilds",
                font=ImageFont.truetype(LATIN, 49),
                fill=WHITE,
                anchor="lm",
            )
            self.logo = bgra(lock)
        self.logo_small = cv2.resize(
            self.logo, None, fx=0.75, fy=0.75, interpolation=cv2.INTER_AREA
        )

        self.rail = {}
        names = ("crimson", "carbon", "yellowButtons")
        for selected in (*names, "graphic"):
            rail = np.zeros((187, 847, 3), np.uint8)
            alpha = np.zeros(rail.shape[:2], np.uint8)
            for i, (key, label) in enumerate(
                zip(names, ("Crimson Red", "Carbon", "MW4"))
            ):
                cx = 138 + 285 * i
                plate_name = (
                    "graphic"
                    if key == "yellowButtons" and selected == "graphic"
                    else key
                )
                mini = cv2.resize(
                    self.plates[plate_name], (132, 93), interpolation=cv2.INTER_AREA
                )
                ink = 1 if selected == plate_name else 0.56
                x0, y0 = cx - 66, 6
                rail[y0 : y0 + 93, x0 : x0 + 132] = np.uint8(ink * mini[:, :, :3])
                alpha[y0 : y0 + 93, x0 : x0 + 132] = np.uint8(ink * mini[:, :, 3])
                label_im = words(
                    label,
                    32,
                    GOLD if plate_name == selected else (206, 210, 215, 255),
                    latin=True,
                )
                h, w = label_im.shape[:2]
                x0 = cx - w // 2
                rail[116 : 116 + h, x0 : x0 + w] = label_im[:, :, :3]
                alpha[116 : 116 + h, x0 : x0 + w] = label_im[:, :, 3]
                if plate_name == selected:
                    rail[167:170, cx - 23 : cx + 23] = GOLD[:3][::-1]
                    alpha[167:170, cx - 23 : cx + 23] = 255
            self.rail[selected] = np.dstack((rail, alpha))

        self.cta = Image.new("RGBA", (582, 108))
        draw = ImageDraw.Draw(self.cta)
        draw.rounded_rectangle((0, 0, 581, 107), radius=54, fill=GOLD)
        draw.text(
            (291, 54),
            "صمّم كنترولرك الآن",
            font=ImageFont.truetype(ARABIC, 52),
            fill=(30, 32, 35, 255),
            anchor="mm",
            language="ar",
            direction="rtl",
        )
        self.cta = bgra(self.cta)
        self.url = words(SITE, 42, (232, 231, 225, 255), latin=True)
        self._load_editor()

        # Use the original moving close-up of a black thumbstick. Cut before the source changes shot.
        clip = ffmpeg(
            "-ss",
            10.65,
            "-i",
            PUBLIC / "assets/dualsense-ps5.mp4",
            "-frames:v",
            44,
            "-vf",
            "crop=1250:1080:340:0,scale=900:778",
            "-an",
            "-pix_fmt",
            "bgr24",
            "-f",
            "rawvideo",
            "-",
            capture=True,
        )
        self.stick = np.frombuffer(clip, np.uint8).reshape(-1, 778, 900, 3)
        yy = np.arange(934)
        self.photo_alpha = (255 * smooth(yy / 161) * smooth((933 - yy) / 193)).astype(
            np.uint8
        )[:, None]
        self.photo_alpha = np.broadcast_to(self.photo_alpha, (934, W)).copy()

    def _load_editor(self):
        folder = ROOT / "raw_clips/mobile-editor"
        self.coords = json.loads((folder / "taps.json").read_text())
        self.screens = {
            n: cv2.imread(str(folder / (n + ".png")))
            for n in ("stock", "mw4", "controls", "palette", "yellow")
        }
        if not all(
            im is not None and im.shape[:2] == (2550, 1170)
            for im in self.screens.values()
        ):
            raise RuntimeError(
                "Capture the studio using record_scenes.py --mobile-editor."
            )
        scroll = self.coords["scroll"]
        if not 0 < scroll["delta"] < scroll["box"][3]:
            raise ValueError("Palette capture needs overlapping rows")
        # Extend the site's own backdrop to the vertical edges of the edit.
        # Only the bottom of the scroll pane feathers out, below its swatch labels.
        sample = self.screens["stock"][461:462]
        bg = cv2.resize(sample, (W, H), interpolation=cv2.INTER_LINEAR)
        yy = np.arange(H)[:, None]
        light = (0.79 + 0.21 * np.exp(-(((yy - 860) / 630) ** 2)))[:, :, None]
        self.website_bg = np.uint8(bg * light)
        self.view_width = 1012
        self.view_height = round(1660 * self.view_width / 1170)
        fade = smooth(np.arange(self.view_height) / 20) * smooth(
            (self.view_height - 1 - np.arange(self.view_height)) / 88
        )
        self.view_alpha = np.ascontiguousarray(
            np.broadcast_to(np.float32(fade)[:, None], (self.view_height, W))
        )

    def type(self, frame, text, pt, size, color=WHITE):
        key = (text, size, color)
        if key not in self.copy:
            self.copy[key] = words(*key)
        overlay(frame, self.copy[key], *pt)

    def wipe(self, old, new, p):
        if p <= 0:
            return self.plates[old]
        if p >= 1:
            return self.plates[new]
        w = np.float32(smooth((1250 * p - 8 - self.sweep) / 19 + 0.5))
        return cv2.blendLinear(self.plates[new], self.plates[old], w, 1 - w)

    def product(self, plate, center, width, angle, *, final=False):
        frame = (self.hero if final else self.stage).copy()
        x, y = center
        place(
            frame,
            self.shadow,
            (x + 4, y + width * 0.327 + 21),
            width * 0.96,
            anchor=(450, 60),
        )
        place(frame, plate, center, width, angle=angle)
        return frame

    def hook(self, t):
        # Hold both finishes in one matched silhouette on the spoken comparison.
        split = 0.50 * smooth((t - 0.35) / 0.45) * (1 - smooth((t - 1.55) / 0.47))
        plate = self.wipe("yellowButtons", "stock", split)
        p = smooth(t / SHOW)
        frame = self.product(
            plate, (531 + 9 * p, 993 - 20 * p), 1019 - 48 * p, -4.5 + 3.9 * p
        )
        overlay(frame, self.logo_small, 517, 308)
        self.type(frame, "ليش كنترولرك", (520, 438), 96)
        self.type(frame, "زي الكل؟", (520, 564), 110, GOLD)
        opacity = smooth((t - 0.52) / 0.22) * (1 - smooth((t - 1.60) / 0.22))
        if opacity > 0:
            for label, color, x in (("العادي", WHITE, 315), ("تصميمك", GOLD, 735)):
                key = (label, 44, color)
                if key not in self.copy:
                    self.copy[key] = words(*key)
                overlay(frame, np.uint8(opacity * self.copy[key]), x, 1411)
        return frame

    def showcase(self, t):
        if t < CARBON:
            look = "crimson"
            plate = self.wipe("yellowButtons", look, smooth((t - SHOW) / 0.22))
        elif t < GRAPHIC:
            look = "carbon"
            plate = self.wipe("crimson", look, smooth((t - CARBON) / 0.22))
        else:
            look = "yellowButtons"
            plate = (
                self.wipe("carbon", "graphic", smooth((t - GRAPHIC) / 0.24))
                if t < BUTTONS
                else self.wipe("graphic", look, smooth((t - BUTTONS) / 0.24))
            )
        p = smooth((t - SHOW) / (DETAIL - SHOW))
        frame = self.product(plate, (540, 973 - 9 * p), 971 + 19 * p, -0.6 + 2 * p)
        if t < GRAPHIC:
            self.type(frame, "كنترولرك.", (520, 387), 91)
            self.type(frame, "على ذوقك.", (520, 512), 106, GOLD)
        elif t < 5.13:
            self.type(frame, "غيّر القشرة", (520, 469), 94)
        else:
            self.type(frame, "ولون الأزرار.", (520, 469), 94, GOLD)
        overlay(
            frame, self.rail["graphic" if GRAPHIC <= t < BUTTONS else look], 518, 1459
        )
        return frame

    def details(self, t):
        if t < STICK:
            p = smooth((t - DETAIL) / (STICK - DETAIL))
            frame = self.stage.copy()
            # Anchor on the catalogue face buttons. No retexturing or geometry warp.
            place(
                frame,
                self.plates["yellowButtons"],
                (587 - 44 * p, 653 + 8 * p),
                1580 + 70 * p,
                anchor=(761, 240),
                angle=-6 + 2 * p,
            )
            # Fall off into the real stage in the copy area, away from the controls.
            alpha = np.float32(smooth(np.arange(270) / 269))[:, None]
            alpha = np.ascontiguousarray(np.broadcast_to(alpha, (270, W)))
            frame[1100:1370] = cv2.blendLinear(
                self.stage[1100:1370], frame[1100:1370], alpha, 1 - alpha
            )
            frame[1370:] = self.stage[1370:]
            self.type(frame, "من لون الأزرار", (520, 1318), 84)
            self.type(frame, "لأصغر تفصيلة.", (520, 1443), 97, GOLD)
        else:
            frame = self.stage.copy()
            progress = (t - STICK) / (STUDIO - STICK) * (len(self.stick) - 1)
            i = int(progress)
            raw = cv2.addWeighted(
                self.stick[i],
                1 - progress + i,
                self.stick[min(i + 1, len(self.stick) - 1)],
                progress - i,
                0,
            )
            photo = cv2.resize(raw, (W, 934), interpolation=cv2.INTER_CUBIC)
            region = frame[356:1290]
            region[:] = cv2.blendLinear(
                photo,
                region,
                self.photo_alpha.astype(np.float32) / 255,
                (255 - self.photo_alpha).astype(np.float32) / 255,
            )
            self.type(frame, "كل تفصيلة", (520, 1352), 83)
            self.type(frame, "عَ ذوقك.", (520, 1460), 94, GOLD)
        return frame

    def editor(self, t):
        first, tab, button = TAPS
        if t < first:
            state = "stock"
        elif t < tab:
            state = "mw4"
        elif t < button:
            state = "controls"
        else:
            state = "yellow"
        page = self.screens[state]
        if tab + 0.37 <= t < button:
            s = smooth((t - tab - 0.37) / 0.50)
            page = (
                self.screens["palette"]
                if s >= 1
                else studio_ui_frame(
                    page, self.coords["scroll"], self.screens["palette"], s
                )
            )
        # Mark the physical point of each real click. The active border and the
        # changed preview underneath both come from the store itself.
        page = page[462:2122].copy()
        for time, name in zip(TAPS, ("mw4", "controls", "yellow")):
            q = (t - time + 0.09) / 0.46
            if 0 < q < 1:
                x, y = self.coords[name]
                opacity = 0.84 * smooth(q / 0.18) * (1 - smooth((q - 0.31) / 0.69))
                layer = page.copy()
                cv2.circle(
                    layer,
                    (x, y - 462),
                    round(21 + 44 * q),
                    GOLD[:3][::-1],
                    4,
                    cv2.LINE_AA,
                )
                page = cv2.addWeighted(layer, opacity, page, 1 - opacity, 0)
        stage = self.website_bg.copy()
        section = cv2.resize(
            page, (self.view_width, self.view_height), interpolation=cv2.INTER_AREA
        )
        pad = (W - self.view_width) // 2
        section = cv2.copyMakeBorder(section, 0, 0, pad, pad, cv2.BORDER_REPLICATE)
        region = stage[261 : 261 + self.view_height]
        region[:] = cv2.blendLinear(
            section, region, self.view_alpha, 1 - self.view_alpha
        )
        if t < first - 0.05:
            overlay(stage, self.url, 520, 214)
        elif t < tab - 0.04:
            self.type(stage, "اختار،", (520, 232), 72, GOLD)
        elif t < button - 0.06:
            self.type(stage, "عدّل،", (520, 232), 72, GOLD)
        elif t < 14.16:
            self.type(stage, "صمّم.", (520, 232), 72, GOLD)
        else:
            self.type(stage, "وشوف تصميمك مباشرة.", (519, 232), 67)
        return stage

    def frame(self, t):
        if t < SHOW:
            return self.hook(t)
        if t < DETAIL:
            return self.showcase(t)
        if t < STUDIO:
            return self.details(t)
        if t < END:
            return self.editor(t)
        p = smooth((t - END) / 3)
        frame = self.product(
            self.plates["yellowButtons"],
            (538, 816 - 9 * p),
            974 + 21 * p,
            -2 + 2 * p,
            final=True,
        )
        overlay(frame, self.logo, 519, 328)
        self.type(frame, "كنترولرك. على ذوقك.", (520, 1255), 81)
        overlay(frame, self.cta, 520, 1408)
        overlay(frame, self.url, 520, 1515)
        return frame


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preview", type=Path)
    args = parser.parse_args()
    cv2.setNumThreads(3)
    with TemporaryDirectory(dir=ROOT) as temp:
        work = Path(temp)
        film = StudioCut(work)
        if args.preview:
            times = (
                0,
                1.05,
                2.70,
                3.57,
                4.81,
                5.77,
                6.94,
                8.72,
                10.49,
                11.38,
                12.47,
                13.66,
                15.12,
                17.8,
                21.4,
            )
            tiles = [
                cv2.resize(film.frame(t), (216, 384), interpolation=cv2.INTER_AREA)
                for t in times
            ]
            cv2.imwrite(
                str(args.preview),
                np.vstack([np.hstack(tiles[i : i + 5]) for i in (0, 5, 10)]),
            )
            return
        soundtrack(
            work / "mix.wav",
            ROOT / "cinematic_voiceover.wav",
            VOICE,
            bpm=112.5,
            whooshes=(SHOW, CARBON, DETAIL, STUDIO, END),
            impacts=(0, SHOW, GRAPHIC, END),
            clicks=(),
            taps=(BUTTONS, *TAPS),
            duck_window=None,
        )
        export_film(film, work, work / "custombuilds_studio_cut_ar.mp4")


if __name__ == "__main__":
    main()
