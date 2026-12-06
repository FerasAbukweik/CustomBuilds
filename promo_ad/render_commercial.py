"""Render the vertical CustomBuilds commercial."""

import argparse
import json
import subprocess
import wave
from pathlib import Path
from tempfile import TemporaryDirectory

import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

from press_shots import PressShot
from product_film import PUBLIC, image_asset, ROOT, backdrop, get_looks, place
from render_ad import ffmpeg

W, H, FPS, LENGTH = 1080, 1920, 60, 21.5
FRAME_COUNT = round(LENGTH * FPS)
SIZE = W, H
GOLD = (246, 202, 66, 255)
WHITE = (249, 248, 245, 255)
GRAPHITE = (38, 43, 54, 255)
ARABIC = "/usr/share/fonts/truetype/noto/NotoSansArabic-Bold.ttf"
LATIN = "/usr/share/fonts/truetype/ubuntu/Ubuntu-B.ttf"
CUSTOM_START, PERFORMANCE_START, STUDIO_START, END_START = 2.65, 7.6, 11.4, 16.6
PATTERN_CHANGE = 3.0
BUTTON_CHANGE = 3.93
FACE_CLICK = 612 / FPS
TRIGGER_CUT = 10.56
TRIGGER_CLICK = 651 / FPS
SITE = "custom-builds.com"
# The first voiced syllable of each selection in the aligned studio passage.
STUDIO_SELECTIONS = (
    ("stock", STUDIO_START),
    ("black", 705 / FPS),
    ("mw4", 774 / FPS),
    ("buttons", 849 / FPS),
)
NARRATION_CAPTIONS = (
    (0.10, 1.85, "ليش كنترولرك زي الكل؟"),
    (2.76, 4.36, "غيّر القشرة ولون الأزرار."),
    (5.10, 6.67, "كل تفصيلة عَ ذوقك."),
    (7.87, 8.55, "ماوس كليك؟"),
    (9.02, 9.93, "اسمع هالتكّة."),
    (705 / FPS, 12.35, "اختار."),
    (774 / FPS, 13.49, "عدّل."),
    (849 / FPS, 14.69, "صمّم."),
    (14.79, 16.36, "وشوف كل تغيير قدّامك."),
    (16.72, 18.52, "كنترولرك. عَ ذوقك."),
    (19.05, 21.23, "ابدأ التصميم مع كستم بيلدز."),
)


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def crop(frame, center, pitch, size=SIZE):
    """Make a fixed-aspect crop, with pitch measured in source pixels."""
    x, y = center
    width, height = size
    scale = width / pitch
    matrix = np.float32(
        [[scale, 0, width / 2 - x * scale], [0, scale, height / 2 - y * scale]]
    )
    return cv2.warpAffine(
        frame, matrix, size, flags=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REPLICATE
    )


def shade(frame, background=None):
    y = np.arange(H, dtype=np.float32)
    if background is not None:
        fade = np.maximum(1 - smooth((y - 400) / 275), smooth((y - 1130) / 390))
        alpha = np.ascontiguousarray(np.broadcast_to(fade[:, None], frame.shape[:2]))
        return cv2.blendLinear(frame, background, 1 - alpha, alpha)
    shadow = np.maximum(1 - smooth((y - 400) / 275), smooth((y - 1130) / 390) * 0.94)
    return cv2.multiply(
        frame,
        np.broadcast_to((1 - shadow * 0.91)[:, None, None], frame.shape),
        dtype=cv2.CV_8U,
    )


def graphics(lines, *, end=False, studio=False, logo=None, light=False):
    """Shape Arabic with RAQM and pre-render static text at the export resolution."""
    card = Image.new("RGBA", SIZE)
    draw = ImageDraw.Draw(card)
    ink = GRAPHITE if light else WHITE
    accent = (139, 96, 10, 255) if light else GOLD
    if end:
        card.alpha_composite(logo, ((W - logo.width) // 2, 316 - logo.height // 2))
        draw.rounded_rectangle((250, 1370, 830, 1492), 57, fill=GOLD)
        draw.text(
            (540, 1430),
            "ابدأ التصميم الآن",
            font=ImageFont.truetype(ARABIC, 58),
            direction="rtl",
            language="ar",
            anchor="mm",
            fill=GRAPHITE,
        )
        draw.text(
            (540, 1550), SITE, font=ImageFont.truetype(LATIN, 47), fill=ink, anchor="mm"
        )
    elif not studio:
        draw.rounded_rectangle((507, 278, 573, 285), 3, fill=GOLD)
    font = ImageFont.truetype(ARABIC, 94 if end else 86)
    y = 450 if end else 233 if studio else 392
    for index, line in enumerate(lines):
        draw.text(
            (540, y + index * 120),
            line,
            font=font,
            fill=accent if index == 1 else ink,
            direction="rtl",
            language="ar",
            anchor="mm",
        )
    return cv2.cvtColor(np.array(card.convert("RGBa")), cv2.COLOR_RGBA2BGRA)


def caption_sprite(text, font, *, light=False):
    canvas = Image.new("RGBA", (W, 126))
    draw = ImageDraw.Draw(canvas)
    draw.text(
        (W // 2, 63),
        text,
        font=font,
        fill=GRAPHITE if light else WHITE,
        stroke_width=2,
        stroke_fill=(248, 247, 249, 215) if light else (21, 22, 25, 215),
        anchor="mm",
        direction="rtl",
        language="ar",
    )
    trimmed = canvas.crop(canvas.getbbox())
    return cv2.cvtColor(np.array(trimmed.convert("RGBa")), cv2.COLOR_RGBA2BGRA)


def device_shell(size, radius, rim):
    shell = Image.new("RGBA", size)
    draw = ImageDraw.Draw(shell)
    width, height = size
    draw.rounded_rectangle(
        (0, 0, width - 1, height - 1), radius=radius, fill=(130, 132, 137, 255)
    )
    draw.rounded_rectangle(
        (rim, rim, width - rim - 1, height - rim - 1),
        radius=radius - rim + 1,
        fill=(22, 24, 28, 255),
    )
    return shell


def phone_screen(page, tap=None):
    """Fit the full responsive page into a neutral phone shell."""
    shell = device_shell((864, 1514), radius=65, rim=4)
    screen = Image.fromarray(
        cv2.cvtColor(
            cv2.resize(page, (828, 1472), interpolation=cv2.INTER_AREA),
            cv2.COLOR_BGR2RGB,
        )
    )
    mask = Image.new("L", screen.size)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, 827, 1471), radius=47, fill=255)
    shell.paste(screen, (18, 21), mask)
    if tap:
        x, y, progress = tap
        scale = 828 / 1080
        x, y = 18 + x * scale, 21 + y * scale
        ring = Image.new("RGBA", shell.size)
        radius = 30 + 32 * progress
        ImageDraw.Draw(ring).ellipse(
            (x - radius, y - radius, x + radius, y + radius),
            width=5,
            outline=GOLD[:3] + (round(238 * (1 - progress)),),
        )
        shell = Image.alpha_composite(shell, ring)
    return cv2.cvtColor(np.array(shell.convert("RGBa")), cv2.COLOR_RGBA2BGRA)


class Commercial:
    def __init__(
        self,
        work,
        captions=False,
        *,
        backgrounds=None,
        yellow_d_pad=False,
        shadow_grey_buttons=False,
        studio_first=False,
        studio_shell=None,
        designs=False,
        macro_light=False,
    ):
        font = ImageFont.truetype(ARABIC, 59)
        light = backgrounds is not None
        self.captions = (
            [
                (
                    a,
                    b,
                    caption_sprite(
                        text,
                        font,
                        light=light
                        and (macro_light or not PERFORMANCE_START <= a < STUDIO_START),
                    ),
                )
                for a, b, text in NARRATION_CAPTIONS
            ]
            if captions
            else []
        )
        options = ["--commercial"]
        if shadow_grey_buttons:
            options.append("--shadow-grey-buttons")
        elif yellow_d_pad:
            options.append("--yellow-d-pad")
        if designs:
            options.append("--designs")
        self.looks = get_looks(*options)
        self.outro_look = "yotei" if designs else "yellowButtons"
        self.both_button_groups = yellow_d_pad or shadow_grey_buttons
        self.studio_first = studio_first
        self.macro_background = None
        if backgrounds is None:
            self.stage = backdrop((9, 10, 14), (57, 59, 65), 0.42, SIZE)
            self.hero = backdrop((10, 10, 13), (85, 72, 49), 0.56, SIZE)
            self.phone_stage = backdrop((12, 14, 20), (54, 53, 49), 0.58, SIZE)
        else:
            self.stage, self.macro_background = backgrounds
            self.hero = self.phone_stage = self.stage
        yy, xx = np.ogrid[-1:1:176j, -1:1:1016j]
        self.shadow = np.zeros((176, 1016, 4), np.uint8)
        self.shadow[:, :, 3] = np.rint(122 * np.exp(-3.4 * xx**2 - 7.5 * yy**2))
        yy, xx = np.ogrid[-1:1:714j, -1:1:1016j]
        self.softbox = (
            0.87
            + 0.26 * np.exp(-(((xx + 0.42) / 0.86) ** 2) - ((yy + 0.66) / 0.9) ** 2)
        ).astype(np.float32)
        for sprite in self.looks.values():
            alpha = sprite[:, :, 3]
            edge = alpha.astype(np.float32) - cv2.erode(
                alpha, np.ones((7, 7), np.uint8)
            )
            rim = edge * (
                0.03
                + 0.10 * np.exp(-(((xx - 0.85) / 0.5) ** 2) - ((yy + 0.4) / 0.9) ** 2)
            )
            sprite[:, :, :3] = np.minimum(
                sprite[:, :, :3] * self.softbox[:, :, None]
                + rim[:, :, None] * [0.52, 0.82, 1.0],
                alpha[:, :, None],
            )
        self.reflection_fade = (
            np.linspace(0.17, 0, 194, dtype=np.float32)[:, None, None] ** 1.1
        )
        self.buttons = PressShot(PUBLIC / "assets/dualsense-ps5.mp4", trigger=False)
        self.triggers = PressShot(PUBLIC / "assets/dualsense-ps5.mp4", trigger=True)
        self.studio = {}
        capture = ROOT / "raw_clips/vertical"
        if designs:
            capture /= "designs"
        tap_positions = json.loads((capture / "studio-taps.json").read_text())
        if shadow_grey_buttons and not designs:
            tap_positions.update(
                json.loads((capture / "shadow-grey/studio-taps.json").read_text())
            )
        if studio_shell:
            folder, slug = studio_shell
            shell_capture = capture / folder
            tap_positions["black"] = json.loads(
                (shell_capture / "studio-taps.json").read_text()
            )[slug]
        for name, _ in STUDIO_SELECTIONS:
            directory = (
                capture / "shadow-grey"
                if shadow_grey_buttons and not designs and name == "buttons"
                else capture
            )
            shot = directory / f"studio-{name}.png"
            if studio_shell and name == "black":
                shot = shell_capture / f"studio-{slug}.png"
            page = cv2.imread(str(shot))
            if page is None or page.shape[:2] != (H, W):
                raise ValueError(
                    "Record the real studio selections with record_scenes.py --commercial."
                )
            tap = tap_positions.get(name)
            self.studio[name] = (
                phone_screen(page),
                (
                    []
                    if not tap
                    else [phone_screen(page, (*tap, i / 17)) for i in range(17)]
                ),
            )
        y, x = np.mgrid[:714, :1016].astype(np.float32)
        self.sweep_coordinates = x + 0.22 * y
        wordmark = image_asset("assets/custombuilds-wordmark.svg")
        if not light:
            dark_wordmark = work / "custombuilds-wordmark-dark.svg"
            dark_wordmark.write_text(
                wordmark.read_text()
                .replace("#262b36", "#f3f1ed")
                .replace("#ee7023", "#f09861")
            )
            wordmark = dark_wordmark
        logo_path = work / "logo.png"
        ffmpeg("-i", wordmark, "-frames:v", 1, logo_path)
        with Image.open(logo_path) as logo:
            logo = logo.crop(logo.getbbox())
            logo.thumbnail((498, 98), Image.Resampling.LANCZOS)
            self.title = {
                "hook": graphics(("ليش كنترولرك", "زي الكل؟"), light=light),
                "custom": graphics(("كل تفصيلة", "على ذوقك"), light=light),
                "click": graphics(("مش بس شكل...", "أداء كمان"), light=macro_light),
                "studio": graphics(("اختار. عدّل. صمّم.",), studio=True, light=light),
                "end": graphics(
                    ("كنترولرك.", "على ذوقك."), end=True, logo=logo, light=light
                ),
            }
        # Pre-crop text overlays to keep compositing cost outside empty frame regions.
        for key, image in self.title.items():
            x, y, w, h = cv2.boundingRect(image[:, :, 3])
            self.title[key] = (
                (x + w / 2, y + h / 2),
                image[y : y + h, x : x + w].copy(),
            )

    def packshot(self, background, sprite, y, width, t, angle=0, reflection=False):
        frame = background.copy()
        x = 540 + 15 * np.sin(t * 1.7)
        y = y + 10 * np.sin(t * 2.2)
        shadow_y = y + width * 0.357 + 20
        if reflection:
            mirror = cv2.GaussianBlur(sprite[520:714][::-1], (13, 13), 0)
            mirror = np.rint(mirror * self.reflection_fade).astype(np.uint8)
            place(
                frame, mirror, (x, shadow_y - 14), width, anchor=(508, 0), angle=-angle
            )
        place(frame, self.shadow, (x + 18, shadow_y), width * 0.9, anchor=(508, 88))
        place(frame, sprite, (x, y), width, angle=angle)
        return frame

    def reveal(self, old, new, progress, glint=0):
        if progress <= 0:
            return self.looks[old]
        if progress >= 1:
            return self.looks[new]
        edge = -76 + 1330 * smooth(progress)
        relative = edge - self.sweep_coordinates
        mask = smooth(relative / 28 + 0.5).astype(np.float32)
        sprite = cv2.blendLinear(self.looks[new], self.looks[old], mask, 1 - mask)
        if glint:
            beam = (
                glint * np.exp(-0.5 * (relative / 26) ** 2) * sprite[:, :, 3] / 255
            ).astype(np.uint8)
            sprite[:, :, :3] = cv2.add(
                sprite[:, :, :3], cv2.merge((beam // 2, beam, beam))
            )
        return sprite

    def frame(self, t):
        if self.studio_first:
            index = round(t * FPS)
            studio_end = round((PERFORMANCE_START + END_START - STUDIO_START) * FPS)
            if round(PERFORMANCE_START * FPS) <= index < studio_end:
                t = (index + round((STUDIO_START - PERFORMANCE_START) * FPS)) / FPS
            elif studio_end <= index < round(END_START * FPS):
                t = (index - round((END_START - STUDIO_START) * FPS)) / FPS
        if t < CUSTOM_START:
            width = 916 + 87 * smooth(t / 2.56)
            frame = self.packshot(
                self.stage,
                self.looks["stock"],
                966,
                width,
                t,
                4.0 - 5.6 * smooth(t / 1.18),
                reflection=True,
            )
            key = "hook"
        elif t < PERFORMANCE_START:
            step = t - CUSTOM_START
            if t < BUTTON_CHANGE:
                sprite = self.reveal(
                    "stock", "graphic", (t - PATTERN_CHANGE) / 0.63, glint=37
                )
            else:
                progress = (t - BUTTON_CHANGE) / 0.46
                if self.both_button_groups:
                    # Change both button groups together on the same shell.
                    weight = float(smooth(progress))
                    sprite = cv2.addWeighted(
                        self.looks["graphic"],
                        1 - weight,
                        self.looks["yellowButtons"],
                        weight,
                        0,
                    )
                else:
                    sprite = self.reveal("graphic", "yellowButtons", progress)
            frame = self.packshot(
                self.stage,
                sprite,
                969,
                977 + 25 * np.sin(step * 0.84),
                t,
                1.7 * np.sin(step * 1.4),
            )
            key = "custom"
        elif t < STUDIO_START:
            if t < TRIGGER_CUT:
                start, shot, target, click = (
                    PERFORMANCE_START,
                    self.buttons,
                    (1190, 486),
                    FACE_CLICK,
                )
            else:
                start, shot, target, click = (
                    TRIGGER_CUT,
                    self.triggers,
                    (848, 510),
                    TRIGGER_CLICK,
                )
            macro = shot.frame(t, click, tactile=True)
            frame = shade(
                crop(macro, target, 635 - 43 * smooth((t - start) / 1.25)),
                self.macro_background,
            )
            key = "click"
        elif t < END_START:
            look, selected_at = next(
                (name, start)
                for name, start in reversed(STUDIO_SELECTIONS)
                if t >= start
            )
            screen, taps = self.studio[look]
            index = round((t - selected_at) * FPS)
            if taps and index < len(taps):
                screen = taps[index]
            frame = self.phone_stage.copy()
            elapsed = t - STUDIO_START
            caption_space = 102 if self.captions else 0
            place(
                frame,
                screen,
                (
                    540 + 9 * np.sin(elapsed),
                    1030 - caption_space // 2 + 11 * smooth(elapsed / 2.8),
                ),
                796 - caption_space + 55 * smooth(elapsed / 2.8),
                anchor=(432, 757),
                angle=-1.7 + 2.2 * smooth(elapsed / 2.8),
            )
            key = "studio"
        else:
            frame = self.packshot(
                self.hero,
                self.looks[self.outro_look],
                1003,
                956 + 51 * smooth((t - END_START) / 2),
                t,
                -2.2 + 2.2 * smooth((t - END_START) / 2.5),
                reflection=True,
            )
            key = "end"
        xy, overlay = self.title[key]
        place(
            frame,
            overlay,
            xy,
            overlay.shape[1],
            anchor=(overlay.shape[1] / 2, overlay.shape[0] / 2),
        )
        for start, end, caption in self.captions:
            if start <= t < end:
                y = 1715 if key in ("studio", "end") else 1535
                h, w = caption.shape[:2]
                place(frame, caption, (540, y), w, anchor=(w / 2, h / 2))
                break
        return frame


def soundtrack(
    path,
    voice_path,
    phrases,
    *,
    bpm=104,
    whooshes=(3.27, 4.35, PERFORMANCE_START, STUDIO_START, END_START),
    impacts=(3.62, END_START),
    clicks=(FACE_CLICK, TRIGGER_CLICK),
    taps=(),
    duck_window=(FACE_CLICK - 0.11, STUDIO_START),
):
    """Compose the music bed and place dry foley at the actual press frames."""
    sr = 48000
    bed = np.zeros((round(LENGTH * sr), 2), dtype=np.float64)
    rng = np.random.default_rng(21)

    def time(seconds):
        return np.arange(round(seconds * sr)) / sr

    def add(start, signal, pan=0):
        i = round(start * sr)
        n = max(0, min(len(signal), len(bed) - i))
        bed[i : i + n] += signal[:n, None] * np.array([1 - pan, 1 + pan])

    def noise(t):
        return rng.standard_normal(len(t))

    def bright(t):
        return np.diff(noise(t), prepend=0) * 0.7

    beat_length = 60 / bpm
    for beat in range(int(np.ceil(LENGTH / beat_length))):
        mark = beat * beat_length
        t = time(0.32)
        kick_phase = 2 * np.pi * (47 * t + 52 * (1 - np.exp(-t * 45)) / 45)
        add(
            mark, 0.48 * np.sin(kick_phase) * np.exp(-t * 17) * np.minimum(t / 0.002, 1)
        )
        if beat % 2:
            t = time(0.22)
            clap = bright(t) * np.exp(-t * 23) + 0.22 * np.sin(
                2 * np.pi * 180 * t
            ) * np.exp(-t * 41)
            add(mark, 0.105 * clap * np.minimum(t / 0.003, 1), -0.13)
        for offbeat, level in ((0.25, 0.026), (0.5, 0.066), (0.75, 0.039)):
            t = time(0.09)
            add(
                mark + offbeat * beat_length,
                level * bright(t) * np.exp(-t * 50) * np.minimum(t / 0.002, 1),
                0.25,
            )
        t = time(0.45)
        root = (55, 49, 65.406, 43.654)[(beat // 4) % 4]
        pulse = np.sin(2 * np.pi * root * t) + 0.24 * np.sin(4 * np.pi * root * t)
        duck = (1 - np.exp(-t * 16)) * np.exp(-t * 2.5)
        add(mark, 0.21 * pulse * duck)
        for index, ratio in enumerate((4, 4.757, 5.993)):
            t = time(0.15)
            add(
                mark + 0.5 * beat_length,
                0.024
                * np.sin(2 * np.pi * root * ratio * t)
                * np.exp(-t * 18)
                * np.minimum(t / 0.006, 1),
                0.35 * (index - 1),
            )
    for mark in whooshes:
        t = time(0.30)
        air = np.convolve(noise(t), np.ones(11) / 11, mode="same")
        add(mark - 0.2, 0.17 * air * np.sin(np.pi * t / 0.3) ** 2, 0.20)
    t = time(0.23)
    for mark in impacts:
        add(
            mark,
            0.24
            * np.sin(2 * np.pi * (71 * t + 0.58 * (1 - np.exp(-28 * t))))
            * np.exp(-18 * t)
            * np.minimum(t / 0.004, 1),
        )
    source = ffmpeg(
        "-i",
        voice_path,
        "-af",
        "highpass=f=65",
        "-ar",
        sr,
        "-ac",
        2,
        "-f",
        "f32le",
        "-",
        capture=True,
    )
    voice = np.frombuffer(source, dtype="<f4").reshape(-1, 2)
    narration = np.zeros_like(bed)
    # Keep the natural delivery and space out the customization beats.
    for start, end, destination in phrases:
        clip = voice[round(start * sr) : round(end * sr)].copy()
        ramp = round(0.018 * sr)
        clip[:ramp] *= np.linspace(0, 1, ramp)[:, None]
        clip[-ramp:] *= np.linspace(1, 0, ramp)[:, None]
        offset = round(destination * sr)
        narration[offset : offset + len(clip)] += clip
    bed *= 0.19
    if duck_window:
        bed[round(duck_window[0] * sr) : round(duck_window[1] * sr)] *= 0.35
    for mark in taps:
        t = time(0.10)
        onset = np.minimum(t / 0.0009, 1)
        tick = 0.22 * bright(t) * np.exp(-t * 640) + 0.14 * np.sin(
            2 * np.pi * 1430 * t
        ) * np.exp(-t * 180)
        add(mark, tick * onset, -0.08)
    for i, mark in enumerate(clicks):
        t = time(0.08)
        click = 0.43 * bright(t) * np.exp(-t * 360)
        click += 0.32 * np.sin(2 * np.pi * (2350 - 480 * i) * t) * np.exp(-t * 320)
        click += 0.18 * np.sin(2 * np.pi * (530 - 130 * i) * t) * np.exp(-t * 186)
        pan = -0.18 + 0.36 * i
        add(mark, 0.68 * click * np.minimum(t / 0.00045, 1), pan)
        add(mark + 0.10, 0.19 * click * np.minimum(t / 0.0008, 1), pan)
    t = time(0.8)
    bed[-len(t) :] *= (1 - t / 0.8)[:, None]
    pcm = np.rint(np.tanh(bed + 0.86 * narration) * 30200).astype("<i2")
    with wave.open(str(path), "wb") as wav:
        wav.setparams((2, 2, sr, 0, "NONE", ""))
        wav.writeframes(pcm.tobytes())


def export_film(film, work, out, *, copy_audio_from=None):
    audio_args = (
        ["-c:a", "copy"]
        if copy_audio_from is not None
        else [
            "-af",
            "loudnorm=I=-14:TP=-2:LRA=7,aresample=48000",
            "-c:a",
            "aac",
            "-b:a",
            "192k",
        ]
    )
    cmd = [
        "ffmpeg",
        "-nostdin",
        "-hide_banner",
        "-loglevel",
        "error",
        "-f",
        "rawvideo",
        "-pixel_format",
        "bgr24",
        "-video_size",
        f"{W}x{H}",
        "-framerate",
        str(FPS),
        "-i",
        "-",
        "-i",
        str(copy_audio_from or work / "mix.wav"),
        "-map",
        "0:v:0",
        "-map",
        "1:a:0",
        "-vf",
        "scale=out_color_matrix=bt709,format=yuv420p,setsar=1",
        "-c:v",
        "libx264",
        "-threads",
        "6",
        "-preset",
        "slow",
        "-crf",
        "17",
        "-colorspace",
        "bt709",
        "-color_primaries",
        "bt709",
        "-color_trc",
        "bt709",
        *audio_args,
        "-t",
        str(LENGTH),
        "-movflags",
        "+faststart",
        "-metadata",
        "title=CustomBuilds",
        str(out),
    ]
    with subprocess.Popen(cmd, stdin=subprocess.PIPE) as encoder:
        try:
            for i in range(FRAME_COUNT):
                encoder.stdin.write(memoryview(film.frame(i / FPS)))
        finally:
            encoder.stdin.close()
        if encoder.wait():
            raise RuntimeError("Commercial encode failed")
    report = json.loads(
        subprocess.check_output(
            [
                "ffprobe",
                "-v",
                "error",
                "-show_streams",
                "-show_format",
                "-of",
                "json",
                out,
            ]
        )
    )
    video, audio = report["streams"]
    if (
        video["width"],
        video["height"],
        video["avg_frame_rate"],
        int(video["nb_frames"]),
        video["codec_name"],
        audio["codec_name"],
        audio["channels"],
    ) != (W, H, "60/1", FRAME_COUNT, "h264", "aac", 2):
        raise ValueError("Unexpected MP4 stream format")
    if abs(float(report["format"]["duration"]) - LENGTH) > 0.03:
        raise ValueError("Unexpected MP4 duration")
    ffmpeg("-xerror", "-i", out, "-f", "null", "-")
    dest = ROOT / out.name
    out.replace(dest)
    print(dest)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument(
        "--preview", type=Path, help="Write a 12-frame contact sheet for review"
    )
    mode.add_argument(
        "--cinematic-voiceover",
        action="store_true",
        help="Render with the aligned second recording",
    )
    args = parser.parse_args()
    cv2.setNumThreads(4)
    with TemporaryDirectory(dir=ROOT) as temp:
        work = Path(temp)
        film = Commercial(work, captions=args.cinematic_voiceover or bool(args.preview))
        if args.preview:
            stamps = (
                0.15,
                2.3,
                3.4,
                3.82,
                5.25,
                FACE_CLICK,
                TRIGGER_CLICK,
                11.55,
                12.1,
                13.1,
                14.3,
                19,
            )
            tiles = [
                cv2.resize(film.frame(t), (240, 426), interpolation=cv2.INTER_AREA)
                for t in stamps
            ]
            cv2.imwrite(
                str(args.preview),
                np.vstack([np.hstack(tiles[i : i + 6]) for i in (0, 6)]),
            )
            return
        if args.cinematic_voiceover:
            voice_path = ROOT / "cinematic_voiceover.wav"
            phrases = (
                (0, 1.91, 0),
                (2.16, 3.88, 2.70),
                (4.12, 5.80, 5.05),
                (6.08, 6.83, 7.82),
                (7.10, 8.07, 8.98),
                (8.55, 9.22, 11.68),
                (9.45, 10.12, 12.84),
                (10.19, 10.81, 14.08),
                (10.87, 12.53, 14.76),
                (12.89, 14.75, 16.66),
                (14.96, 17.23, 19.02),
            )
            out = work / "custombuilds_commercial_arabic_subtitles.mp4"
        else:
            voice_path = ROOT / "commercial_voiceover.wav"
            phrases = (
                (0, 2.3, 0),
                (2.65, 6.38, 2.75),
                (6.82, 7.72, 7.82),
                (8.20, 9.18, 8.98),
                (10.04, 12.74, 11.68),
                (13.42, 15.32, 16.66),
                (15.60, 17.75, 19.02),
            )
            out = work / "custombuilds_commercial_cinematic.mp4"
        soundtrack(work / "mix.wav", voice_path, phrases)
        export_film(film, work, out)


if __name__ == "__main__":
    main()
