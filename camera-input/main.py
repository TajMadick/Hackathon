import cv2
import depthai as dai

import numpy as np

def processRgb(rgb):
    lower = np.array([0, 0, 160])
    upper = np.array([60, 60, 255])

    mask = cv2.inRange(frame, lower, upper)

    cv2.imshow("Rote Pixel", mask)

with dai.Pipeline() as pipeline:

    camera = pipeline.create(dai.node.Camera).build(
        dai.CameraBoardSocket.CAM_A
    )

    queue = camera.requestOutput(
        (640, 480)
    ).createOutputQueue()

    pipeline.start()

    while pipeline.isRunning():
        frame = queue.get().getCvFrame()

        rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)

        processRgb(rgb)

        if cv2.waitKey(1) == ord("q"):
            break

cv2.destroyAllWindows()