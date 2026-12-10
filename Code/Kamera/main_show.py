
from datetime import timedelta
from threading import Lock

import cv2
import depthai as dai
import numpy as np

_pipeline = None
_queue = None
_camera_lock = Lock()
_FRAME_TIMEOUT = timedelta(seconds=3)

def evaluate(mask):
    grid = np.zeros((3, 3), dtype=bool)

    xs = [240, 320, 400]
    ys = [105, 185, 265]

    for row, y in enumerate(ys):
        for col, x in enumerate(xs):
            grid[row, col] = mask[y, x] == 255

    return grid

# 240, 105  | 320, 105  | 400, 105
# 240, 185  | 320, 185  | 400, 185
# 240, 265  | 320, 265  | 400, 265


def generateMask(frame):
    lower = np.array([0, 0, 150])
    upper = np.array([80, 80, 255])

    mask = cv2.inRange(frame, lower, upper)

    cv2.imshow("Farbmaske", mask)

    return mask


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


def takePicture(queue):
    frame = _next_frame(queue).getCvFrame()
    mask = generateMask(frame)
    return evaluate(mask)


def getBoard():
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

            return takePicture(_queue).tolist()
        except Exception:
            _reset_camera()
            raise

if __name__ == "__main__":
    try:
        while True:
            getBoard()
            if cv2.waitKey(1) & 0xFF == ord("q"):
                break
    except KeyboardInterrupt:
        pass
    finally:
        _reset_camera()
        cv2.destroyAllWindows()
