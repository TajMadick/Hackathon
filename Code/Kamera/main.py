
from threading import Lock

import cv2
import depthai as dai
import numpy as np

_pipeline = None
_queue = None
_camera_lock = Lock()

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
    lower = np.array([0, 0, 160])
    upper = np.array([60, 60, 255])

    mask = cv2.inRange(frame, lower, upper)

    # cv2.imshow("Farbmaske", mask)
    # cv2.waitKey(0)

    return mask
    

def takePicture(queue):
    frame = queue.get().getCvFrame()

    mask = generateMask(frame)
    return evaluate(mask)


def getBoard():
    global _pipeline, _queue

    with _camera_lock:
        if _queue is None:
            pipeline = dai.Pipeline()
            camera = pipeline.create(dai.node.Camera).build(
                dai.CameraBoardSocket.CAM_A
            )
            queue = camera.requestOutput((640, 480)).createOutputQueue(
                maxSize=1, blocking=False
            )
            pipeline.start()

            # Let the camera settle only on the first capture.
            for _ in range(60):
                queue.get()

            _pipeline = pipeline
            _queue = queue

        return takePicture(_queue).tolist()