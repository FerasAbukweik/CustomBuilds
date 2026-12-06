"""Articulate the actual button cap and trigger blade from the project's DualSense film."""

import subprocess

import cv2
import numpy as np


class PressShot:
    def __init__(self, film, trigger):
        self.trigger = trigger
        source_time = 6.17 if trigger else 4.22
        data = subprocess.check_output(
            [
                "ffmpeg",
                "-v",
                "error",
                "-ss",
                str(source_time),
                "-i",
                film,
                "-frames:v",
                "1",
                "-c:v",
                "png",
                "-f",
                "image2pipe",
                "-",
            ]
        )
        self.rest = cv2.imdecode(np.frombuffer(data, np.uint8), cv2.IMREAD_COLOR)
        # Measured at half resolution. The trigger rotates about its hinge, while
        # the face button travels into its socket along the camera's view of the shell.
        if trigger:
            outline = [
                (294, 280),
                (305, 272),
                (344, 251),
                (386, 228),
                (428, 201),
                (443, 193),
                (455, 193),
                (481, 199),
                (501, 208),
                (522, 231),
                (529, 246),
                (511, 266),
                (462, 288),
                (416, 302),
                (375, 312),
                (342, 313),
                (315, 310),
                (305, 305),
            ]
            pivot, travel, degrees = (504, 238), (0.5, 0.25), 1.2
        else:
            outline = [
                (575, 243),
                (577, 229),
                (583, 215),
                (591, 202),
                (604, 190),
                (618, 182),
                (634, 177),
                (646, 178),
                (657, 185),
                (666, 196),
                (671, 212),
                (672, 227),
                (668, 246),
                (662, 260),
                (653, 271),
                (642, 282),
                (628, 289),
                (616, 292),
                (603, 290),
                (592, 285),
                (581, 275),
                (576, 260),
            ]
            pivot, travel, degrees = (622, 234), (-1.15, 0.7), 0
        outline = np.int32(outline) * 2
        # Work in a local patch to keep the surrounding photographic frame intact.
        x, y, w, h = cv2.boundingRect(outline)
        x -= 60
        y -= 60
        w += 120
        h += 160
        self.rect = (x, y, w, h)
        source = self.rest[y : y + h, x : x + w]
        mask = np.zeros((h, w), np.uint8)
        cv2.fillPoly(mask, [outline - (x, y)], 255, lineType=cv2.LINE_AA)
        soft = cv2.GaussianBlur(mask, (5, 5), 1).astype(np.float32) / 255
        under = cv2.inpaint(
            cv2.resize(source, None, fx=0.5, fy=0.5),
            cv2.resize(
                cv2.dilate(mask, np.ones((15, 15), np.uint8)), None, fx=0.5, fy=0.5
            ),
            5,
            cv2.INPAINT_TELEA,
        )
        under = cv2.resize(under, (w, h))
        edge = (
            cv2.GaussianBlur(
                cv2.dilate(mask, np.ones((11, 11), np.uint8)), (9, 9), 2
            ).astype(np.float32)
            / 255
        )
        empty = cv2.blendLinear(under, source, edge, 1 - edge)
        self.states = [source.copy()]
        for index in range(1, 9):
            depth = index / 8
            transform = cv2.getRotationMatrix2D(
                tuple(np.array(pivot) * 2.0 - [x, y]),
                degrees * depth,
                1 if trigger else 1 - 0.012 * depth,
            )
            transform[:, 2] += np.array(travel) * 2 * depth
            surface = cv2.warpAffine(source, transform, (w, h))
            surface = cv2.convertScaleAbs(surface, alpha=1 - 0.045 * depth)
            weight = cv2.warpAffine(soft, transform, (w, h))
            self.states.append(cv2.blendLinear(surface, empty, weight, 1 - weight))

    def frame(self, t, click=None, *, tactile=False):
        if click is None:
            return self.rest
        elapsed = (t - click) * 60
        if tactile:
            # Peak on the existing sound cue, then spring back without a hold.
            depth = max(0.0, min(1 + elapsed / 2, 1 - elapsed / 3))
        else:
            depth = max(0.0, min(1.0, 1 + elapsed / 3, 1 - (elapsed - 0.032 * 60) / 4))
        return self.at_depth(depth)

    def at_depth(self, depth):
        state = round(8 * depth)
        if not state:
            return self.rest
        frame = self.rest.copy()
        x, y, w, h = self.rect
        frame[y : y + h, x : x + w] = self.states[state]
        return frame
