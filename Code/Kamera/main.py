
from datetime import timedelta
from threading import Lock

import cv2
import depthai as dai

from board_detection import evaluate, generateMask

_pipeline = None
_queue = None
_camera_lock = Lock()
_FRAME_TIMEOUT = timedelta(seconds=3)


def _next_frame(queue):
    frame = queue.get(_FRAME_TIMEOUT)
    if frame is None:
        raise TimeoutError("Camera did not provide a frame within 3 seconds.")
    return frame


def _reset_camera():
    global _pipeline, _queue

    pipeline = _pipeline
    _pipeline = None
    _queue = None
    if pipeline is not None:
        try:
            pipeline.stop()
        except Exception:
            pass


def takePicture(queue, *, show_mask=False):
    frame = _next_frame(queue).getCvFrame()
    if frame.ndim != 3 or frame.shape[2] != 3:
        raise ValueError("Board detection requires a three-channel BGR camera frame.")
    if show_mask:
        mask = generateMask(frame)
        cv2.imshow("Farbmaske", mask)
        return evaluate(mask)
    return evaluate(frame)


def getBoard(*, show_mask=False):
    global _pipeline, _queue

    with _camera_lock:
        try:
            if _pipeline is None or not _pipeline.isRunning():
                _reset_camera()
                _pipeline = dai.Pipeline()
                camera = _pipeline.create(dai.node.Camera).build(
                    dai.CameraBoardSocket.CAM_A
                )
                _queue = camera.requestOutput((640, 480)).createOutputQueue(
                    maxSize=1, blocking=False
                )
                _pipeline.start()

                # Let the camera settle after each connection.
                for _ in range(60):
                    _next_frame(_queue)

            return takePicture(_queue, show_mask=show_mask).tolist()
        except Exception:
            _reset_camera()
            raise
