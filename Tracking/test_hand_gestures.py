from types import SimpleNamespace
import unittest

from hand_gestures import hand_command, head_steering, martial_salute, zone_gesture


def point(x, y):
    return SimpleNamespace(x=x, y=y, visibility=1, presence=1)


def result(category, hand, score=.95):
    return SimpleNamespace(hand_landmarks=[hand],
                           gestures=[[SimpleNamespace(category_name=category, score=score)]])


class HandCommandTests(unittest.TestCase):
    def setUp(self):
        self.wrist = point(.5, .5)
        self.hand = [self.wrist] * 21
        for index in (5, 9, 13, 17, 12, 16, 20):
            self.hand[index] = point(.5, .43)

    def command(self, category):
        return hand_command(result(category, self.hand), self.wrist, .2, 1)

    def test_palm_and_fist_use_head_steering(self):
        pose = [self.wrist] * 7
        pose[3], pose[6] = point(.55, .45), point(.45, .45)
        self.assertEqual(head_steering(pose, 1), 0)
        pose[0] = point(.53, .50)
        turn_left = head_steering(pose, 1)
        self.assertLess(turn_left, 0)
        palm = hand_command(result("Open_Palm", self.hand), self.wrist, .2, 1, turn_left)
        self.assertEqual(palm, {"action": "forward", "turn": turn_left})
        pose[0] = point(.47, .50)
        turn_right = head_steering(pose, 1)
        self.assertGreater(turn_right, 0)
        fist = hand_command(result("Closed_Fist", self.hand), self.wrist, .2, 1, turn_right)
        self.assertEqual(fist, {"action": "backward", "turn": turn_right})
        pose[0].visibility = 0
        self.assertEqual(head_steering(pose, 1), 0)

    def test_vertical_pointing(self):
        self.hand[8] = point(.5, .35)
        self.assertEqual(self.command("Pointing_Up")["action"], "jump")
        for index in (5, 9, 13, 17, 12, 16, 20):
            self.hand[index] = point(.5, .57)
        self.hand[8] = point(.5, .65)
        self.assertEqual(self.command("None")["action"], "crouch")
        self.hand[8] = point(.62, .57)
        self.assertIsNone(self.command("None"))

    def test_webcam_strength_open_palm_still_drives(self):
        # Scores measured on a MacBook camera: open palm 0.60-0.69, fist 0.73-0.87.
        palm = hand_command(result("Open_Palm", self.hand, .6), self.wrist, .2, 1)
        self.assertEqual(palm["action"], "forward")
        self.assertIsNone(hand_command(result("Open_Palm", self.hand, .45), self.wrist, .2, 1))
        self.assertIsNone(hand_command(result("Closed_Fist", self.hand, .6), self.wrist, .2, 1))

    def test_victory_is_a_kick(self):
        self.assertEqual(self.command("Victory"), {"action": "kick", "turn": 0})
        self.assertIsNone(hand_command(result("Victory", self.hand, .6), self.wrist, .2, 1))

    def test_unassigned_hand_never_drives(self):
        other_wrist = point(.1, .1)
        self.assertIsNone(hand_command(result("Open_Palm", self.hand), other_wrist, .2, 1))


    def test_zone_hand_geometry_overrides_low_classifier_confidence(self):
        for base in (5, 9, 13, 17):
            self.hand[base + 1] = point(.5, .40)
            self.hand[base + 3] = point(.5, .34)
        self.assertEqual(zone_gesture(result("None", self.hand), 1, True), "forward")
        for base in (5, 9, 13, 17):
            self.hand[base + 3] = point(.5, .44)
        self.assertEqual(zone_gesture(result("None", self.hand), 1, True), "backward")
        for base in (5, 9, 13, 17):
            self.hand[base] = point(.5, .57)
            self.hand[base + 1] = point(.5, .60)
            self.hand[base + 3] = point(.5, .56)
        self.hand[8] = point(.5, .67)
        self.assertEqual(zone_gesture(result("None", self.hand), 1, False), "crouch")

    def test_blue_zone_requires_two_distinct_fists_to_kick(self):
        first = self.hand
        second = [point(p.x + .2, p.y) for p in first]
        fist = SimpleNamespace(category_name="Closed_Fist", score=.9)
        self.assertEqual(zone_gesture(result("Closed_Fist", first), 1, False), "")
        duplicate = SimpleNamespace(hand_landmarks=[first, first], gestures=[[fist], [fist]])
        self.assertEqual(zone_gesture(duplicate, 1, False), "")
        pair = SimpleNamespace(hand_landmarks=[first, second], gestures=[[fist], [fist]])
        self.assertEqual(zone_gesture(pair, 1, False), "kick")


    def test_martial_salute_uses_touching_hands_with_separated_wrists(self):
        pose = [self.wrist] * 21
        for i, xy in {11: (.692, .438), 12: (.292, .441), 13: (.847, .555),
                      14: (.108, .544), 15: (.548, .482), 16: (.322, .494),
                      19: (.453, .460), 20: (.425, .488)}.items():
            pose[i] = point(*xy)
        self.assertTrue(martial_salute(pose, 422 / 473))
        pose[20] = point(.25, .49)
        self.assertFalse(martial_salute(pose, 422 / 473))
