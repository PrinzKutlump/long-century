# Image batch B1 review (30 Nov 2026)

Ticket ASSETPLAN1 #398, ledger B82. Reviewer: Claude, from contact sheets of the owner's Flow zip (101 pictures). Codes: docs/IMAGE_PRODUCTION.md section 5.

Tool: Nano Banana Pro (Gemini 3 Pro Image) in Flow. Google's Cloud docs list model `gemini-3-pro-image` as GA (released 28 May 2026); only `gemini-3-pro-image-preview` was Preview. Status: conditional; the owner confirms Flow shows no "Preview" label before any file ships.

## Result
- Events (66): 52 candidates, 8 duplicates dropped, 6 redo or drop.
- Units (20): 7 candidates, 13 redo (paper card edges, white die-cut outlines, plinth, floating shadow).
- Portraits (15, invented roles): 15 candidates, 6 need the page edge cropped.
- No readable text or marks except e33 (TELEGRAM on paper) and e31 ("1923" stamp).

## Integration (owner 30 Nov 2026: through GPT/Codex)
1. Owner puts the accepted originals in a `t/` branch folder `assets/src/b1/` or sends the zip to Codex.
2. Codex (ticket #401, tools/img_prep.py): crop, strip plain background, resize to the sizes in docs/ASSETS.md, export WebP, write sha256.
3. Codex adds one record per file to docs/assets.json (kind AI, tool "Nano Banana Pro (Gemini 3 Pro Image) in Flow", prompt, created, reviewed_by claude) and a line to docs/ASSETS.md; CI checks the budget.
4. Claude reviews the PR against these verdicts. Pictures wire into the game through the event and unit tables, one ticket per picture family.

## Verdicts
| id | Flow file | sha256 (12) | verdict |
|---|---|---|---|
| ev00 | Army_camp_at_dawn_8b08854f.jpg | b3262be1f575 | candidate |
| ev01 | Artillery_batteries_overlooking_…_d2f8d964.jpg | f1778ad30dd1 | candidate |
| ev02 | Avenue_in_Lahore_with_tram_9533ada1.jpg | 09c248e29b5d | candidate |
| ev03 | Bankers_discussing_debts_in_Cons…_c57da0cd.jpg | 0194d3a239be | candidate |
| ev04 | Barges_and_wagons_pass_customs_2e0266c0.jpg | f6fe7252603a | candidate |
| ev05 | Boulevard_with_carriages_and_ped…_d60095ba.jpg | cd9aa40072d2 | candidate |
| ev06 | Caravanserai_trade_gate_in_Amritsar_2da54beb.jpg | 10a52e870197 | candidate |
| ev07 | Chartist_gathering_in_Manchester…_fb8206c4.jpg | 4c4354f99767 | candidate |
| ev08 | Citizens_build_Berlin_barricade_4530eb1d.jpg | e6216751273d | candidate |
| ev09 | City_skyline_and_airship_art_37ae8b43.jpg | 65b53f39586d | redo STYLE (art deco) |
| ev10 | Covered_wagons_crossing_river_d2eb2c49.jpg | fcee0b1155fd | candidate |
| ev11 | Covered_wagons_ford_river_c6bf1e14.jpg | e272db603b22 | drop duplicate |
| ev12 | Crowds_celebrate_on_waterfront_s…_68fb91ae.jpg | 760dcfc1e927 | candidate |
| ev13 | Crowds_outside_bank_in_rain_21f548be.jpg | cfb6cd0de083 | drop STYLE (flat vector) |
| ev14 | Crowds_outside_bank_in_rain_a78f09c5.jpg | 5fd10f29b2fa | candidate |
| ev15 | Depositors_crowd_closed_bank_cd508778.jpg | 532b68ca519d | candidate |
| ev16 | Depositors_crowd_outside_closed_…_6054c59a.jpg | f2b828ae788e | drop duplicate |
| ev17 | Diplomatic_camps_meet_by_river_640e7659.jpg | 39f1c7d2d52b | candidate |
| ev18 | Diplomats_sign_Belgian_neutralit…_c911c0d5.jpg | 227db0696ca5 | candidate |
| ev19 | Empty_congress_hall_with_table_f62ec740.jpg | 7c3575b947d2 | candidate |
| ev20 | Figures_looking_at_distant_ships_772ca192.jpg | 39b4500e85cd | candidate |
| ev21 | Grain_clippers_unload_corn_sacks_b18804de.jpg | 11638e3b8522 | candidate |
| ev22 | Granite_dam_holding_Nile_538fab71.jpg | 6d23a9da28f1 | candidate |
| ev23 | Imperial_port_city_chromolithograph_c722faa9.jpg | 9400ade874f0 | candidate |
| ev24 | Ironclad_warships_exchanging_fire_0db89a42.jpg | 7f3f8e7a61d4 | candidate |
| ev25 | Locomotive_crossing_stone_viaduct_134e5763.jpg | 166f0d719bab | candidate |
| ev26 | Merchants_in_iron-and-glass_mark…_ba79579e.jpg | ed8d6d866424 | candidate |
| ev27 | Miners_working_timber_sluices_e1828163.jpg | 0b935a65c31e | candidate |
| ev28 | Ottoman_officials_hear_imperial_…_57a2b0d7.jpg | 75dd03582f90 | candidate |
| ev29 | Ottoman_parliament_sits_in_chamber_27b04031.jpg | 7d3005d586d3 | candidate |
| ev30 | Ottoman_ships_anchored_off_Istanbul_08c007e7.jpg | 05c669e61f65 | candidate |
| ev31 | People_queuing_outside_German_shop_9463dfbc.jpg | 98bba0a2b93b | redo MARK+STYLE |
| ev32 | Princes_and_officers_proclaim_em…_233fcd8c.jpg | b226f8b83089 | candidate |
| ev33 | Prussian_officers_reading_telegr…_f269ed75.jpg | 6b05ee79fe50 | redo TEXT |
| ev34 | Sailing_harbour_at_dawn_8447e667.jpg | d1e28f73f1d5 | candidate |
| ev35 | Sandstone_ramparts_at_dusk_after…_0ae80adc.jpg | a5154083c678 | candidate |
| ev36 | Sandstone_ramparts_at_dusk_b35a5471.jpg | 7c7a3c122209 | drop duplicate |
| ev37 | Sikh_court_gathers_at_Lahore_bb37beec.jpg | 41e5fefb26d8 | candidate |
| ev38 | Sikh_infantry_and_artillery_drill_3f444d1b.jpg | 46fce9b7254d | candidate |
| ev39 | Statesman_study_at_night_26efd0a3.jpg | 785a049ce256 | candidate |
| ev40 | Steam_train_arriving_at_station_b5791c7c.jpg | 045cbb987a68 | candidate |
| ev41 | Steam_train_departs_Bombay_station_876ed073.jpg | 8727f34f36a8 | candidate |
| ev42 | Steam_train_emerges_from_tunnel_9e5ac389.jpg | 6e15ce4d0d34 | candidate |
| ev43 | Steam_train_on_heathland_df559095.jpg | b597a7969be7 | candidate |
| ev44 | Steam_train_on_pine_heathland_64e185e4.jpg | 6f4d9d8ba0e9 | drop duplicate |
| ev45 | Steamship_laying_transatlantic_t…_77e8367e.jpg | 5002bd55c547 | candidate |
| ev46 | Steamship_lays_transatlantic_tel…_9a9e595e.jpg | db01f8567fec | drop duplicate |
| ev47 | Steamships_load_wheat_at_Karachi_f877fc79.jpg | 7277d679af30 | candidate |
| ev48 | Steamships_navigating_the_Suez_C…_618095df.jpg | 021c47e63da3 | candidate |
| ev49 | Steelworks_in_Ruhr_glowing_dusk_159dd791.jpg | 5e1013385b05 | candidate |
| ev50 | Steelworks_in_the_Ruhr_glowing_5352f6f4.jpg | 40d4655fe058 | drop duplicate |
| ev51 | Stone_irrigation_headworks_in_Pu…_96d06c4d.jpg | cce67e4df6bd | candidate |
| ev52 | Suspension_bridge_spans_busy_river_77ee73a2.jpg | be0e7728539a | candidate |
| ev53 | Train_crosses_desert_near_station_aa80bf60.jpg | 5cfe23d0ca31 | candidate |
| ev54 | Train_crosses_desert_near_station_d64a0afd.jpg | e1d320e5eaef | drop duplicate |
| ev55 | Train_crosses_snowy_taiga_b3126106.jpg | 7d9de4c93ea8 | candidate |
| ev56 | Train_crossing_Taurus_mountains_…_c7b3d1a6.jpg | 5503f307cb74 | candidate |
| ev57 | Train_crossing_bridge_over_river_ed021b4e.jpg | 1f0416c09425 | candidate |
| ev58 | Train_crossing_railway_bridge_eb9b4677.jpg | 25189d76651d | drop duplicate |
| ev59 | Trains_at_railway_junction_fe93104d.jpg | ccd9faf39391 | candidate |
| ev60 | Visitors_inside_exhibition_palace_13589a95.jpg | 23b4c9994ccc | candidate |
| ev61 | Visitors_strolling_iron_lattice_…_debaa208.jpg | 62e101bab628 | candidate |
| ev62 | Warships_steam_through_sea_canal_ab3265c4.jpg | 81e58c55e40d | candidate |
| ev63 | Women_gather_outside_Parliament_7d9eace0.jpg | ae7a55ebfe18 | redo STYLE (photo-real) |
| ev64 | Women_gathering_outside_Parliament_e6cd048e.jpg | f7d66bc7cf4c | redo STYLE (photo-real) |
| ev65 | Workers_repairing_locomotive_in_…_4fbae115.jpg | de7f1c9827aa | candidate |
| un00 | British_cavalry_game_piece_engra…_402f68b6.jpg | f323be541afa | candidate |
| un01 | British_gunners_with_field_gun_2070fffb.jpg | 4235add52726 | candidate |
| un02 | British_infantrymen_marching_eng…_43fd42ab.jpg | 66f89db1a51c | redo STYLE (card, outline, base or shadow) |
| un03 | British_ship_game_piece_engraving_7da1a9ff.jpg | 947c41ae9f0b | candidate |
| un04 | Cavalry_game_piece_engraving_99c8489c.jpg | ac79b09e9d90 | redo STYLE (card, outline, base or shadow) |
| un05 | Gunners_beside_bronze_field_gun_592b3e97.jpg | 55846a6e0894 | redo STYLE (card, outline, base or shadow) |
| un06 | Gunners_with_artillery_piece_eng…_04c519ea.jpg | f71f4ad0fbcc | redo STYLE (card, outline, base or shadow) |
| un07 | Infantrymen_marching_on_ivory_ba…_cba4a41e.jpg | d5f40323ba04 | candidate |
| un08 | Ironclad_ship_engraving_ec3efab5.jpg | cba55a04477b | redo STYLE (card, outline, base or shadow) |
| un09 | Ottoman_cavalry_game_piece_engra…_ada6026e.jpg | a267e1a6fc2d | candidate |
| un10 | Ottoman_gunners_with_field_gun_0533f2e1.jpg | 182d9f2c5c1d | redo STYLE (card, outline, base or shadow) |
| un11 | Ottoman_infantry_game_piece_marc…_61ee4b33.jpg | a564774d9517 | redo STYLE (card, outline, base or shadow) |
| un12 | Ottoman_ship_game_piece_engraving_fc892465.jpg | 03fc00d48654 | candidate |
| un13 | Prussian_cavalry_game_piece_engr…_cc24030c.jpg | eee08401e437 | redo STYLE (card, outline, base or shadow) |
| un14 | Prussian_gunners_with_field_gun_303814b1.jpg | 6b4ec9a2577b | redo STYLE (card, outline, base or shadow) |
| un15 | Prussian_infantry_game_piece_mar…_bfbc16c7.jpg | 134257a7672b | redo STYLE (card, outline, base or shadow) |
| un16 | Prussian_ship_game_piece_8144729e.jpg | 9e7134499d0d | redo STYLE (card, outline, base or shadow) |
| un17 | Sikh_Empire_ship_game_piece_9dc16eff.jpg | 1b3b4d47dcf3 | redo STYLE (card, outline, base or shadow) |
| un18 | Sikh_cavalry_game_piece_engraving_e9d63ff6.jpg | 6af746e6fda0 | candidate |
| un19 | Sikh_infantrymen_marching_engraving_f71d85cf.jpg | 4abef803cc0c | redo STYLE (card, outline, base or shadow) |
| po00 | Admiral_portrait_in_sepia_ink_aa209f3a.jpg | 81dbe369d684 | candidate |
| po01 | Ottoman_finance_minister_portrait_7d21d6df.jpg | 4aadee504256 | candidate |
| po02 | Ottoman_general_portrait_engraving_80f4d13f.jpg | 5bea90e1b7d6 | candidate |
| po03 | Portrait_of_1840s_prime_minister_4383455e.jpg | 1e0b8bffe5a4 | candidate |
| po04 | Portrait_of_1850s_senator_00f4225d.jpg | d1c4633907f8 | candidate |
| po05 | Portrait_of_1870s_finance_minister_d9d9a45d.jpg | 8229abba48be | candidate, crop page edge |
| po06 | Portrait_of_1870s_industrialist_5985145a.jpg | ac5c47bc8ac0 | candidate |
| po07 | Portrait_of_1880s_industrialist_24e2fdef.jpg | 155d4c3e6850 | candidate, crop page edge |
| po08 | Portrait_of_Ottoman_grand_vizier_0e1e8ead.jpg | e8db8fcfbbb3 | candidate |
| po09 | Portrait_of_Prussian_general_66bb3520.jpg | a756228da09e | candidate, crop page edge |
| po10 | Portrait_of_Sikh_general_23b5b868.jpg | 8e199e540898 | candidate, crop page edge |
| po11 | Portrait_of_civic_leader_56393369.jpg | 51d22904ddb8 | candidate, crop page edge |
| po12 | Portrait_of_court_minister_dd11f52d.jpg | a5b0538a9a3e | candidate, crop page edge |
| po13 | Portrait_of_general_e1fa1bf7.jpg | e35dca9981b5 | candidate |
| po14 | Prussian_statesman_portrait_engr…_a08dd884.jpg | 857f97aec112 | candidate |
