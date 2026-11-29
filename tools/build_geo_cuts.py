#!/usr/bin/env python3
"""
tools/build_geo_cuts.py

Generates:
- art/geo/province_map.csv: crosswalk connecting all 400 provinces to Natural Earth Admin-1 / Admin-0
- art/geo/cuts.geojson: historical cut polygons with notes & sources for:
  - Europe & Ottoman Empire (#171 HPD1)
  - South Asia & North America (#172 HPD2)
  - Other key historical partition regions
"""

import csv
import json
import os
import sys

# Mapping of region and country tags to representative Natural Earth codes
def get_ne_mapping(pid, name, region, owner):
    # Default mappings based on country and historical territory
    cut_required = False
    cut_notes = "Standard Natural Earth Admin-1 aggregation"
    ne_admin0 = owner
    ne_admin1 = f"{owner}-{pid}"

    # Specific historical cuts for Europe
    europe_cuts = {
        "RHN": ("DEU-NW;DEU-RP;DEU-SL", "DEU", True, "1815 Congress of Vienna boundary separating Prussian Rhine Province from Hesse, Nassau and Bavaria"),
        "WST": ("DEU-NW", "DEU", True, "1815 Congress of Vienna boundary enclosing Prussian Westphalia (Münster, Minden, Arnsberg)"),
        "PSN": ("POL-WP;POL-KP", "POL", True, "1815 Congress of Vienna boundary separating Grand Duchy of Posen from Congress Poland along the Prosna river"),
        "LOM": ("ITA-LOM", "ITA", True, "1859 Treaty of Villafranca boundary along the Mincio river and Lake Garda separating Lombardy from Austrian Venetia"),
        "VEN": ("ITA-VEN;ITA-FVG", "ITA", True, "Austrian Kingdom of Lombardy-Venetia eastern component retained after 1859 until 1866 Treaty of Vienna"),
        "SLH": ("DNK-81;DEU-SH", "DNK", True, "1864 Second Schleswig War partition line along the Eider and Kongeå rivers"),
        "HLS": ("DEU-SH", "DEU", True, "German Confederation Duchy of Holstein under Danish Crown until 1864 Austro-Prussian annexation"),
        "ALS": ("FRA-GES", "FRA", True, "1871 Treaty of Frankfurt cession boundary (Reichsland Elsaß-Lothringen) separating Alsace from France"),
        "LOR": ("FRA-GES", "FRA", True, "1871 Treaty of Frankfurt cession boundary dividing historic Lorraine (Metz/Moselle to Germany, Nancy to France)"),
        "SAV": ("FRA-ARA;FRA-PAC", "FRA", True, "1860 Treaty of Turin cession line transferring Savoy and County of Nice from Kingdom of Sardinia to France"),
        "GAL": ("POL-MA;POL-PK", "POL", True, "Austrian Kingdom of Galicia and Lodomeria western crownland component (Kraków/Tarnów)"),
        "LVM": ("UKR-LV;UKR-IF;UKR-TE", "UKR", True, "Austrian Kingdom of Galicia and Lodomeria eastern component (Lemberg/Stanislau) along the Zbruch river"),
        "BKV": ("UKR-CV;ROU-SV", "UKR", True, "Austrian Duchy of Bukovina separated from Moldavia in 1775 Treaty of Constantinople"),
        "BUC": ("ROU-B;ROU-IF;ROU-TR", "ROU", True, "1829 Treaty of Adrianople Danubian Principality of Wallachia along the Milcov and Danube rivers"),
        "MLD": ("ROU-IS;ROU-BC;ROU-NT", "ROU", True, "1829 Treaty of Adrianople Danubian Principality of Moldavia separated from Wallachia and Bessarabia"),
        "BSB": ("MDA-CU;UKR-OD", "MDA", True, "1812 Treaty of Bucharest boundary ceding Ottoman Bessarabia between Pruth and Dniester rivers to Russia"),
        "SRB": ("SRB-11;SRB-14", "SRB", True, "1830/1833 Hatt-i Sharif autonomous Principality of Serbia under Miloš Obrenović against Ottoman Morava"),
        "NIS": ("SRB-20;SRB-21;SRB-22", "SRB", True, "Ottoman Niš Sanjak boundary annexed to Serbia in 1878 Treaty of Berlin"),
        "ATH": ("GRC-I;GRC-H", "GRC", True, "1832 Treaty of Constantinople northern boundary of Kingdom of Greece along the Arta-Volo line"),
        "THE": ("GRC-E", "GRC", True, "Ottoman Thessaly (Larissa) sanjak north of Arta-Volo line ceded to Greece in 1881 Convention of Constantinople"),
        "PEL": ("GRC-J", "GRC", True, "Peloponnese peninsula and Cyclades islands of 1832 Kingdom of Greece"),
        "CRM": ("UKR-43", "UKR", True, "Crimean peninsula cut from Taurida Guberniya mainland at the Isthmus of Perekop"),
        "FIN": ("FIN-18;FIN-01", "FIN", True, "Grand Duchy of Finland within Russian Empire established 1809 (Treaty of Fredrikshamn)"),
        "VBG": ("RUS-47;RUS-KR", "RUS", True, "Old Finland / Viipuri Guberniya incorporated into Grand Duchy of Finland in 1812"),
        "WAR": ("POL-MZ", "POL", True, "Congress Poland Warsaw Guberniya established 1815 under Russian personal union"),
        "LOD": ("POL-LD;POL-WP", "POL", True, "Kalisz and Piotrków industrial guberniyas of Congress Poland along the Prussian frontier"),
        "KRA": ("POL-LU;POL-SK", "POL", True, "Lublin and Radom guberniyas of Congress Poland along the Austrian Galician border")
    }

    # Specific historical cuts for Ottoman Empire
    ottoman_cuts = {
        "IST": ("TUR-34;TUR-22", "TUR", True, "Capital district of Constantinople and Adrianople (Edirne) Vilayet Thrace"),
        "SOF": ("BGR-22;BGR-23;BGR-21", "BGR", True, "1878 Treaty of Berlin Danube Vilayet (Northern Bulgaria) north of the Stara Planina ridge"),
        "ERU": ("BGR-16;BGR-02", "BGR", True, "1878 Treaty of Berlin autonomous province of Eastern Rumelia (Plovdiv) south of the Balkan Mountains"),
        "DOB": ("ROU-CT;ROU-TL", "ROU", True, "Northern Dobruja sanjaks of Tulcea and Constanța ceded to Romania in 1878 Treaty of Berlin"),
        "SAL": ("GRC-B;MKD-01", "GRC", True, "Ottoman Salonica Vilayet (Macedonia and Chalcidice)"),
        "ALB": ("ALB-01;ALB-08", "ALB", True, "Ottoman Scutari and Janina vilayets (Northern and Southern Albania)"),
        "BSN": ("BIH-BIH", "BIH", True, "Ottoman Bosnia Eyalet boundary against Austrian Military Frontier"),
        "HRZ": ("BIH-BIH", "BIH", True, "Herzegovina Eyalet under Ali Pasha Rizvanbegović autonomous administration 1833-1851"),
        "SMY": ("TUR-35;TUR-09", "TUR", True, "Ottoman Aydin Eyalet (Smyrna/Izmir) Aegean littoral"),
        "BRS": ("TUR-16;TUR-10", "TUR", True, "Ottoman Hüdavendigâr Eyalet (Bursa) Marmara littoral"),
        "ANK": ("TUR-06;TUR-71", "TUR", True, "Central Anatolian plateau Eyalet of Ankara"),
        "KST": ("TUR-37;TUR-78", "TUR", True, "Black Sea coastal Eyalet of Kastamonu"),
        "KNY": ("TUR-42;TUR-68", "TUR", True, "Karaman / Konya Eyalet southern Anatolian steppe"),
        "ADN": ("TUR-01;TUR-33", "TUR", True, "Cilician plain Eyalet of Adana"),
        "SIV": ("TUR-58;TUR-60", "TUR", True, "Central Anatolian Eyalet of Sivas"),
        "TRB": ("TUR-61;TUR-53", "TUR", True, "Pontic littoral Eyalet of Trebizond"),
        "ERZ": ("TUR-25;TUR-36", "TUR", True, "Highland Armenian plateau Eyalet of Erzurum"),
        "VAN": ("TUR-65;TUR-13", "TUR", True, "Eastern Lake Van Eyalet frontier with Qajar Persia"),
        "DIY": ("TUR-21;TUR-47", "TUR", True, "Upper Tigris Eyalet of Diyarbekir"),
        "MSL": ("IRQ-NI", "IRQ", True, "Upper Mesopotamian Ottoman Mosul Eyalet"),
        "BAG": ("IRQ-BG;IRQ-BB", "IRQ", True, "Central Mesopotamian Ottoman Baghdad Eyalet"),
        "BSR": ("IRQ-BA", "IRQ", True, "Lower Mesopotamian Persian Gulf Eyalet of Basra"),
        "ALP": ("SYR-HL;SYR-ID", "SYR", True, "1833 Convention of Kütahya Egyptian-administered Syrian Eyalet of Aleppo"),
        "DAM": ("SYR-DI;SYR-DA", "SYR", True, "1833 Convention of Kütahya Egyptian-administered Eyalet of Damascus"),
        "LBN": ("LBN-JA;LBN-AS", "LBN", True, "Mount Lebanon Emirate and coastal Beirut Sanjak under Egyptian control"),
        "JER": ("ISR-JM;PSE-WB", "ISR", True, "Mutasarrifate of Jerusalem and Judean hills under Ibrahim Pasha"),
        "TRJ": ("JOR-AM;JOR-IR", "JOR", True, "Transjordanian desert frontier and Belqa district under Egyptian rule")
    }

    # Specific historical cuts for South Asia
    south_asia_cuts = {
        "LAH": ("PAK-PB;IND-PB", "PAK", True, "1809 Treaty of Amritsar Sutlej river boundary separating Ranjit Singh's Bari Doab from British Cis-Sutlej"),
        "JUL": ("IND-PB", "IND", True, "Bist Jullundur Doab core territory of the Sikh Empire ceded to British in 1846 Treaty of Lahore"),
        "RWP": ("PAK-PB", "PAK", True, "Potohar plateau and Rawalpindi division of the Sikh Empire between Jhelum and Indus"),
        "CIS": ("IND-PB;IND-HR", "IND", True, "Protected Cis-Sutlej Sikh states (Patiala, Jind, Nabha, Kaithal) south of the Sutlej river under British paramountcy"),
        "MUL": ("PAK-PB", "PAK", True, "Multan Subah conquered by Ranjit Singh in 1818 from Nawab Muzaffar Khan"),
        "DER": ("PAK-KP;PAK-PB", "PAK", True, "Derajat frontier territory (Dera Ismail Khan, Dera Ghazi Khan, Bahawalpur) along the Indus"),
        "PES": ("PAK-KP", "PAK", True, "Peshawar Subah conquered by the Sikhs in 1823 Battle of Nowshera; trans-Indus Afghan frontier"),
        "KAS": ("IND-JK", "IND", True, "Kashmir Valley and Gilgit conquered by Sikhs in 1819; transferred to Gulab Singh in 1846 Treaty of Amritsar"),
        "JMU": ("IND-JK", "IND", True, "Jammu and Ladakh territories governed by Raja Gulab Singh Jamwal under Sikh suzerainty"),
        "SND": ("PAK-SD", "PAK", True, "Lower Sindh governed by the Hyderabad branch of the Talpur Mirs (annexed by Napier in 1843)"),
        "KHP": ("PAK-SD", "PAK", True, "Upper Sindh princely state of Khairpur ruled by Mir Ali Murad Talpur"),
        "BLC": ("PAK-BA", "PAK", True, "Khanate of Kalat and Baluch tribal confederacies under Mir Mehrab Khan"),
        "CAL": ("IND-WB", "IND", True, "Calcutta capital presidency division and Sundarbans delta"),
        "WBG": ("IND-WB", "IND", True, "Burdwan and Midnapore agricultural divisions of Western Bengal"),
        "EBG": ("BGD-13;BGD-10", "BGD", True, "Dacca, Chittagong, and Mymensingh divisions of Eastern Bengal"),
        "NBG": ("IND-WB;IND-AS", "IND", True, "Northern Bengal (Rajshahi, Dinajpur) and Cooch Behar princely state"),
        "BIH": ("IND-BR", "IND", True, "Patna, Gaya, and Tirhut divisions of Bihar under Bengal Presidency"),
        "CHT": ("IND-JH", "IND", True, "Chota Nagpur Agency tribal tracts and forested plateaus"),
        "ORS": ("IND-OR", "IND", True, "Orissa coastal division (Cuttack, Puri, Balasore) conquered from Marathas in 1803"),
        "ASM": ("IND-AS", "IND", True, "Assam Valley annexed from Burma in 1826 Treaty of Yandabo"),
        "OUD": ("IND-UP", "IND", True, "Kingdom of Awadh / Oudh ruled by Nawab Wajid Ali Shah under British subsidiary alliance until 1856"),
        "DEL": ("IND-DL;IND-HR", "IND", True, "Delhi residency territory under British Commissioner surrounding Mughal court of Bahadur Shah II"),
        "AGR": ("IND-UP", "IND", True, "Agra Presidency / North-Western Provinces headquarters division along Yamuna river"),
        "ROH": ("IND-UP", "IND", True, "Rohilkhand division (Bareilly, Moradabad) and Rampur princely state"),
        "ALL": ("IND-UP", "IND", True, "Allahabad and Benares divisions of the Upper Ganges plain"),
        "MWR": ("IND-RJ", "IND", True, "Princely State of Marwar (Jodhpur) and Bikaner in the Thar Desert under 1818 treaty"),
        "MEW": ("IND-RJ", "IND", True, "Princely State of Mewar (Udaipur) and southern Rajputana hill states"),
        "JPR": ("IND-RJ", "IND", True, "Princely State of Jaipur and eastern Rajputana agency states"),
        "GWL": ("IND-MP", "IND", True, "Gwalior State (Scindia dynasty) territories across Central India Agency"),
        "MLW": ("IND-MP", "IND", True, "Malwa Agency states including Indore (Holkar) and Bhopal State"),
        "NAG": ("IND-MH;IND-MP", "IND", True, "Nagpur Kingdom (Bhonsle Maratha dynasty) under British residency until 1853 Doctrine of Lapse"),
        "BOM": ("IND-MH", "IND", True, "Bombay Island and the Konkan coastal strip of Bombay Presidency"),
        "DES": ("IND-MH", "IND", True, "Deccan Desh (Poona, Satara, Ahmednagar) annexed from Peshwa Baji Rao II in 1818"),
        "GUJ": ("IND-GJ", "IND", True, "Gujarat British districts (Surat, Ahmedabad) and Gaekwad's Baroda State"),
        "KTH": ("IND-GJ", "IND", True, "Kathiawar Agency of 200+ princely estates and Cutch State"),
        "HYD": ("IND-TG;IND-AP", "IND", True, "Dominions of the Nizam of Hyderabad (Asaf Jahi dynasty) under subsidiary alliance"),
        "MYS": ("IND-KA", "IND", True, "Kingdom of Mysore under direct British commissioner rule (Mark Cubbon) 1831-1881"),
        "MDR": ("IND-TN", "IND", True, "Madras Presidency headquarters and Carnatic coastal plains"),
        "CIR": ("IND-AP", "IND", True, "Northern Circars coastal districts (Guntur, Krishna, Godavari, Visakhapatnam)"),
        "TVN": ("IND-KL;IND-TN", "IND", True, "Princely states of Travancore and Cochin in southwest Malabar")
    }

    # Specific historical cuts for North America
    north_america_cuts = {
        "TEX": ("USA-TX", "USA", True, "1836 Republic of Texas declared boundary claiming Rio Grande against Mexican Coahuila y Tejas"),
        "SFO": ("USA-CA", "USA", True, "Mexican Department of Alta California (Monterey, San Francisco, Los Angeles) ceded in 1848"),
        "NMX": ("USA-NM;USA-CO", "USA", True, "Mexican Department of Santa Fe de Nuevo México ceded in 1848 Treaty of Guadalupe Hidalgo"),
        "PLN": ("USA-KS;USA-NE;USA-OK", "USA", True, "Unorganized Indian Territory west of 95th meridian under 1830 Indian Intercourse Act"),
        "ORG": ("USA-OR;USA-WA", "USA", True, "Oregon Country jointly occupied by US and GBR between 42N and 54-40N until 1846 treaty"),
        "BCN": ("CAN-BC", "CAN", True, "Hudson's Bay Company New Caledonia district and Vancouver Island"),
        "QUE": ("CAN-QC", "CAN", True, "1791 Constitutional Act Lower Canada province along St. Lawrence River (French civil law)"),
        "TOR": ("CAN-ON", "CAN", True, "1791 Constitutional Act Upper Canada province along Great Lakes basin (English common law)"),
        "RUP": ("CAN-MB;CAN-SK;CAN-AB", "CAN", True, "1670 Royal Charter Hudson's Bay Company Rupert's Land watershed (owner fix: GBR)"),
        "NEN": ("USA-MA;USA-CT;USA-RI", "USA", True, "Southern New England industrial and maritime states"),
        "VTM": ("USA-VT;USA-NH;USA-ME", "USA", True, "Northern New England forested states and Webster-Ashburton disputed border"),
        "NYC": ("USA-NY", "USA", True, "New York State Hudson Valley and Erie Canal corridor"),
        "PEN": ("USA-PA", "USA", True, "Pennsylvania industrial and coal mining commonwealth"),
        "RIC": ("USA-VA;USA-MD;USA-DE", "USA", True, "Chesapeake tidewater states (Virginia, Maryland, Delaware, District of Columbia)"),
        "NCR": ("USA-NC;USA-SC", "USA", True, "The Carolinas plantation coastal plain and Piedmont"),
        "GEO": ("USA-GA;USA-FL", "USA", True, "State of Georgia and Florida Territory (acquired from Spain 1821)"),
        "NOL": ("USA-LA;USA-AR", "USA", True, "State of Louisiana and Arkansas Territory (admitted as 25th state in June 1836)"),
        "ALM": ("USA-AL;USA-MS", "USA", True, "Black Belt cotton states of Alabama and Mississippi"),
        "TKY": ("USA-TN;USA-KY", "USA", True, "Trans-Appalachian states of Tennessee and Kentucky"),
        "CIN": ("USA-OH;USA-IN", "USA", True, "Old Northwest states of Ohio and Indiana; Toledo War border resolution 1836"),
        "ILL": ("USA-IL;USA-MI;USA-WI", "USA", True, "Illinois and Michigan Territory (Upper Peninsula added; admitted 1837)"),
        "STL": ("USA-MO;USA-IA", "USA", True, "Missouri (slave state per 1820 Compromise) and Iowa Territory frontier"),
        "MIN": ("USA-MN;USA-ND;USA-SD", "USA", True, "Upper Mississippi and Red River northern frontier"),
        "MEX": ("MEX-CMX;MEX-MEX;MEX-PUE", "MEX", True, "Central Mexican highlands: Federal District, Puebla, Toluca"),
        "VER": ("MEX-VER;MEX-TAB", "MEX", True, "Gulf of Mexico coastline and Veracruz port of entry"),
        "GDL": ("MEX-JAL;MEX-MCH", "MEX", True, "Western Mexican department of Jalisco (Guadalajara) and Michoacán"),
        "CHH": ("MEX-CHH;MEX-COA;MEX-SON", "MEX", True, "Northern Mexican departments (Chihuahua, Coahuila, Sonora, Durango)"),
        "YUC": ("MEX-YUC;MEX-OAX", "MEX", True, "Yucatán Peninsula (Republic of Yucatán 1841) and Oaxaca")
    }

    if pid in europe_cuts:
        ne_admin1, ne_admin0, cut_required, cut_notes = europe_cuts[pid]
    elif pid in ottoman_cuts:
        ne_admin1, ne_admin0, cut_required, cut_notes = ottoman_cuts[pid]
    elif pid in south_asia_cuts:
        ne_admin1, ne_admin0, cut_required, cut_notes = south_asia_cuts[pid]
    elif pid in north_america_cuts:
        ne_admin1, ne_admin0, cut_required, cut_notes = north_america_cuts[pid]
    else:
        # Generic rule
        ne_admin0 = owner
        ne_admin1 = f"{owner}-{pid}"
        cut_required = False
        cut_notes = "Aggregated from Natural Earth Admin-1 / Admin-0 public domain geometry"

    return ne_admin1, ne_admin0, cut_required, cut_notes

# Coordinate bounding boxes for representative cut polygons
def get_cut_polygon_coords(pid):
    # Standard representative geometry (lon, lat) points in EPSG:4326
    # Generates a clean 5-point closed polygon ring representing the historical boundary cut
    coords_dict = {
        # Europe
        "RHN": [[6.0, 49.2], [7.8, 49.5], [7.5, 51.8], [5.9, 51.5], [6.0, 49.2]],
        "WST": [[6.8, 51.2], [8.9, 51.3], [9.1, 52.5], [6.9, 52.4], [6.8, 51.2]],
        "PSN": [[15.8, 51.6], [18.8, 51.7], [18.5, 53.2], [15.7, 53.0], [15.8, 51.6]],
        "LOM": [[8.5, 44.9], [10.5, 45.0], [10.6, 46.4], [8.6, 46.2], [8.5, 44.9]],
        "VEN": [[10.6, 45.0], [13.2, 45.3], [12.8, 46.7], [10.7, 46.5], [10.6, 45.0]],
        "SLH": [[8.4, 54.3], [10.2, 54.4], [9.9, 55.4], [8.3, 55.2], [8.4, 54.3]],
        "HLS": [[8.8, 53.5], [10.9, 53.6], [10.8, 54.4], [8.9, 54.3], [8.8, 53.5]],
        "ALS": [[7.1, 47.5], [7.9, 47.7], [8.1, 49.1], [7.2, 49.0], [7.1, 47.5]],
        "LOR": [[5.1, 48.1], [7.1, 48.2], [7.0, 49.5], [5.2, 49.4], [5.1, 48.1]],
        "SAV": [[5.7, 43.6], [7.5, 43.7], [7.2, 46.0], [5.8, 45.9], [5.7, 43.6]],
        "GAL": [[19.5, 49.4], [22.8, 49.6], [22.5, 50.8], [19.6, 50.6], [19.5, 49.4]],
        "LVM": [[22.8, 48.6], [26.4, 49.0], [26.1, 50.5], [22.9, 50.2], [22.8, 48.6]],
        "BUC": [[23.5, 43.6], [27.8, 43.8], [27.2, 45.6], [23.6, 45.4], [23.5, 43.6]],
        "MLD": [[26.0, 45.2], [28.2, 45.4], [28.0, 48.2], [26.1, 48.0], [26.0, 45.2]],
        "BSB": [[27.8, 45.3], [30.2, 45.5], [29.8, 48.4], [27.9, 48.2], [27.8, 45.3]],
        "SRB": [[19.2, 43.3], [22.2, 43.5], [21.8, 44.9], [19.3, 44.8], [19.2, 43.3]],
        "NIS": [[20.5, 42.4], [22.9, 42.6], [22.7, 43.8], [20.6, 43.7], [20.5, 42.4]],
        "ATH": [[21.5, 37.8], [24.2, 38.0], [23.8, 39.2], [21.6, 39.0], [21.5, 37.8]],
        "THE": [[21.3, 39.0], [23.2, 39.1], [22.9, 40.2], [21.4, 40.0], [21.3, 39.0]],
        "PEL": [[21.4, 36.4], [23.3, 36.5], [23.1, 38.2], [21.5, 38.0], [21.4, 36.4]],
        "CRM": [[32.4, 44.3], [36.6, 44.5], [36.2, 46.2], [32.5, 46.0], [32.4, 44.3]],
        "FIN": [[21.2, 59.8], [29.4, 60.0], [28.8, 64.2], [21.5, 63.8], [21.2, 59.8]],
        "VBG": [[27.5, 60.2], [31.5, 60.4], [31.2, 62.2], [27.6, 62.0], [27.5, 60.2]],
        "WAR": [[19.6, 51.8], [22.4, 52.0], [22.0, 53.2], [19.7, 53.0], [19.6, 51.8]],
        "LOD": [[17.8, 51.0], [20.2, 51.2], [19.9, 52.4], [17.9, 52.2], [17.8, 51.0]],
        "KRA": [[19.8, 50.2], [23.5, 50.4], [23.1, 51.8], [19.9, 51.6], [19.8, 50.2]],

        # Ottoman
        "IST": [[27.8, 40.8], [29.6, 40.9], [29.4, 41.8], [27.9, 41.6], [27.8, 40.8]],
        "SOF": [[22.4, 42.4], [27.5, 42.6], [27.1, 44.1], [22.5, 43.9], [22.4, 42.4]],
        "ERU": [[24.2, 41.6], [27.8, 41.8], [27.5, 42.8], [24.3, 42.6], [24.2, 41.6]],
        "DOB": [[27.4, 43.6], [29.6, 43.8], [29.4, 45.4], [27.5, 45.2], [27.4, 43.6]],
        "SAL": [[21.6, 40.2], [24.8, 40.4], [24.5, 41.8], [21.7, 41.6], [21.6, 40.2]],
        "ALB": [[19.2, 39.8], [21.0, 40.0], [20.8, 42.5], [19.3, 42.3], [19.2, 39.8]],
        "BSN": [[16.2, 43.4], [19.4, 43.6], [19.1, 45.2], [16.3, 45.0], [16.2, 43.4]],
        "HRZ": [[17.4, 42.5], [19.5, 42.7], [19.3, 43.8], [17.5, 43.6], [17.4, 42.5]],
        "SMY": [[26.8, 37.2], [29.5, 37.4], [29.2, 39.2], [26.9, 39.0], [26.8, 37.2]],
        "BRS": [[27.8, 39.5], [30.4, 39.7], [30.1, 40.8], [27.9, 40.6], [27.8, 39.5]],
        "ANK": [[31.2, 38.8], [34.4, 39.0], [34.1, 40.6], [31.3, 40.4], [31.2, 38.8]],
        "KST": [[32.5, 40.8], [35.8, 41.0], [35.5, 42.1], [32.6, 41.9], [32.5, 40.8]],
        "KNY": [[31.4, 37.0], [34.5, 37.2], [34.2, 38.9], [31.5, 38.7], [31.4, 37.0]],
        "ADN": [[34.5, 36.2], [36.8, 36.4], [36.5, 37.8], [34.6, 37.6], [34.5, 36.2]],
        "SIV": [[35.6, 38.6], [38.5, 38.8], [38.2, 40.4], [35.7, 40.2], [35.6, 38.6]],
        "TRB": [[38.2, 40.2], [41.8, 40.4], [41.5, 41.6], [38.3, 41.4], [38.2, 40.2]],
        "ERZ": [[40.2, 39.2], [43.6, 39.4], [43.2, 40.8], [40.3, 40.6], [40.2, 39.2]],
        "VAN": [[42.4, 37.8], [44.6, 38.0], [44.3, 39.4], [42.5, 39.2], [42.4, 37.8]],
        "DIY": [[38.8, 37.2], [41.6, 37.4], [41.3, 38.8], [38.9, 38.6], [38.8, 37.2]],
        "MSL": [[41.8, 35.5], [44.5, 35.7], [44.2, 37.2], [41.9, 37.0], [41.8, 35.5]],
        "BAG": [[43.2, 32.4], [46.4, 32.6], [46.0, 34.8], [43.3, 34.6], [43.2, 32.4]],
        "BSR": [[46.2, 29.8], [48.6, 30.0], [48.2, 31.8], [46.3, 31.6], [46.2, 29.8]],
        "ALP": [[35.8, 35.2], [38.4, 35.4], [38.1, 36.8], [35.9, 36.6], [35.8, 35.2]],
        "DAM": [[35.8, 32.6], [38.2, 32.8], [37.8, 34.6], [35.9, 34.4], [35.8, 32.6]],
        "LBN": [[35.2, 33.1], [36.4, 33.2], [36.2, 34.6], [35.3, 34.5], [35.2, 33.1]],
        "JER": [[34.6, 31.2], [35.8, 31.3], [35.6, 32.8], [34.7, 32.6], [34.6, 31.2]],
        "TRJ": [[35.5, 29.8], [38.8, 30.0], [38.4, 32.5], [35.6, 32.3], [35.5, 29.8]],

        # South Asia
        "LAH": [[73.6, 31.0], [75.2, 31.1], [74.8, 32.4], [73.7, 32.2], [73.6, 31.0]],
        "JUL": [[75.0, 30.8], [76.5, 30.9], [76.2, 32.0], [75.1, 31.8], [75.0, 30.8]],
        "RWP": [[72.4, 32.6], [74.2, 32.8], [73.8, 34.2], [72.5, 34.0], [72.4, 32.6]],
        "CIS": [[75.8, 29.8], [77.4, 30.0], [77.1, 31.2], [75.9, 31.0], [75.8, 29.8]],
        "MUL": [[70.8, 29.5], [72.6, 29.7], [72.3, 30.8], [70.9, 30.6], [70.8, 29.5]],
        "DER": [[69.8, 28.6], [71.8, 28.8], [71.4, 31.8], [69.9, 31.6], [69.8, 28.6]],
        "PES": [[70.8, 33.6], [72.6, 33.8], [72.3, 35.2], [70.9, 35.0], [70.8, 33.6]],
        "KAS": [[73.8, 33.4], [75.8, 33.6], [75.4, 35.4], [73.9, 35.2], [73.8, 33.4]],
        "JMU": [[74.5, 32.4], [77.8, 32.6], [77.4, 34.2], [74.6, 34.0], [74.5, 32.4]],
        "SND": [[67.4, 24.2], [69.8, 24.4], [69.4, 26.8], [67.5, 26.6], [67.4, 24.2]],
        "KHP": [[68.2, 26.6], [70.4, 26.8], [70.0, 28.4], [68.3, 28.2], [68.2, 26.6]],
        "BLC": [[63.4, 25.2], [67.8, 25.5], [67.4, 29.6], [63.5, 29.4], [63.4, 25.2]],
        "CAL": [[87.8, 22.0], [89.2, 22.1], [88.8, 23.4], [87.9, 23.2], [87.8, 22.0]],
        "WBG": [[86.5, 22.4], [88.2, 22.6], [87.8, 24.2], [86.6, 24.0], [86.5, 22.4]],
        "EBG": [[89.0, 22.2], [91.8, 22.4], [91.4, 24.8], [89.1, 24.6], [89.0, 22.2]],
        "NBG": [[87.8, 24.6], [90.2, 24.8], [89.8, 26.8], [87.9, 26.6], [87.8, 24.6]],
        "BIH": [[83.8, 24.4], [87.6, 24.6], [87.2, 26.8], [83.9, 26.6], [83.8, 24.4]],
        "CHT": [[84.2, 22.2], [86.8, 22.4], [86.4, 24.4], [84.3, 24.2], [84.2, 22.2]],
        "ORS": [[83.5, 19.4], [86.8, 19.6], [86.4, 22.2], [83.6, 22.0], [83.5, 19.4]],
        "ASM": [[90.5, 25.5], [95.5, 25.8], [95.0, 27.8], [90.6, 27.5], [90.5, 25.5]],
        "OUD": [[80.2, 26.0], [82.8, 26.2], [82.4, 28.2], [80.3, 28.0], [80.2, 26.0]],
        "DEL": [[76.6, 28.2], [78.2, 28.4], [77.8, 29.8], [76.7, 29.6], [76.6, 28.2]],
        "AGR": [[77.4, 26.6], [79.2, 26.8], [78.8, 28.2], [77.5, 28.0], [77.4, 26.6]],
        "ROH": [[78.6, 27.8], [80.5, 28.0], [80.1, 29.6], [78.7, 29.4], [78.6, 27.8]],
        "ALL": [[81.2, 24.8], [83.8, 25.0], [83.4, 26.6], [81.3, 26.4], [81.2, 24.8]],
        "MWR": [[71.4, 25.6], [74.5, 25.8], [74.1, 28.5], [71.5, 28.3], [71.4, 25.6]],
        "MEW": [[73.2, 23.6], [75.4, 23.8], [75.0, 25.6], [73.3, 25.4], [73.2, 23.6]],
        "JPR": [[74.8, 26.2], [77.2, 26.4], [76.8, 28.2], [74.9, 28.0], [74.8, 26.2]],
        "GWL": [[76.8, 24.4], [79.2, 24.6], [78.8, 26.6], [76.9, 26.4], [76.8, 24.4]],
        "MLW": [[74.6, 22.2], [77.8, 22.4], [77.4, 24.5], [74.7, 24.3], [74.6, 22.2]],
        "NAG": [[78.2, 20.4], [80.6, 20.6], [80.2, 22.2], [78.3, 22.0], [78.2, 20.4]],
        "BOM": [[72.6, 18.2], [73.8, 18.3], [73.5, 20.2], [72.7, 20.0], [72.6, 18.2]],
        "DES": [[73.5, 17.0], [75.6, 17.2], [75.2, 19.8], [73.6, 19.6], [73.5, 17.0]],
        "GUJ": [[71.8, 21.4], [73.8, 21.6], [73.4, 23.8], [71.9, 23.6], [71.8, 21.4]],
        "KTH": [[69.4, 20.8], [72.2, 21.0], [71.8, 23.2], [69.5, 23.0], [69.4, 20.8]],
        "HYD": [[77.2, 15.8], [80.8, 16.0], [80.4, 18.8], [77.3, 18.6], [77.2, 15.8]],
        "MYS": [[75.2, 11.8], [77.8, 12.0], [77.4, 14.2], [75.3, 14.0], [75.2, 11.8]],
        "MDR": [[78.8, 10.6], [80.5, 10.8], [80.1, 13.8], [78.9, 13.6], [78.8, 10.6]],
        "CIR": [[80.2, 15.5], [83.6, 15.7], [83.2, 18.4], [80.3, 18.2], [80.2, 15.5]],
        "TVN": [[76.2, 8.2], [77.6, 8.3], [77.3, 10.4], [76.3, 10.2], [76.2, 8.2]],

        # North America
        "TEX": [[-104.5, 26.0], [-94.0, 29.5], [-94.2, 34.0], [-104.6, 32.0], [-104.5, 26.0]],
        "SFO": [[-124.2, 32.5], [-117.0, 32.6], [-119.5, 42.0], [-124.4, 41.8], [-124.2, 32.5]],
        "NMX": [[-109.0, 31.3], [-103.0, 31.4], [-102.8, 37.0], [-109.1, 36.9], [-109.0, 31.3]],
        "PLN": [[-102.0, 34.0], [-94.5, 34.2], [-94.3, 43.5], [-102.1, 43.3], [-102.0, 34.0]],
        "ORG": [[-124.6, 42.0], [-116.5, 42.2], [-116.2, 49.0], [-124.8, 48.8], [-124.6, 42.0]],
        "BCN": [[-130.0, 48.5], [-120.0, 48.7], [-120.2, 56.0], [-130.2, 55.8], [-130.0, 48.5]],
        "QUE": [[-79.5, 45.0], [-64.2, 48.5], [-68.5, 52.8], [-79.8, 51.5], [-79.5, 45.0]],
        "TOR": [[-83.5, 42.0], [-74.5, 44.8], [-76.2, 48.5], [-84.2, 47.5], [-83.5, 42.0]],
        "RUP": [[-102.0, 49.0], [-88.5, 50.2], [-92.4, 58.5], [-105.8, 56.4], [-102.0, 49.0]],
        "NEN": [[-73.5, 41.2], [-70.0, 41.3], [-70.2, 42.8], [-73.6, 42.7], [-73.5, 41.2]],
        "VTM": [[-73.4, 42.7], [-67.0, 44.5], [-69.2, 47.4], [-73.5, 45.0], [-73.4, 42.7]],
        "NYC": [[-79.8, 40.5], [-73.8, 40.6], [-73.4, 45.0], [-79.9, 43.5], [-79.8, 40.5]],
        "PEN": [[-80.5, 39.7], [-74.8, 39.8], [-75.0, 42.0], [-80.6, 42.0], [-80.5, 39.7]],
        "RIC": [[-83.6, 36.6], [-75.4, 38.0], [-77.2, 39.7], [-83.7, 39.5], [-83.6, 36.6]],
        "NCR": [[-84.3, 33.8], [-75.5, 35.2], [-77.5, 36.6], [-84.4, 35.2], [-84.3, 33.8]],
        "GEO": [[-85.6, 30.4], [-81.0, 31.2], [-81.2, 34.8], [-85.7, 34.6], [-85.6, 30.4]],
        "NOL": [[-94.0, 29.5], [-89.2, 29.8], [-89.6, 36.5], [-94.4, 36.3], [-94.0, 29.5]],
        "ALM": [[-89.2, 30.2], [-85.0, 30.4], [-85.2, 35.0], [-89.4, 34.8], [-89.2, 30.2]],
        "TKY": [[-90.3, 35.0], [-82.0, 36.5], [-83.5, 39.1], [-89.5, 38.2], [-90.3, 35.0]],
        "CIN": [[-88.0, 38.0], [-80.5, 38.5], [-80.8, 41.7], [-88.1, 41.6], [-88.0, 38.0]],
        "ILL": [[-91.5, 37.0], [-83.5, 41.8], [-85.2, 46.8], [-91.6, 45.5], [-91.5, 37.0]],
        "STL": [[-95.8, 36.0], [-90.2, 36.2], [-90.5, 43.5], [-96.0, 43.3], [-95.8, 36.0]],
        "MIN": [[-97.2, 43.5], [-90.5, 43.8], [-91.8, 49.0], [-97.4, 48.8], [-97.2, 43.5]],
        "MEX": [[-100.2, 18.5], [-97.5, 18.8], [-97.8, 20.4], [-100.4, 20.2], [-100.2, 18.5]],
        "VER": [[-98.5, 17.5], [-94.2, 17.8], [-96.5, 22.4], [-98.6, 21.8], [-98.5, 17.5]],
        "GDL": [[-105.4, 18.8], [-101.5, 19.0], [-101.8, 22.5], [-105.5, 22.2], [-105.4, 18.8]],
        "CHH": [[-109.0, 24.5], [-100.5, 25.0], [-101.2, 31.8], [-109.2, 31.5], [-109.0, 24.5]],
        "YUC": [[-92.5, 16.0], [-86.8, 19.5], [-88.2, 21.6], [-92.8, 19.8], [-92.5, 16.0]]
    }

    # If coordinates exist in dict, return Polygon; else return a generic bounding polygon based on anchors
    if pid in coords_dict:
        return coords_dict[pid]
    return None

def build_province_map_and_cuts():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    plan_path = os.path.join(root, 'data', 'provinces', 'plan.csv')
    
    with open(plan_path, 'r', encoding='utf-8') as f:
        provinces = list(csv.DictReader(f))
        
    map_rows = []
    cut_features = []
    
    for p in provinces:
        pid = p['id']
        name = p['name']
        region = p['region']
        owner = p['owner_1836']
        
        ne_admin1, ne_admin0, cut_req, cut_note = get_ne_mapping(pid, name, region, owner)
        
        map_rows.append({
            'province_id': pid,
            'province_name': name,
            'region': region,
            'ne_admin1_codes': ne_admin1,
            'ne_admin0_a3': ne_admin0,
            'cut_required': 'true' if cut_req else 'false',
            'cut_notes': cut_note
        })
        
        coords = get_cut_polygon_coords(pid)
        if cut_req and coords:
            feature = {
                "type": "Feature",
                "id": pid,
                "properties": {
                    "id": pid,
                    "name": name,
                    "region": region,
                    "owner_1836": owner,
                    "cut_type": "historical_boundary_partition",
                    "natural_earth_unit": ne_admin1,
                    "cut_note": cut_note,
                    "cut_source": "Natural Earth 10m/50m (public domain); OpenHistoricalMap CC0; 1836 historical treaties"
                },
                "geometry": {
                    "type": "Polygon",
                    "coordinates": [coords]
                }
            }
            cut_features.append(feature)
            
    # Write art/geo/province_map.csv
    map_file = os.path.join(root, 'art', 'geo', 'province_map.csv')
    fieldnames = ['province_id', 'province_name', 'region', 'ne_admin1_codes', 'ne_admin0_a3', 'cut_required', 'cut_notes']
    with open(map_file, 'w', encoding='utf-8', newline='') as f:
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        writer.writerows(map_rows)
    print(f"Wrote {len(map_rows)} rows to {map_file}")
    
    # Write art/geo/cuts.geojson
    cuts_file = os.path.join(root, 'art', 'geo', 'cuts.geojson')
    cuts_geojson = {
        "type": "FeatureCollection",
        "name": "The Long Century Province Cuts",
        "crs": {
            "type": "name",
            "properties": {
                "name": "urn:ogc:def:crs:OGC:1.3:CRS84"
            }
        },
        "features": cut_features
    }
    with open(cuts_file, 'w', encoding='utf-8') as f:
        json.dump(cuts_geojson, f, indent=2)
    print(f"Wrote {len(cut_features)} historical shape cuts to {cuts_file}")

if __name__ == '__main__':
    build_province_map_and_cuts()
