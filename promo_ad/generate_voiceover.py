"""Synthesize the approved copy and retime the audio and its word boundaries together."""

import asyncio
import json
import unicodedata
import subprocess
from bisect import bisect_right
from difflib import SequenceMatcher
from pathlib import Path
from tempfile import TemporaryDirectory

import edge_tts

ROOT = Path(__file__).resolve().parent
# Light diacritics guide the speech engine through dialect and borrowed names.
PHRASES = [
    "عندك كنترولر بلايستيشن فايف أو إكس بوكس؟",
    "آه؟",
    "عدّل عالإيد على ذوقك مع كَسْتَم بِلْدْز،",
    "وشوف كلّ تغيير قدّامك.",
    "بدّك لون جديد؟ أو تغيّر التصميم كلّه؟",
    "وبدّك الأزرار أو التريغرز ماوس كليك؟",
    "اسمع هالتكّة.",
    "حتّى الثَمب ستيكس، إنت بتختار لونها.",
    "وكمّلها بإكسسوارَات بتلبق معها.",
    "يلا، صمّم كنترولرك مع كَسْتَم بِلْدْز.",
]
SCRIPT = " ".join(PHRASES)
VOICE = "ar-JO-TaimNeural"
TARGET_SECONDS = 26
CLICK_BREAK = 0.84


def unmarked(text):
    return "".join(
        ch
        for ch in unicodedata.normalize("NFC", text)
        if unicodedata.category(ch) != "Mn"
    )


def duration(path):
    return float(
        subprocess.check_output(
            [
                "ffprobe",
                "-v",
                "error",
                "-show_entries",
                "format=duration",
                "-of",
                "csv=p=0",
                str(path),
            ]
        )
    )


def timestamp(seconds):
    ms = round(seconds * 1000)
    return (
        f"{ms // 3600000:02}:{ms // 60000 % 60:02}:{ms // 1000 % 60:02},{ms % 1000:03}"
    )


def captions(words, tempo):
    # Map punctuation, split compounds and spoken forms back to the exact copy.
    def letters(text):
        return "".join(ch for ch in unmarked(text) if ch.isalnum())

    spoken = [letters(word["text"]) for word in words]
    ends = []
    for word in spoken:
        ends.append((ends[-1] if ends else 0) + len(word))
    source = letters(SCRIPT)
    alignment = SequenceMatcher(None, source, "".join(spoken), autojunk=False)
    if alignment.ratio() < 0.9:
        raise ValueError("Speech boundaries do not match the approved narration")
    matches = alignment.get_matching_blocks()
    starts = []
    cursor = 0
    for phrase in PHRASES:
        match = next(b for b in matches if b.a + b.size > cursor)
        position = match.b + max(0, cursor - match.a)
        starts.append(words[bisect_right(ends, position)]["offset"] / 1e7 / tempo)
        cursor += len(letters(phrase))
    last = (words[-1]["offset"] + words[-1]["duration"]) / 1e7 / tempo
    return (
        "\n\n".join(
            f"{i}\n{timestamp(begin)} --> {timestamp(end)}\n{phrase}"
            for i, (phrase, begin, end) in enumerate(
                zip(map(unmarked, PHRASES), starts, starts[1:] + [last]), 1
            )
        )
        + "\n"
    )


async def generate():
    with TemporaryDirectory(dir=ROOT) as directory:
        work = Path(directory)
        raw = work / "edge.mp3"
        for attempt in range(3):
            words = []
            try:
                speech = edge_tts.Communicate(
                    SCRIPT, VOICE, rate="+8%", boundary="WordBoundary"
                )
                with raw.open("wb") as out:
                    async for event in speech.stream():
                        if event["type"] == "audio":
                            out.write(event["data"])
                        elif event["type"] == "WordBoundary":
                            words.append(event)
                if not words:
                    raise ValueError("Edge returned no word boundaries")
                break
            except Exception:
                if attempt == 2:
                    raise
                await asyncio.sleep(1 + attempt)
        native_length = duration(raw)
        # Keep the original phrasing and pauses whenever the take fits the cut.
        speech_end = (words[-1]["offset"] + words[-1]["duration"]) / 1e7
        # Shorten the middles of long sentence breaks before touching the delivery.
        gaps = []
        for prev, following in zip(words, words[1:]):
            left = (prev["offset"] + prev["duration"]) / 1e7 + 0.22
            right = following["offset"] / 1e7 - 0.18
            if right - left > 0.14:
                gaps.append((left, right))
        available = sum(end - start for start, end in gaps)
        speech_budget = TARGET_SECONDS - CLICK_BREAK
        excess = max(0.0, speech_end + 0.08 - speech_budget)
        fraction = min(1.0, excess / available) if available else 0
        cuts = [(a, a + fraction * (b - a)) for a, b in gaps if fraction]
        tempo = max(1.0, (speech_end + 0.08 - available * fraction) / speech_budget)
        filters = []
        for i, (start, end) in enumerate(
            zip([0] + [b for _, b in cuts], [a for a, _ in cuts] + [native_length])
        ):
            filters.append(
                f"[0:a]atrim=start={start}:end={end},asetpts=PTS-STARTPTS[a{i}]"
            )
        count = len(cuts) + 1
        join = "".join(f"[a{i}]" for i in range(count)) + f"concat=n={count}:v=0:a=1,"
        speed = f"atempo={tempo}," if tempo > 1.00001 else ""
        for word in words:
            shift = sum(b - a for a, b in cuts if b <= word["offset"] / 1e7)
            word["offset"] -= round(shift * 1e7)
        button_word = next(w for w in words if "هالتك" in unmarked(w["text"]))
        pivot = (button_word["offset"] + button_word["duration"]) / 1e7 / tempo + 0.07
        filters.append(join + speed + "asplit[v1][v2]")
        filters.append(
            f"[v1]atrim=end={pivot},asetpts=PTS-STARTPTS,apad=pad_dur={CLICK_BREAK}[before]"
        )
        filters.append(f"[v2]atrim=start={pivot},asetpts=PTS-STARTPTS[after]")
        filters.append(
            f"[before][after]concat=n=2:v=0:a=1,apad,atrim=duration={TARGET_SECONDS}[vo]"
        )
        subprocess.run(
            [
                "ffmpeg",
                "-v",
                "error",
                "-i",
                str(raw),
                "-filter_complex",
                ";".join(filters),
                "-map",
                "[vo]",
                "-c:a",
                "libmp3lame",
                "-q:a",
                "2",
                str(work / "voiceover.mp3"),
            ],
            check=True,
        )
        for word in words[words.index(button_word) + 1 :]:
            word["offset"] += round(CLICK_BREAK * tempo * 1e7)
        (work / "subtitles.srt").write_text(captions(words, tempo))
        (work / "words.json").write_text(
            json.dumps(
                [
                    dict(
                        text=w["text"],
                        start=w["offset"] / 1e7 / tempo,
                        end=(w["offset"] + w["duration"]) / 1e7 / tempo,
                    )
                    for w in words
                ],
                ensure_ascii=False,
                indent=2,
            )
        )
        for name in ("voiceover.mp3", "subtitles.srt", "words.json"):
            (work / name).replace(ROOT / name)
        print(
            f"{VOICE}, source {native_length:.3f}s, tempo {tempo:.3f}, {len(words)} word boundaries, {duration(ROOT / 'voiceover.mp3'):.3f}s"
        )


if __name__ == "__main__":
    asyncio.run(generate())
