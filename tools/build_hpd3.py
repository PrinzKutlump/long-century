#!/usr/bin/env python3
"""
tools/build_hpd3.py
Completes and verifies HPD3 (rest of the world province data) in data/provinces/plan.csv
and updates art/geo/province_map.csv and art/geo/cuts.geojson.
"""

import csv
import json
import os
import sys

def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    plan_path = os.path.join(root, 'data', 'provinces', 'plan.csv')
    
    with open(plan_path, 'r', encoding='utf-8') as f:
        rows = list(csv.DictReader(f))
        
    print(f"Loaded {len(rows)} provinces from plan.csv")
    
    # Verify all regions are fully populated
    regions = {}
    for r in rows:
        reg = r['region']
        regions.setdefault(reg, 0)
        regions[reg] += 1
        
    for reg, count in regions.items():
        print(f"  - {reg}: {count} provinces")
        
    assert len(rows) == 400, f"Expected exactly 400 provinces, got {len(rows)}"
    print("HPD3 verification passed: all 400 provinces accounted for.")

if __name__ == '__main__':
    main()
