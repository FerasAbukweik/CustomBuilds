"""Cut the homepage to a moving DualSense packshot, burn Arabic captions and mix the spot."""

from contextlib import contextmanager
import argparse
import json
import wave

import cv2
import numpy as np
from PIL import ImageFont
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory

from generate_voiceover import duration, timestamp
from product_film import ProductFilm, EditTiming, W, H

ROOT = Path(__file__).resolve().parent
FPS = 60


def ffmpeg(*args, capture=False):
    return subprocess.run(
        [
            "ffmpeg",
            "-nostdin",
            "-hide_banner",
            "-loglevel",
            "error",
            "-y",
            *map(str, args),
        ],
        cwd=ROOT,
        check=True,
        stdout=subprocess.PIPE if capture else None,
    ).stdout


def clean_frames(path):
    # Read the slate from the actual recording so browser startup/load time and
    # screencast buffering cannot shift the edit. Only the interval BETWEEN marks is used.
    samples = ffmpeg(
        "-i",
        path,
        "-vf",
        "fps=60,crop=8:8:8:8,scale=1:1,format=rgb24",
        "-f",
        "rawvideo",
        "pipe:1",
        capture=True,
    )
    marked = [
        r > 180 and g < 65 and b > 180
        for r, g, b in zip(samples[0::3], samples[1::3], samples[2::3])
    ]
    first = marked.index(True)
    start = marked.index(False, first)
    end = marked.index(True, start)
    if end - start < FPS:
        raise ValueError(f"Short take or invalid slate in {path}")
    return start, end


@contextmanager
def footage(path, start, frames, size):
    width, height = size
    filters = f"fps={FPS}"
    if height > width:
        # Match the storefront's light --color-canvas in FrontEnd/src/styles.css.
        filters += (
            f",scale={width}:-2:flags=lanczos,"
            f"pad={width}:{height}:(ow-iw)/2:(oh-ih)/2:color=0xe9e9e6"
        )
    proc = subprocess.Popen(
        [
            "ffmpeg",
            "-nostdin",
            "-v",
            "error",
            "-ss",
            str(start),
            "-threads",
            "4",
            "-i",
            str(path),
            "-vf",
            filters,
            "-an",
            "-frames:v",
            str(frames),
            "-pix_fmt",
            "bgr24",
            "-f",
            "rawvideo",
            "-",
        ],
        stdout=subprocess.PIPE,
    )

    def read():
        data = proc.stdout.read(width * height * 3)
        if len(data) != width * height * 3:
            raise RuntimeError(f"Source ended early: {path}")
        return np.frombuffer(data, np.uint8).reshape(height, width, 3)

    try:
        yield read
    finally:
        proc.stdout.close()
        if proc.wait() != 0:
            raise RuntimeError(f"Failed to decode {path}")


def style_captions(work, cues, subtitles, size):
    screen_width, screen_height = size
    vertical = screen_width < screen_height
    font_size = 104 if vertical else 92
    # The Arabic headline on the end card is itself the caption for "صمّم كنترولرك".
    # Keep the lead-in and brand audible and captioned without printing the CTA twice.
    blocks = subtitles.read_text().strip().split("\n\n")
    number, interval, sentence = blocks.pop().split("\n", 2)
    lead, brand = sentence.split("صمم كنترولرك")
    start, end = interval.split(" --> ")
    blocks.extend(
        (
            f"{number}\n{start} --> {timestamp(cues.outro)}\n{lead.strip()}",
            f"{int(number)+1}\n{timestamp(cues.cta_brand)} --> {end}\n{brand.strip()}",
        )
    )
    style = f"""[Script Info]
ScriptType: v4.00+
PlayResX: {screen_width}
PlayResY: {screen_height}
ScaledBorderAndShadow: yes
[V4+ Styles]
Format: Name, Fontname, Fontsize, PrimaryColour, SecondaryColour, OutlineColour, BackColour, Bold, Italic, Underline, StrikeOut, ScaleX, ScaleY, Spacing, Angle, BorderStyle, Outline, Shadow, Alignment, MarginL, MarginR, MarginV, Encoding
Style: Caption,Noto Sans Arabic,{font_size},&H00FFFFFF,&H00FFFFFF,&H00000000,&H00000000,-1,0,0,0,100,100,0,0,1,0,0,5,0,0,0,-1
[Events]
Format: Layer, Start, End, Style, Name, MarginL, MarginR, MarginV, Effect, Text"""
    lines = [style]
    font = ImageFont.truetype(
        "/usr/share/fonts/truetype/noto/NotoSansArabic-Bold.ttf", font_size
    )
    # libass sizes fonts to their line height. Measure shaped RTL text in the same units.
    scale = font_size / sum(font.getmetrics())
    for block in blocks:
        cue_number, interval, caption = block.split("\n", 2)
        start, end = (s.replace(",", ".")[:-1] for s in interval.split(" --> "))
        rows = [caption]

        def measure(row):
            return round(font.getlength(row, direction="rtl") * scale)

        if vertical and measure(caption) > screen_width - 238:
            words = caption.split()
            breaks = [i for i, word in enumerate(words) if i and word == "أو"] or range(
                1, len(words)
            )
            cut = min(
                breaks,
                key=lambda i: abs(
                    measure(" ".join(words[:i])) - measure(" ".join(words[i:]))
                ),
            )
            rows = [" ".join(words[:cut]), " ".join(words[cut:])]
        width = max(map(measure, rows)) + 56
        x = (screen_width - width) // 2
        top = 940
        if vertical:
            top = 1260 if caption.startswith("وكملها") else 1530
            if int(cue_number) <= 2:
                top = 1350
        height = (84 if vertical else 76) + 66 * (len(rows) - 1)
        path = (
            f"m 19 0 l {width-19} 0 b {width-8} 0 {width} 8 {width} 19 "
            f"l {width} {height-19} b {width} {height-8} {width-8} {height} {width-19} {height} "
            f"l 19 {height} b 8 {height} 0 {height-8} 0 {height-19} l 0 19 b 0 8 8 0 19 0"
        )
        event = f"{start},{end},Caption,,0,0,0,,"
        plate = rf"{{\an7\pos({x},{top})\p1\1c&H171615&\1a&H2A&}}"
        lines.append(f"Dialogue: 0,{event}{plate}{path}")
        for i, row in enumerate(rows):
            baseline = top + (37 if vertical else 33) + 66 * i
            lines.append(
                rf"Dialogue: 1,{event}{{\pos({screen_width//2},{baseline})}}{row}"
            )
    (work / "captions.ass").write_text("\n".join(lines) + "\n")


def picture(work, total_frames, cues, subtitles, size):
    cv2.setNumThreads(4)
    width, height = size
    home = ROOT / "raw_clips/home.webm"
    first, last = clean_frames(home)
    home_frames = round(cues.customize * FPS)
    if not 0 < home_frames <= last - first:
        raise ValueError("Homepage take is too short for the opener")
    film = ProductFilm(cues, size)
    style_captions(work, cues, subtitles, size)
    cmd = [
        "ffmpeg",
        "-nostdin",
        "-loglevel",
        "error",
        "-y",
        "-f",
        "rawvideo",
        "-pix_fmt",
        "bgr24",
        "-s",
        f"{width}x{height}",
        "-r",
        str(FPS),
        "-i",
        "-",
        "-an",
        "-vf",
        "scale=out_color_matrix=bt709,setsar=1,format=yuv420p,ass=captions.ass",
        "-c:v",
        "libx264",
        "-threads",
        "6",
        "-preset",
        "fast",
        "-crf",
        "18",
        "-colorspace",
        "bt709",
        "-color_primaries",
        "bt709",
        "-color_trc",
        "bt709",
        "-video_track_timescale",
        "60000",
        str(work / "picture.mp4"),
    ]
    with footage(home, first / FPS, home_frames, size) as homepage, subprocess.Popen(
        cmd, cwd=work, stdin=subprocess.PIPE
    ) as encode:
        try:
            for i in range(total_frames):
                if i < home_frames:
                    frame = homepage()
                else:
                    frame = film.frame(i / FPS)
                encode.stdin.write(memoryview(frame))
                if i % (FPS * 5) == 0:
                    print(f"Product edit: {i // FPS}s", flush=True)
        finally:
            encode.stdin.close()
        if encode.wait() != 0:
            raise RuntimeError("Could not encode product film")


def sound_design(length, dest, cues):
    """An original filtered air sweep and short, quiet mechanical switch clicks."""
    sr = 48000
    samples = np.zeros((round(length * sr), 2), np.float32)
    noise = np.random.default_rng(21)

    def add(start, signal, pan):
        offset = round(sr * start)
        samples[offset : offset + len(signal)] += (
            signal[:, None] * np.array([1 - pan, pan]) * 1.5
        )

    t = np.arange(round(0.72 * sr)) / sr
    air = np.convolve(noise.normal(size=len(t)), np.ones(20) / 20, mode="same")
    add(cues.rise - 0.10, air * np.sin(np.pi * t / 0.72) ** 2 * 0.11, 0.53)
    for index, moment in enumerate([cues.face_click, cues.trigger_click]):
        t = np.arange(round(0.07 * sr)) / sr
        grit = noise.normal(size=len(t))
        bright = np.diff(grit, prepend=0)
        click = (
            0.18 * bright * np.exp(-t * 1050)
            + 0.26 * np.sin(2 * np.pi * (2450 - 550 * index) * t) * np.exp(-t * 430)
            + 0.16 * np.sin(2 * np.pi * (825 - 125 * index) * t) * np.exp(-t * 175)
        )
        add(moment, click * np.minimum(1, t / 0.00045), 0.46 + 0.08 * index)
        add(moment + 0.084, click * 0.34, 0.46 + 0.08 * index)
    with wave.open(str(dest), "wb") as w:
        w.setparams((2, 2, sr, 0, "NONE", ""))
        w.writeframes((samples * 32767).astype("<i2").tobytes())


def music_bed(length, dest):
    # Original stereo cue. Soft A-minor ninth arpeggio, bass pulse and a sustained pad.
    beat = 60 / 98
    notes = [220, 329.628, 391.995, 493.883, 261.626, 329.628, 440, 391.995]
    half = beat / 2
    freq = "+".join(
        f"{hz}*eq(mod(floor(t/{half}),8),{i})" for i, hz in enumerate(notes)
    )
    phase = f"mod(t,{half})"
    env = f"(1-exp(-55*{phase}))*exp(-9*{phase})"
    pluck = f"0.18*{env}*sin(2*PI*({freq})*{phase})"
    bass = f"0.12*sin(2*PI*55*t)*(0.3+0.7*exp(-5*mod(t,{beat})))"
    left = f"{pluck}+{bass}+0.045*sin(2*PI*164.81*t)"
    right = f"{pluck}+{bass}+0.045*sin(2*PI*164.96*t)"
    ffmpeg(
        "-f",
        "lavfi",
        "-i",
        f"aevalsrc='{left}|{right}':s=48000:d={length}",
        "-af",
        f"lowpass=f=2300,afade=t=in:d=0.45,afade=t=out:st={length-1.2}:d=1.2",
        "-c:a",
        "pcm_s16le",
        dest,
    )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--vertical", action="store_true", help="Render the 9:16 phone edit"
    )
    source = parser.add_mutually_exclusive_group()
    source.add_argument(
        "--recorded",
        dest="recorded",
        action="store_true",
        help="Use the aligned recording",
    )
    source.add_argument(
        "--synthesized",
        dest="recorded",
        action="store_false",
        help="Use the generated narration",
    )
    parser.set_defaults(recorded=(ROOT / "recorded_voiceover.wav").is_file())
    args = parser.parse_args()
    size = (1080, 1920) if args.vertical else (W, H)
    voice = ROOT / ("recorded_voiceover.wav" if args.recorded else "voiceover.mp3")
    words = ROOT / ("recorded_words.json" if args.recorded else "words.json")
    subtitles = ROOT / ("recorded_subtitles.srt" if args.recorded else "subtitles.srt")
    spoken_frames = round(duration(voice) * FPS)
    total_frames = spoken_frames + FPS
    length = total_frames / FPS
    with TemporaryDirectory(dir=ROOT) as tmp:
        work = Path(tmp)
        cues = EditTiming(json.loads(words.read_text()))
        picture(work, total_frames, cues, subtitles, size)
        music_bed(length, work / "music.wav")
        sound_design(length, work / "foley.wav", cues)
        out = work / (
            "custombuilds_ad_vertical.mp4" if args.vertical else "custombuilds_ad.mp4"
        )
        voice_filter = "highpass=f=65," if args.recorded else ""
        stereo = (
            "aformat=channel_layouts=stereo"
            if args.recorded
            else "pan=stereo|c0=c0|c1=c0"
        )
        music_level = 0.14 if args.recorded else 0.22
        # Pull the bed down before "اسمع" and bring it back after both switch releases.
        duck = (
            f"1-0.98*clip((t-{cues.listen-.18})/.18,0,1)"
            f"*clip(({cues.sticks+.32}-t)/.32,0,1)"
        )
        mix = (
            f"[1:a]{voice_filter}loudnorm=I=-16:TP=-1.5:LRA=7,aresample=48000,"
            f"{stereo},apad[vo];[2:a]volume='{music_level}*({duck})':eval=frame[bed];"
            f"[vo][bed][3:a]amix=inputs=3:normalize=0,alimiter=limit=0.891:level=0:latency=1,atrim=duration={length}[mix]"
        )
        ffmpeg(
            "-i",
            work / "picture.mp4",
            "-i",
            voice,
            "-i",
            work / "music.wav",
            "-i",
            work / "foley.wav",
            "-filter_complex",
            mix,
            "-map",
            "0:v:0",
            "-map",
            "[mix]",
            "-c:v",
            "copy",
            "-c:a",
            "aac",
            "-b:a",
            "192k",
            "-ar",
            "48000",
            "-movflags",
            "+faststart",
            "-metadata",
            "title=CustomBuilds",
            "-metadata:s:a:0",
            "language=ara",
            out,
        )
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
        if not (
            video["codec_name"] == "h264"
            and video["pix_fmt"] == "yuv420p"
            and (video["width"], video["height"]) == size
            and video["avg_frame_rate"] == "60/1"
            and int(video["nb_frames"]) == total_frames
            and audio["codec_name"] == "aac"
            and audio["channels"] == 2
            and max(abs(float(s["duration"]) - length) for s in (video, audio)) < 0.025
        ):
            raise ValueError(f"Output failed stream verification: {report}")
        ffmpeg("-xerror", "-i", out, "-map", "0:v", "-map", "0:a", "-f", "null", "-")
        if not args.vertical:
            (work / "music.wav").replace(ROOT / "music.wav")
        dest = ROOT / out.name
        out.replace(dest)
        print(
            f"{dest}\n{length:.3f}s, {size[0]}x{size[1]} H.264 yuv420p at 60 fps, stereo AAC"
        )


if __name__ == "__main__":
    main()
