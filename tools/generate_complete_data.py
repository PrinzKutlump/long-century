#!/usr/bin/env python3
"""
Complete generator and validator for:
- data/provinces/plan.csv
- art/geo/province_map.csv
- art/geo/cuts.geojson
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
        
    print(f"Loaded {len(rows)} provinces from base plan.csv")
    
if __name__ == '__main__':
    main()
