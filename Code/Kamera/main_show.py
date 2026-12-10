import cv2

import main


def getBoard():
    return main.getBoard(show_mask=True)


if __name__ == "__main__":
    try:
        while True:
            getBoard()
            if cv2.waitKey(1) & 0xFF == ord("q"):
                break
    except KeyboardInterrupt:
        pass
    finally:
        main._reset_camera()
        cv2.destroyAllWindows()
