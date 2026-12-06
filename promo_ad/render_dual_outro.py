"""Replace only the final packshot of the approved vertical master."""

import json
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory

import cv2
import numpy as np
from PIL import Image, ImageFont

from render_commercial import (
    ARABIC,
    END_START,
    FPS,
    FRAME_COUNT,
    H,
    NARRATION_CAPTIONS,
    ROOT,
    W,
    caption_sprite,
    ffmpeg,
    graphics,
    place,
    smooth,
)
from render_reference_theme import wash
from product_film import get_looks, image_asset

SOURCE = ROOT / "custombuilds_commercial_final.mp4"
OUTPUT = ROOT / "custombuilds_commercial_dual_outro.mp4"


def xbox_controller():
    layers = json.loads(
        subprocess.check_output(["node", ROOT / "product_layers.mjs", "--xbox-outro"])
    )
    with Image.open(image_asset(layers[0]["src"])) as base:
        plate = base.convert("RGBA")
    for layer in layers[1:]:
        with Image.open(image_asset(layer["src"])) as part:
            overlay = part.convert("RGBA")
            if layer["key"].startswith("0:"):
                # Tone the printed ink to the Yotei palette, preserving the white
                # shell, highlights and the untouched hardware on later layers.
                pixels = np.array(overlay)
                hsv = cv2.cvtColor(pixels[:, :, :3], cv2.COLOR_RGB2HSV)
                weight = smooth((hsv[:, :, 1].astype(float) - 18) / 70)[:, :, None]
                value = hsv[:, :, 2:3].astype(float) / 255
                gold = np.array([215, 158, 70]) * value + 12
                graphite = np.array([64, 61, 62]) * value + 12
                ink = np.where((hsv[:, :, :1] < 38), gold, graphite)
                pixels[:, :, :3] = pixels[:, :, :3] * (1 - weight) + ink * weight
                overlay = Image.fromarray(pixels)
            plate.alpha_composite(overlay)
    return plate


def sprite(image):
    image = image.crop(image.getbbox())
    image.thumbnail((500, 400), Image.Resampling.LANCZOS)
    return cv2.cvtColor(np.array(image.convert("RGBa")), cv2.COLOR_RGBA2BGRA)


def render_tail(work):
    backdrop = wash()
    ffmpeg(
        "-i",
        image_asset("assets/custombuilds-wordmark.svg"),
        "-frames:v",
        1,
        work / "logo.png",
    )
    with Image.open(work / "logo.png") as logo:
        logo = logo.crop(logo.getbbox())
        logo.thumbnail((498, 98), Image.Resampling.LANCZOS)
        titles = graphics(("كنترولرك.", "على ذوقك."), end=True, logo=logo, light=True)
    xbox = sprite(xbox_controller())
    ps5 = get_looks("--designs")["yotei"]
    x, y, w, h = cv2.boundingRect(ps5[:, :, 3])
    ps5 = cv2.resize(
        ps5[y : y + h, x : x + w],
        (500, round(h * 500 / w)),
        interpolation=cv2.INTER_AREA,
    )
    controllers = (xbox, ps5)
    captions = [
        (a, b, caption_sprite(text, ImageFont.truetype(ARABIC, 59), light=True))
        for a, b, text in NARRATION_CAPTIONS
        if a >= END_START
    ]
    start = round(END_START * FPS)
    with subprocess.Popen(
        [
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
            str(work / "tail.mp4"),
        ],
        stdin=subprocess.PIPE,
    ) as encoder:
        for index in range(start, FRAME_COUNT):
            age = (index - start) / FPS
            t = index / FPS
            scale = 476 / 1007
            width = scale * (956 + 51 * smooth(age / 2))
            tilt = 9 + 2 * (1 - smooth(age / 2.5))
            frame = backdrop.copy()
            for side, controller in zip((-1, 1), controllers):
                x = 540 + side * 262 + scale * 15 * np.sin(t * 1.7)
                y = 1003 + scale * 10 * np.sin(t * 2.2)
                h, w = controller.shape[:2]
                place(
                    frame,
                    controller,
                    (x, y),
                    width,
                    anchor=(w / 2, h / 2),
                    angle=-side * tilt,
                )
            place(frame, titles, (W / 2, H / 2), W, anchor=(W / 2, H / 2))
            for a, b, caption in captions:
                if a <= index / FPS < b:
                    h, w = caption.shape[:2]
                    place(frame, caption, (540, 1715), w, anchor=(w / 2, h / 2))
            encoder.stdin.write(memoryview(frame))
        encoder.stdin.close()
        if encoder.wait():
            raise RuntimeError("End card encoding failed")


def main():
    cv2.setNumThreads(3)
    with TemporaryDirectory(dir=ROOT) as folder:
        work = Path(folder)
        render_tail(work)
        # The approved master has an IDR at this cut; retain the preceding video packets.
        ffmpeg(
            "-i",
            SOURCE,
            "-an",
            "-frames:v",
            round(END_START * FPS),
            "-c:v",
            "copy",
            work / "intro.mp4",
        )
        playlist = work / "cut.ffconcat"
        playlist.write_text("ffconcat version 1.0\nfile intro.mp4\nfile tail.mp4\n")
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
            work / "ad.mp4",
        )
        (work / "ad.mp4").replace(OUTPUT)


if __name__ == "__main__":
    main()
