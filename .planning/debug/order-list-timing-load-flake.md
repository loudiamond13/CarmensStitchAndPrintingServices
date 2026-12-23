---
status: recorded
trigger: "OrderListTimingTests.TheListAnswersUnder300MsAtP95OnFiveYearsOfOrders failed in the phase 16 post-16-14 full Server run on 2026-12-16 and passed alone."
goal: record_flake
created: 2026-12-16T07:20:15-06:00
updated: 2026-12-16T07:20:15-06:00
---

# Flake: order list p95 timing under machine load

## What happened

- Full Server integration run after merging 16-14 (2026-12-16, HEAD 93f24a69): failed with p95 428.3 ms against the 300 ms limit. A plan executor was running database tests in its own worktree at the same time.
- Run alone right after, same build: passed (1 of 1).
- Seen once before under load (2026-11, upload-last-slot-race-500-again.md: 324.5 ms, then passed).

## Reading

16-14 touched only the import tool, its tests and two comment lines, nothing on the order list path. The test measures wall time on a shared machine, so concurrent database work pushes it over. The expense list had the same pattern and turned out to have a real query cost (expense-list-timing-load-flake.md).

## Next

If it fails again on a quiet machine, open a debug session on the order list page query, as was done for the expense list. CI stays the judge meanwhile.
