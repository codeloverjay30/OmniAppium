"""Replay tab-row association using coordinates from Issue #59's 13:25 capture."""
import json

ABYSS = ("深淵試練", 133, 819, 260)
DRAGON = ("龍魂危機", 135, 946, 261)


def associate(badge, rows):
    x, y = badge
    candidates = [
        name for name, left, top, right in rows
        if left <= x < right and 40 <= top - y <= 75
    ]
    if len(candidates) == 1:
        return "Unique", candidates, candidates[0]
    return ("Ambiguous" if candidates else "Unowned"), candidates, None


def main():
    # Move the second row up in the synthetic case so the same badge fits both.
    overlapping_dragon = ("龍魂危機", 135, 834, 261)
    cases = [
        ("original-upper", (252.5, 763.5), [ABYSS, DRAGON],
         ("Unique", ["深淵試練"], "深淵試練")),
        ("original-lower", (252.5, 889.5), [ABYSS, DRAGON],
         ("Unique", ["龍魂危機"], "龍魂危機")),
        ("synthetic-overlap", (252.5, 763.5), [ABYSS, overlapping_dragon],
         ("Ambiguous", ["深淵試練", "龍魂危機"], None)),
    ]
    all_passed = True
    for name, badge, rows, expected in cases:
        status, candidates, selected = associate(badge, rows)
        passed = (status, candidates, selected) == expected
        all_passed &= passed
        print(json.dumps({
            "case": name, "status": status, "candidates": candidates,
            "selected": selected, "passed": passed,
        }, ensure_ascii=True))
    return 0 if all_passed else 1


if __name__ == "__main__":
    raise SystemExit(main())
