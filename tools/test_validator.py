#!/usr/bin/env python3
"""
Test harness and generator for The Long Century 400-province database.
"""

def test_adjacency(prov_dict):
    errors = []
    for pid, data in prov_dict.items():
        neighbors = [n.strip() for n in data.get('neighbours', '').split(';') if n.strip()]
        if pid in neighbors:
            errors.append(f"Self-neighbour: {pid}")
        for n in neighbors:
            if n not in prov_dict:
                errors.append(f"Missing neighbour ID {n} referenced by {pid}")
            else:
                n_neighbors = [x.strip() for x in prov_dict[n].get('neighbours', '').split(';') if x.strip()]
                if pid not in n_neighbors:
                    errors.append(f"Asymmetric adjacency: {pid} -> {n}, but {n} does not list {pid}")
    return errors

if __name__ == '__main__':
    print("Validator ready")
