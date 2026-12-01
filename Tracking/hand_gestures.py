"""Map MediaPipe hand evidence to the movement of performer one's elephant."""
import math

# Minimum recognizer score for each gesture; anything not listed needs 0.65.
MIN_SCORE = {'Open_Palm': .5}


def head_steering(pose, aspect):
    """Estimate signed head turn relative to the eye line, in the pilot's directions."""
    nose, left_eye, right_eye = (pose[index] for index in (0, 3, 6))
    if any(min(p.visibility, p.presence) < .5 for p in (nose, left_eye, right_eye)):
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
    return math.copysign(min(1, max(0, (abs(offset) - .09) / .32)), -offset)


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
