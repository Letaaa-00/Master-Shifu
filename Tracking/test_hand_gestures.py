from types import SimpleNamespace
import unittest

from hand_gestures import hand_command


def point(x, y):
    return SimpleNamespace(x=x, y=y, visibility=1, presence=1)


def result(category, hand):
    return SimpleNamespace(hand_landmarks=[hand],
                           gestures=[[SimpleNamespace(category_name=category, score=.95)]])


class HandCommandTests(unittest.TestCase):
    def setUp(self):
        self.wrist = point(.5, .5)
        self.hand = [self.wrist] * 21
        for index in (5, 9, 13, 17, 12, 16, 20):
            self.hand[index] = point(.5, .43)

    def command(self, category):
        return hand_command(result(category, self.hand), self.wrist, .2, 1)

    def test_palm_and_fist_use_opposite_throttle_and_signed_tilt(self):
        self.hand[9] = point(.54, .43)
        palm = self.command("Open_Palm")
        self.assertEqual(palm["action"], "forward")
        self.assertGreater(palm["turn"], 0)
        self.hand[9] = point(.46, .43)
        fist = self.command("Closed_Fist")
        self.assertEqual(fist["action"], "backward")
        self.assertLess(fist["turn"], 0)

    def test_vertical_pointing(self):
        self.hand[8] = point(.5, .35)
        self.assertEqual(self.command("Pointing_Up")["action"], "jump")
        for index in (5, 9, 13, 17, 12, 16, 20):
            self.hand[index] = point(.5, .57)
        self.hand[8] = point(.5, .65)
        self.assertEqual(self.command("None")["action"], "crouch")
        self.hand[8] = point(.62, .57)
        self.assertIsNone(self.command("None"))

    def test_unassigned_hand_never_drives(self):
        other_wrist = point(.1, .1)
        self.assertIsNone(hand_command(result("Open_Palm", self.hand), other_wrist, .2, 1))
