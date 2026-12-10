import numpy as np


# Field centres in the calibrated 640 x 480 BGR frame, in board order.
_FIELD_X = np.array([240, 320, 400])
_FIELD_Y = np.array([105, 185, 265])
_PATCH_RADIUS = 8
_MIN_RED = 45
_RED_RATIO = np.float32(1.4)

_offsets = np.arange(-_PATCH_RADIUS, _PATCH_RADIUS + 1)
_patch_y = _FIELD_Y[:, None] + _offsets
_patch_x = _FIELD_X[:, None] + _offsets


def generateMask(bgr):
    """Return a 0/255 mask of pixels with sufficient red intensity and dominance."""
    red = bgr[..., 2]
    other = np.maximum(bgr[..., 0], bgr[..., 1])
    is_red = (red >= _MIN_RED) & (red >= _RED_RATIO * other)
    return is_red.astype(np.uint8) * 255


def evaluate(image):
    """Vote on each field using either a BGR frame or its precomputed red mask."""
    # Gather only the nine patches, with axes (board row, board column, y, x).
    patches = image[_patch_y[:, None, :, None], _patch_x[None, :, None, :]]
    if image.ndim == 3:
        patches = generateMask(patches)
    area = patches.shape[2] * patches.shape[3]
    return np.count_nonzero(patches, axis=(2, 3)) > area // 2
