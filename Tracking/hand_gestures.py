"""Map MediaPipe hand evidence to the movement of performer one's elephant."""
import math


def hand_command(result, wrist, shoulder_width, aspect):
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
    category = categories[0].category_name if categories and categories[0].score >= .65 else ''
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
    if category in ('Open_Palm', 'Closed_Fist'):
        middle = point(hand[9])
        tilt = (middle[0] - origin[0]) / palm
        turn = math.copysign(min(1, max(0, (abs(tilt) - .16) / .64)), tilt)
        return dict(action='forward' if category == 'Open_Palm' else 'backward', turn=turn)
    return None
