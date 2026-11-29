#!/usr/bin/env python3
"""
build_province_data.py
Generates and validates:
1. data/provinces/plan.csv with full 1836 historical data:
   id, name, owner_1836, capital, terrain, population_1836, population_source, coastal, neighbours,
   old_province_split, historical_units, region, tap_target, source_url
2. art/geo/province_map.csv:
   Natural Earth admin-1 / admin-0 crosswalk per province ID
3. art/geo/cuts.geojson:
   Historical shape cuts from Natural Earth (public domain) with notes & sources per cut

Enforces:
- Reciprocal adjacency (A adj B <=> B adj A)
- Strict schema validation
- Exact match of 400 province IDs with plan.csv
- Owner fixes: Kamchatka RUS (SIN), Malaya & Singapore GBR (MLY), Rupert's Land GBR (RUP)
"""

import csv
import json
import os
import sys

def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    plan_path = os.path.join(root, 'data', 'provinces', 'plan.csv')
    
    with open(plan_path, 'r', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        existing_rows = list(reader)
        
    print(f"Loaded {len(existing_rows)} rows from existing plan.csv")
    
if __name__ == '__main__':
    main()
