import unittest

import numpy as np

from board_detection import evaluate, generateMask


CENTRES_X = (240, 320, 400)
CENTRES_Y = (105, 185, 265)
LAYOUT = np.array([[True, False, False], [True, True, False], [False, True, True]])


def render_board(layout):
    frame = np.full((480, 640, 3), 135, dtype=np.uint8)
    for row, y in enumerate(CENTRES_Y):
        for col, x in enumerate(CENTRES_X):
            if layout[row, col]:
                frame[y - 15:y + 16, x - 15:x + 16] = (50, 70, 180)
    return frame


class BoardDetectionTests(unittest.TestCase):
    def assert_board(self, frame, expected):
        np.testing.assert_array_equal(evaluate(frame), expected)
        np.testing.assert_array_equal(evaluate(generateMask(frame)), expected)

    def test_cell_order_for_every_single_cube(self):
        for row, col in np.ndindex(3, 3):
            with self.subTest(row=row, col=col):
                layout = np.zeros((3, 3), dtype=bool)
                layout[row, col] = True
                self.assert_board(render_board(layout), layout)

    def test_shadow_and_bright_exposure(self):
        frame = render_board(LAYOUT)
        for gain in (0.30, 0.55, 1.0, 1.40):
            with self.subTest(gain=gain):
                exposed = np.clip(np.rint(frame * gain), 0, 255).astype(np.uint8)
                self.assert_board(exposed, LAYOUT)

    def test_uneven_shadow_and_central_glare_together(self):
        frame = render_board(LAYOUT)
        gain = np.linspace(0.30, 1.0, frame.shape[1], dtype=np.float32)
        frame = np.rint(frame * gain[None, :, None]).astype(np.uint8)
        for y in CENTRES_Y:
            for x in CENTRES_X:
                # White reflection obscures 121 of 289 sampled pixels, including the centre.
                frame[y - 5:y + 6, x - 5:x + 6] = 250
        self.assert_board(frame, LAYOUT)

    def test_neutral_glare_and_red_specks_on_empty_fields(self):
        empty = np.zeros((3, 3), dtype=bool)
        frame = render_board(empty)
        for y in CENTRES_Y:
            for x in CENTRES_X:
                frame[y - 8:y + 9, x - 8:x + 9] = (235, 239, 251)
                frame[y - 2:y + 3, x - 2:x + 3] = (0, 0, 255)
        self.assert_board(frame, empty)

    def test_red_must_dominate_both_other_channels_and_clear_noise_floor(self):
        empty = np.zeros((3, 3), dtype=bool)
        for bgr in ((15, 150, 170), (150, 15, 170), (3, 4, 20)):
            with self.subTest(bgr=bgr):
                frame = render_board(empty)
                frame[:] = bgr
                self.assert_board(frame, empty)

    def test_majority_boundary(self):
        empty = np.zeros((3, 3), dtype=bool)
        frame = render_board(empty)
        patch = frame[97:114, 232:249]
        patch[:8] = (0, 0, 180)
        patch[8, :8] = (0, 0, 180)
        self.assert_board(frame, empty)  # 144 red pixels.
        patch[8, 8] = (0, 0, 180)
        expected = empty.copy()
        expected[0, 0] = True
        self.assert_board(frame, expected)  # 145 red pixels.


if __name__ == "__main__":
    unittest.main()
