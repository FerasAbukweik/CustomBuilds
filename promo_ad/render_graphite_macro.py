"""Render the two mouse-click inserts and splice them into the approved edit."""

from pathlib import Path
from tempfile import TemporaryDirectory
import wave

import cv2
import numpy as np
from PIL import ImageFont

from press_shots import PressShot
from product_film import PUBLIC, place
from render_commercial import (
    ARABIC,
    END_START,
    FACE_CLICK,
    FPS,
    H,
    LENGTH,
    NARRATION_CAPTIONS,
    PERFORMANCE_START,
    ROOT,
    STUDIO_START,
    TRIGGER_CLICK,
    TRIGGER_CUT,
    W,
    caption_sprite,
    ffmpeg,
    device_shell,
    graphics,
    smooth,
)
from render_reference_theme import card, paste, rgba, wash
from render_without_paddles import render_range

SOURCE = ROOT / "custombuilds_commercial_bf6_phantom.mp4"
OUTPUT = ROOT / "custombuilds_mouse_click_framed.mp4"
MACRO_START = round((PERFORMANCE_START + END_START - STUDIO_START) * FPS) / FPS
EXTRA_TIME = 27 / FPS
REAR_CUT = TRIGGER_CUT + 6 / FPS
REAR_CLICK = TRIGGER_CLICK + EXTRA_TIME
WINDOW = (980, 822)


def press_depth(t, click):
    elapsed = (t - click) * FPS
    return float(smooth(min(1 + elapsed / 4, 1 - elapsed / 6)))


class MouseClickScene:
    def __init__(self, *, framed=False):
        product = PUBLIC / "assets/dualsense-ps5.mp4"
        self.face = PressShot(product, trigger=False)
        self.trigger = PressShot(product, trigger=True)
        self.stage = wash()
        if framed:
            w, h = WINDOW
            inset = 16
            shell = rgba(device_shell((w + 2 * inset, h + 2 * inset), radius=56, rim=3))
        y, x = np.ogrid[:H, :W]
        radius = ((x / W - 0.51) / 0.68) ** 2 + ((y / H - 0.51) / 0.74) ** 2
        # Retain the adjacent scenes' lilac and warm highlights under a silver falloff.
        edge = (1 - np.exp(-1.36 * radius)).astype(np.float32)
        self.stage = np.uint8(self.stage * (0.98 - 0.185 * edge[:, :, None]))
        if framed:
            paste(self.stage, shell, (W - w) // 2 - inset, 620 - inset)
        title = graphics(("مش بس شكل...", "أداء كمان"), light=True)
        tx, ty, tw, th = cv2.boundingRect(title[:, :, 3])
        place(
            self.stage, title[ty : ty + th, tx : tx + tw], (tx, ty), tw, anchor=(0, 0)
        )
        font = ImageFont.truetype(ARABIC, 59)
        self.captions = [
            (a, b, caption_sprite(text, font, light=True))
            for a, b, text in NARRATION_CAPTIONS
            if PERFORMANCE_START <= a < STUDIO_START
        ]
        values = np.arange(256) / 255.0
        # Recover the dark rim and shoulder detail from the original product film.
        self.detail_lut = np.uint8(
            np.rint(
                (values + 0.08 * np.sin(np.pi * values**0.53) * (1 - values) ** 2) * 255
            )
        )

    def frame(self, time):
        t = (round(time * FPS) - round((END_START - STUDIO_START) * FPS)) / FPS
        if t < REAR_CUT:
            age = t - PERFORMANCE_START
            # Start with the whole button cluster, then land just before the audible click.
            travel = smooth(age / (FACE_CLICK - PERFORMANCE_START - 0.24))
            photo = self.face.at_depth(press_depth(t, FACE_CLICK))
            width = 1190 * (750 / 1190) ** travel
            cx, cy = 1048 + 140 * travel, 513 - 34 * travel
        else:
            age = t - REAR_CUT
            travel = smooth(age / (REAR_CLICK - REAR_CUT - 0.16))
            photo = self.trigger.at_depth(press_depth(t, REAR_CLICK))
            width = 950 * (850 / 950) ** travel
            cx, cy = 821 - 20 * travel, 465 + 8 * travel

        w, h = WINDOW
        scale = w / width
        matrix = np.float32(
            [[scale, 0, w / 2 - cx * scale], [0, scale, h / 2 - cy * scale]]
        )
        detail = cv2.warpAffine(
            cv2.LUT(photo, self.detail_lut),
            matrix,
            WINDOW,
            flags=cv2.INTER_CUBIC,
            borderMode=cv2.BORDER_REPLICATE,
        )
        frame = self.stage.copy()
        card(frame, detail, (W - w) // 2, 620, radius=43)
        for start, end, caption in self.captions:
            if start <= t < end:
                h, w = caption.shape[:2]
                place(frame, caption, (W // 2, 1535), w, anchor=(w / 2, h / 2))
                break
        return frame


def retime_audio(destination):
    rate = 48000
    audio = ffmpeg(
        "-i", SOURCE, "-vn", "-ar", rate, "-ac", 2, "-f", "f32le", "-", capture=True
    )
    samples = np.frombuffer(audio, dtype="<f4").reshape(-1, 2).copy()
    for cue in (FACE_CLICK, TRIGGER_CLICK):
        press = round((cue + END_START - STUDIO_START) * rate)
        echo = press + round(0.10 * rate)
        # Match the quieter repeat to the original click, then keep the room tone
        # silent in the gap before the music bed resumes.
        length = round(0.032 * rate)
        dry = samples[press : press + length]
        repeat = samples[echo : echo + length]
        match = slice(0, round(0.010 * rate))
        gain = np.sum(dry[match] * repeat[match], axis=0) / np.sum(
            dry[match] ** 2, axis=0
        )
        taper = 1 - smooth((np.arange(length) / rate - 0.021) / 0.011)
        repeat -= dry * gain * taper[:, None]
        time = np.arange(-round(0.004 * rate), round(0.012 * rate)) / rate
        floor = 1 - smooth((time + 0.004) / 0.003) * (
            1 - smooth((time - 0.009) / 0.003)
        )
        samples[echo - round(0.004 * rate) : echo + round(0.012 * rate)] *= floor[
            :, None
        ]

    # Extend the quiet lead-in to the rear click. The narration, both dry
    # clicks and the outro retain their original speed.
    start, end = (round(second * rate) for second in (15.81, 16.025))
    stretch = np.linspace(start, end - 1, end - start + round(EXTRA_TIME * rate))
    ambience = np.column_stack(
        [
            np.interp(stretch, np.arange(start, end), channel)
            for channel in samples[start:end].T
        ]
    )
    samples = np.concatenate(
        (samples[:start], ambience, samples[end : round(LENGTH * rate)])
    )
    with wave.open(str(destination), "wb") as track:
        track.setparams((2, 2, rate, 0, "NONE", ""))
        track.writeframes(np.rint(samples.clip(-1, 1) * 32767).astype("<i2").tobytes())


def main():
    cv2.setNumThreads(3)
    with TemporaryDirectory(dir=ROOT) as directory:
        work = Path(directory)
        film = MouseClickScene(framed=True)
        render_range(film, work / "macro.mp4", MACRO_START, END_START + EXTRA_TIME)
        ffmpeg(
            "-i",
            SOURCE,
            "-an",
            "-frames:v",
            round(MACRO_START * FPS),
            "-c:v",
            "copy",
            work / "opening.mp4",
        )
        ffmpeg(
            "-ss", END_START, "-i", SOURCE, "-an", "-c:v", "copy", work / "ending.mp4"
        )
        playlist = work / "parts.ffconcat"
        playlist.write_text(
            "ffconcat version 1.0\nfile opening.mp4\nfile macro.mp4\nfile ending.mp4\n"
        )
        retime_audio(work / "audio.wav")
        ffmpeg(
            "-f",
            "concat",
            "-safe",
            0,
            "-i",
            playlist,
            "-i",
            work / "audio.wav",
            "-map",
            "0:v",
            "-map",
            "1:a",
            "-c:v",
            "copy",
            "-c:a",
            "aac",
            "-b:a",
            "256k",
            "-movflags",
            "+faststart",
            work / "ad.mp4",
        )
        (work / "ad.mp4").replace(OUTPUT)


if __name__ == "__main__":
    main()
