# External review: "Senior Technical Audit and Revised Plan" (2 Dec 2026)

Ledger B89. Source: a PDF the owner supplied, written against the 24 Nov plan and the file list of the repository; it did not read the source code. The owner's instruction: learn from it and improve the plan; it is not a list of orders and scope is not cut.

| Point in the review | What was done |
|---|---|
| Finish FX1–FX3 first | Already Wave 1; FX1 (#27) is closed |
| Do not start the daily clock before profiling | Already in v3.1: clock-agnostic `step()`, PF0 test, Wave 2 |
| Platform: Play target API 36, edge-to-edge, back | Verified on Google's target-API page. AND9 |
| Platform: 16 KB native alignment | Requirement exists for apps targeting Android 15 or later. AND10. The review's 1 Feb 2027 date was not confirmed |
| Platform: WebView can erase IndexedDB saves | SV7 |
| Platform: GPU memory, context loss | MAP6 after MAP0 |
| Play: 12 testers for 14 days; merchant eligibility | RL7, REV0 |
| Raw data and screenshots weigh 77% of the repository | GIT1 stops growth. Moving or rewriting history needs the owner (cannot be undone) |
| 16 workflows | CI1 maps them to the four tiers; no deletion without a replacement |
| Single read, preview and command path; independent reviewer | Already plan rules and the PR audit duty |
| Cut AIS3, AIS4, AIS8 from 1.0 | Not adopted: no scope cut. They stay late in the plan |
| First map limited to Southern Britain and the Channel | Not adopted for scope; the MAP0 trial may use a small slice |
| Defer province expansion until the simulation is fast enough | Already gated by PF0 and PF2 in the plan |
