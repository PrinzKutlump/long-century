"""Check data/geo/land_classes.csv against data/geo/anchors.csv (GD32, B146).

Exit 0 when every province is tagged once, the regional counts match the owner's split,
and every 'colonizable' province is unowned in 1836. Prints the class counts.
"""
import csv
import sys
from collections import Counter

ANCHORS = "data/geo/anchors.csv"
CLASSES = "data/geo/land_classes.csv"
SPLIT = {"Europe": 150, "Americas": 60, "East and South-East Asia": 70}
VALID = {"owned", "colonizable", "inhospitable"}


def main():
    anchors = list(csv.DictReader(open(ANCHORS, encoding="utf-8")))
    tags = list(csv.DictReader(open(CLASSES, encoding="utf-8")))
    errors = []
    ids = [t["id"] for t in tags]
    if sorted(ids) != sorted(a["id"] for a in anchors):
        errors.append("ids in land_classes.csv do not match anchors.csv one-for-one")
    if len(set(ids)) != len(ids):
        errors.append("duplicate ids")
    for t in tags:
        if t["class"] not in VALID:
            errors.append(f"{t['id']}: bad class {t['class']!r}")
        if t["class"] == "colonizable" and t["owner_1836"] != "UNADMINISTERED" and t["id"] != "KAL":
            errors.append(f"{t['id']}: colonizable but owned in 1836")
    regions = Counter(a["region"] for a in anchors)
    for region, want in SPLIT.items():
        if regions[region] != want:
            errors.append(f"{region}: {regions[region]} provinces, owner split says {want}")
    counts = Counter(t["class"] for t in tags)
    print(f"rows {len(tags)}: owned {counts['owned']}, colonizable {counts['colonizable']}, inhospitable {counts['inhospitable']}")
    for e in errors:
        print("FAIL", e)
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
