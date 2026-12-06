# DigiPhant performance setup

Team Master Shifu · Leta Wang, Helen Chen and Xinyue Ren

## Restore the performance project

Use Unity 6000.6.10f1 and Python 3.13. From a clean checkout on macOS:

```sh
git clone https://github.com/Letaaa-00/Master-Shifu.git
cd Master-Shifu
git clone https://github.com/kommanderpi/studentstarter.git DigiPhantStarter
git -C DigiPhantStarter checkout --detach 4e6dab5271c618d1c0bfb2022c41c0d37cd8d69f
cp -R DigiPhantStarter/Elephant Assets/Elephant
cp DigiPhantStarter/Elephant.meta Assets/Elephant.meta
python3.13 -m venv DigiPhantStarter/Tracking/.venv
DigiPhantStarter/Tracking/.venv/bin/python -m pip install -r DigiPhantStarter/Tracking/requirements.txt
curl -fL https://storage.googleapis.com/mediapipe-models/gesture_recognizer/gesture_recognizer/float16/1/gesture_recognizer.task -o DigiPhantStarter/Tracking/gesture_recognizer.task
```

The pinned starter supplies the elephant and pose model. The adapted Python source is in the project’s own Tracking directory. Open Assets/StudentWork/Scenes/DigiPhant_KungFu.unity, enter Play mode and allow webcam access. Select 3 performers, Camera and Three-player gesture driving. Check that each person occupies their assigned camera zone and that their hands remain visible.

## Final control map

- Green / P1 controls travel. An open palm moves forward and a fist moves backward.
- Blue / P2 controls actions. Point up to jump, point down to crouch, and make two fists to kick. Bring fist and palm together at chest height for the final salute.
- Orange / P3 controls heading by aiming an open palm left or right. The bridge reads palm direction.
- All three players raise both arms for flight.

When P3 steers with a visible open palm and P1 supplies no travel gesture, the bridge also requests forward movement. Lower the steering hand and release the travel gesture to stop.

The course checks position and height at checkpoints. During the kick trial, the elephant must face an active target within reach. The performance film shows the ambush counter reaching 4/4.
