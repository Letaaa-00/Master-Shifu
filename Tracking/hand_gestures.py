"""Map MediaPipe hand evidence to the movement of performer one's elephant."""
import math
from types import SimpleNamespace

# Minimum recognizer score for each gesture; anything not listed needs 0.65.
MIN_SCORE = {'Open_Palm': .5}


def head_steering(pose, aspect):
    """Estimate signed head turn relative to the eye line, in the pilot's directions."""
    nose, left_eye, right_eye = (pose[index] for index in (0, 3, 6))
    if min(nose.visibility, nose.presence) < .30:
        return 0.0
    if min(left_eye.visibility, left_eye.presence, right_eye.visibility, right_eye.presence) < .30:
        if len(pose) < 9:
            return 0.0
        left_eye, right_eye = pose[7], pose[8]
        if min(left_eye.visibility, left_eye.presence, right_eye.visibility, right_eye.presence) < .30:
            return 0.0
    eye_x = (left_eye.x - right_eye.x) * aspect
    eye_y = left_eye.y - right_eye.y
    width_squared = eye_x * eye_x + eye_y * eye_y
    if not math.isfinite(width_squared) or width_squared < .0001:
        return 0.0
    nose_x = (nose.x - (left_eye.x + right_eye.x) / 2) * aspect
    nose_y = nose.y - (left_eye.y + right_eye.y) / 2
    offset = (nose_x * eye_x + nose_y * eye_y) / width_squared
    if not math.isfinite(offset):
        return 0.0
    return math.copysign(min(1, max(0, (abs(offset) - .055) / .25)), -offset)


def hand_command(result, wrist, shoulder_width, aspect, turn=0.0):
    if min(wrist.visibility, wrist.presence) < .5:
        return None

    def point(landmark):
        return landmark.x * aspect, landmark.y

    candidates = sorted(
        (math.dist(point(hand[0]), point(wrist)), index)
        for index, hand in enumerate(result.hand_landmarks)
    )
    if not candidates or candidates[0][0] > max(.045, shoulder_width * .35):
        return None
    distance, index = candidates[0]
    if len(candidates) > 1 and candidates[1][0] - distance < .025:
        return None
    hand = result.hand_landmarks[index]
    categories = result.gestures[index]
    # Laptop webcams rate a real open palm at only about 0.6-0.7, so it gets a lower bar
    # than the other gestures, which score well above 0.7.
    top = categories[0] if categories else None
    category = top.category_name if top and top.score >= MIN_SCORE.get(top.category_name, .65) else ''
    origin = point(hand[0])

    # The index fingertip must extend distinctly past its knuckle; the other
    # fingertips stay near their own knuckles for an index-only point.
    palm = math.dist(origin, point(hand[9]))
    if palm < .018:
        return None
    index_only = (
        math.dist(origin, point(hand[8])) > math.dist(origin, point(hand[5])) + .5 * palm
        and all(math.dist(origin, point(hand[tip])) < math.dist(origin, point(hand[tip - 3])) + .25 * palm
                for tip in (12, 16, 20))
    )
    if category == 'Pointing_Up' or (category in ('', 'None') and index_only):
        base, tip = point(hand[5]), point(hand[8])
        dx, dy = tip[0] - base[0], tip[1] - base[1]
        if abs(dy) >= .65 * palm and abs(dy) > 1.35 * abs(dx):
            return dict(action='jump' if dy < 0 else 'crouch', turn=0)
    if category == 'Victory':
        return dict(action='kick', turn=0)
    if category in ('Open_Palm', 'Closed_Fist'):
        return dict(action='forward' if category == 'Open_Palm' else 'backward', turn=turn)
    return None


def zone_gesture(result, aspect, drive):
    """Classify visible hands in one player's crop using shape and model votes."""
    candidates = []
    fist_wrists = []
    for landmarks, categories in zip(result.hand_landmarks, result.gestures):
        points = [(p.x * aspect, p.y) for p in landmarks]
        wrist = points[0]
        palm = math.dist(wrist, points[9])
        if palm < .012:
            continue
        extended = []
        curled = []
        for base in (5, 9, 13, 17):
            tip, middle = points[base + 3], points[base + 1]
            extension = math.dist(tip, wrist) - math.dist(middle, wrist)
            extended.append(extension > .23 * palm)
            curled.append(extension < .10 * palm)
        top = categories[0] if categories else None
        label = top.category_name if top and top.score >= .38 else ''
        action = ''
        palm_open = label == 'Open_Palm' or (label != 'Closed_Fist' and sum(extended) >= 3)
        fist_closed = not palm_open and (sum(curled) == 4 or label == 'Closed_Fist')
        if drive:
            if palm_open:
                action = 'forward'
            elif fist_closed:
                action = 'backward'
        elif fist_closed and (label == 'Closed_Fist' or (not extended[0] and label != 'Pointing_Up')):
            if any(math.dist(wrist, other) >= .035 for other in fist_wrists):
                return 'kick'
            fist_wrists.append(wrist)
        elif (extended[0] and sum(curled[1:]) >= 2) or label == 'Pointing_Up':
            base, tip = points[5], points[8]
            dx, dy = tip[0] - base[0], tip[1] - base[1]
            if abs(dy) >= .40 * palm and abs(dy) > .85 * abs(dx):
                action = 'jump' if dy < 0 else 'crouch'
        if action:
            candidates.append((palm, action))
    return max(candidates, default=(0, ''))[1]


def palm_direction(result, aspect):
    """Return the left/right angle of the largest visible open palm."""
    best = None
    for hand, categories in zip(result.hand_landmarks, result.gestures):
        wrist = hand[0]
        dx, dy = (hand[9].x - wrist.x) * aspect, hand[9].y - wrist.y
        size = math.hypot(dx, dy)
        if size < .012 or (best is not None and size <= best[0]):
            continue
        if zone_gesture(SimpleNamespace(hand_landmarks=[hand], gestures=[categories]), aspect, True) == 'forward':
            tilt = -dx / size
            best = size, math.copysign(min(1, max(0, (abs(tilt) - .08) / .72)), tilt)
    return None if best is None else best[1]


def superman_pose(pose, aspect):
    """Detect two raised arms, tolerating bent elbows and wrists at the image edge."""
    def visible(point):
        return min(point.visibility, point.presence) >= .20

    left, right = pose[11], pose[12]
    if not visible(left) or not visible(right):
        return False
    shoulder_width = math.hypot((left.x - right.x) * aspect, left.y - right.y)
    rise = max(.025, min(.065, shoulder_width * .24))
    for shoulder, elbow, wrist in ((left, pose[13], pose[15]), (right, pose[14], pose[16])):
        wrist_up = visible(wrist) and shoulder.y - wrist.y >= rise
        # A high elbow also counts when the hand is clipped at the top.
        clipped_hand = (visible(elbow) and shoulder.y - elbow.y >= rise
                        and (not visible(wrist) or wrist.y < .03))
        if not (wrist_up or clipped_hand):
            return False
    return True


def martial_salute(pose, aspect):
    """Find a fist-and-palm salute by where the hands meet, not the wrists."""
    left, right, left_elbow, right_elbow, left_wrist, right_wrist = (
        pose[i] for i in (11, 12, 13, 14, 15, 16))
    def visible(joint):
        return min(joint.visibility, joint.presence) >= .24

    if not all(visible(joint) for joint in (left, right, left_wrist, right_wrist)):
        return False
    width = math.hypot((left.x - right.x) * aspect, left.y - right.y)
    if width < .045:
        return False

    chest_x, chest_y = (left.x + right.x) / 2, (left.y + right.y) / 2
    hands_x, hands_y = (left_wrist.x + right_wrist.x) / 2, (left_wrist.y + right_wrist.y) / 2
    if abs(hands_x - chest_x) * aspect > .43 * width or not -.23 * width <= hands_y - chest_y <= .66 * width:
        return False
    wrist_gap = math.hypot((left_wrist.x - right_wrist.x) * aspect, left_wrist.y - right_wrist.y)
    if wrist_gap > .87 * width:
        return False

    # The pose model tracks the index-finger area even when touching hands
    # merge into one detection in Gesture Recognizer.
    left_hand, right_hand = pose[19], pose[20]
    if visible(left_hand) and visible(right_hand):
        hand_gap = math.hypot((left_hand.x - right_hand.x) * aspect, left_hand.y - right_hand.y)
        if hand_gap <= min(.26 * width, .85 * wrist_gap):
            return True
        if hand_gap > .42 * width:
            return False

    # If a finger landmark is occluded, look for both forearms pointing inward.
    return all(
        visible(elbow) and
        abs(elbow.x - chest_x) * aspect >= abs(wrist.x - chest_x) * aspect + .10 * width and
        abs(elbow.y - wrist.y) <= .48 * width
        for elbow, wrist in ((left_elbow, left_wrist), (right_elbow, right_wrist))
    ) and wrist_gap < .72 * width
