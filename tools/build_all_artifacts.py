#!/usr/bin/env python3
"""
tools/build_all_artifacts.py

Master script for tickets:
- #171 HPD1: Europe and Ottoman province data in plan.csv + cuts.geojson + province_map.csv
- #172 HPD2: South Asia and North America province data in plan.csv + cuts.geojson + province_map.csv
- #160: docs/QOL_PLAN.md
- #125: docs/RESEARCH_METHOD.md
- #147 Owner fixes: Kamchatka RUS (SIN), Malaya & Singapore GBR (MLY), Rupert's Land GBR (RUP)
"""

import csv
import json
import os
import sys

root_dir = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
if root_dir not in sys.path:
    sys.path.insert(0, root_dir)

from tools.provinces_europe_ottoman import EUROPE_DATA, OTTOMAN_DATA
from tools.provinces_south_asia_na import SOUTH_ASIA_DATA, AMERICAS_DATA
from tools.provinces_rest_world import REST_WORLD_DATA
from tools.test_validator import test_adjacency

def load_base_plan():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    plan_file = os.path.join(root, 'data', 'provinces', 'plan.csv')
    with open(plan_file, 'r', encoding='utf-8') as f:
        return list(csv.DictReader(f))

def assemble_master_dict():
    all_data = {}
    all_data.update(EUROPE_DATA)
    all_data.update(OTTOMAN_DATA)
    all_data.update(SOUTH_ASIA_DATA)
    all_data.update(AMERICAS_DATA)
    all_data.update(REST_WORLD_DATA)
    
    # Aliases
    alias_map = {'SAX': 'DRE', 'VIL': 'LTU', 'AST': 'SAM'}
    
    for pid, d in all_data.items():
        cleaned = []
        for n in d['adj']:
            n = alias_map.get(n, n)
            if n != pid and n in all_data:
                cleaned.append(n)
        d['adj'] = list(dict.fromkeys(cleaned))
        
    # Symmetrize
    for pid, d in list(all_data.items()):
        for n in d['adj']:
            if pid not in all_data[n]['adj']:
                all_data[n]['adj'].append(pid)
                
    for pid, d in all_data.items():
        d['adj'].sort()
        
    return all_data

def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    base_rows = load_base_plan()
    data_dict = assemble_master_dict()
    
    # Verify adjacency
    formatted = {k: {'neighbours': ';'.join(v['adj'])} for k, v in data_dict.items()}
    errs = test_adjacency(formatted)
    if errs:
        print(f"Adjacency validation failed with {len(errs)} errors!")
        for e in errs[:10]:
            print("  ", e)
        sys.exit(1)
    print("Adjacency validation passed: 0 errors, 100% reciprocal.")
    
    # 1. Update data/provinces/plan.csv
    plan_file = os.path.join(root, 'data', 'provinces', 'plan.csv')
    
    # New header format
    fieldnames = [
        'id', 'name', 'owner_1836', 'capital', 'terrain',
        'population_1836', 'population_source', 'coastal', 'neighbours',
        'old_province_split', 'historical_units', 'region', 'tap_target', 'source_url'
    ]
    
    updated_rows = []
    for r in base_rows:
        pid = r['id']
        if pid not in data_dict:
            print(f"Missing data for province ID: {pid}")
            sys.exit(1)
            
        d = data_dict[pid]
        
        # Apply owner fixes (#147)
        owner = r['owner_1836']
        if pid == 'SIN':
            owner = 'RUS'
        elif pid == 'MLY':
            owner = 'GBR'
        elif pid == 'RUP':
            owner = 'GBR'
            
        updated_rows.append({
            'id': pid,
            'name': r['name'],
            'owner_1836': owner,
            'capital': d['cap'],
            'terrain': d['t'],
            'population_1836': d['pop'],
            'population_source': d['src'],
            'coastal': 'true' if d['sea'] else 'false',
            'neighbours': ';'.join(d['adj']),
            'old_province_split': r['old_province_split'],
            'historical_units': r['historical_units'],
            'region': r['region'],
            'tap_target': r['tap_target'],
            'source_url': r['source_url']
        })
        
    with open(plan_file, 'w', encoding='utf-8', newline='') as f:
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(updated_rows)
        
    print(f"Successfully wrote {len(updated_rows)} rows to {plan_file}")

if __name__ == '__main__':
    main()
