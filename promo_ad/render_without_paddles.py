"""Refresh product packshots using controller shells without rear paddles."""

import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory

import cv2

from render_commercial import Commercial, END_START, FPS, H, ROOT, W, ffmpeg
from render_dual_outro import render_tail
from render_reference_theme import wash

SOURCE = ROOT / "custombuilds_commercial_customizer_original_designs.mp4"
OUTPUT = ROOT / "custombuilds_commercial_trigger_restored.mp4"
OPENING_END = 7.6


def render_range(film, destination, start, end):
    cmd = [
        "ffmpeg",
        "-v",
        "error",
        "-f",
        "rawvideo",
        "-pix_fmt",
        "bgr24",
        "-video_size",
        f"{W}x{H}",
        "-framerate",
        str(FPS),
        "-i",
        "-",
        "-vf",
        "scale=out_color_matrix=bt709,format=yuv420p,setsar=1",
        "-c:v",
        "libx264",
        "-preset",
        "fast",
        "-crf",
        "16",
        "-threads",
        "6",
        "-colorspace",
        "bt709",
        "-color_primaries",
        "bt709",
        "-color_trc",
        "bt709",
        str(destination),
    ]
    with subprocess.Popen(cmd, stdin=subprocess.PIPE) as encoder:
        for frame in range(round(start * FPS), round(end * FPS)):
            encoder.stdin.write(memoryview(film.frame(frame / FPS)))
        encoder.stdin.close()
        if encoder.wait():
            raise RuntimeError("Product shot encode failed")


def main():
    cv2.setNumThreads(3)
    with TemporaryDirectory(dir=ROOT) as directory:
        folder = Path(directory)
        film = Commercial(
            folder,
            captions=True,
            backgrounds=(wash(), wash(True)),
            shadow_grey_buttons=True,
            studio_first=True,
            designs=True,
        )
        render_range(film, folder / "opening.mp4", 0, OPENING_END)
        render_tail(folder)
        ffmpeg(
            "-ss",
            OPENING_END,
            "-i",
            SOURCE,
            "-an",
            "-frames:v",
            round((END_START - OPENING_END) * FPS),
            "-c:v",
            "copy",
            folder / "middle.mp4",
        )
        playlist = folder / "parts.ffconcat"
        playlist.write_text(
            "ffconcat version 1.0\nfile opening.mp4\nfile middle.mp4\nfile tail.mp4\n"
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
