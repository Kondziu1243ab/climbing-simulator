"""Orders the holds by difficulty in the Python model: python Tools/dev/hold_difficulty.py   (15 s)

The same body, the same good footholds, only the hands hold something else. For every hold the model looks for the best place of the body,
so a hold is hard only when no place helps. The number: how much of the limit of the hold one hand uses when the other one lets go.
PROPOSED are holds from the cards that are not in the game yet. After the decision they move to docs/analiza/modele/chwyty.py.
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../docs/analiza/modele"))
import chwyty  # noqa: E402

sys.stdout.reconfigure(encoding="utf-8")

PROPOSED = {
    "SloperEasy": ((0, 0.94, 0.34), 1.0, 0.9),
    "Pocket3": ((0, 1, -0.3), 0.6, 0.62),
    "Pocket2": ((0, 1, -0.3), 0.5, 0.44),
    "PinchWide": ((0, 1, 0), 0.9, 0.87),
    "PinchNarrow": ((0, 1, 0), 0.9, 0.62),
}
chwyty.HOLDS.update(PROPOSED)
import test_boards as tb  # noqa: E402  (after the update: it reads the same table)

FULL = dict.fromkeys(("LH", "RH", "LF", "RF"), 1.0)
# name, turn of the left and of the right hold
TURNED = [("Side", 180, 0, "boczny"), ("Side", 0, 180, "odwrotny boczny"), ("Jug", 180, 180, "klama jako podchwyt"),
          ("Edge", 180, 180, "krawądka jako podchwyt")]
UPRIGHT = [(kind, 0, 0, "") for kind in chwyty.HOLDS if kind in PROPOSED or kind in chwyty.FOOT_ON_HAND_HOLD and kind != "Side"]


def one_hand(kind, left, right, angle):
    holds = {"RH": tb.Hold(kind, .25, 1.6, right), "LF": tb.Hold("Foothold", -.2, 0), "RF": tb.Hold("Foothold", .2, 0)}
    com = tb.find_pose(np.array([0, 1.0, .3]), holds, FULL, angle)
    _, residual, _, use = tb.evaluate(com, holds, FULL, angle)
    return use["RH"], residual


if __name__ == "__main__":
    rows = []
    for kind, left, right, how in UPRIGHT + TURNED:
        flat, steep = one_hand(kind, left, right, 0), one_hand(kind, left, right, 20)
        rows.append((steep[0] + steep[1] * 10, f"{how or kind:24} pion {flat[0]:4.0%}   przewieszenie 20° {steep[0]:4.0%}"
                     + (f"   brakuje {steep[1]:.2f} BW" if steep[1] > .08 else "")))
    for _, text in sorted(rows):
        print(text)
    print("\nJedna ręka na klamie, pion, a obie stopy na:")
    print("   ".join(f"{kind} {use:.0%}" for use, kind in sorted((tb.one_hand(kind), kind) for kind in chwyty.HOLDS if kind not in PROPOSED)))
