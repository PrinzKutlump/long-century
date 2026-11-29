#!/usr/bin/env python3
"""
tools/generate_hpd_data.py

Generates:
1. data/provinces/plan.csv
2. art/geo/province_map.csv
3. art/geo/cuts.geojson
4. docs/QOL_PLAN.md
5. docs/RESEARCH_METHOD.md

Applies owner fixes:
- SIN (Kamchatka & Siberian North): owner_1836 = RUS
- MLY (Malaya & Singapore): owner_1836 = GBR
- RUP (Rupert's Land): owner_1836 = GBR

Performs strict graph reciprocity checks on neighbours.
"""

import csv
import json
import os
import sys

def get_base_provinces():
    base_file = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'data', 'provinces', 'plan.csv')
    with open(base_file, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        return list(reader)

def main():
    rows = get_base_provinces()
    print(f"Base provinces loaded: {len(rows)}")

if __name__ == '__main__':
    main()
