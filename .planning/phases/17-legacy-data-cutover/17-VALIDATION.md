---
phase: "17"
slug: "legacy-data-cutover"
# status lifecycle: draft (seeded by plan-phase) → validated (set by validate-phase §6)
status: draft
nyquist_compliant: false
wave_0_complete: false
created: "2026-12-23T18:19:03-06:00"
updated: "2026-12-23T18:19:03-06:00"
---

# Phase 17: Validation Strategy

> Per-phase validation contract for feedback sampling during execution. The planner fills the task map.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xunit.v3 on Microsoft Testing Platform, Shouldly |
| **Config file** | `global.json`, `Directory.Packages.props` |
| **Quick run command** | `CSPS_TEST_SQL=localdb dotnet test --project tests/Csps.LegacyMigration.Tests` |
| **Doc tests** | `dotnet test --project tests/Csps.ArchitectureTests` |
| **Full suite command** | the CI gate on the pull request (run the preflight before a full local run) |
| **Estimated runtime** | not measured yet |

---

## Sampling Rate

- **After every task commit:** run the test project the task touched
- **After every plan wave:** run the LegacyMigration, Legacy.Shared and Architecture test projects
- **Before the rehearsal sign-off and before `/gsd-verify-work`:** full CI green
- **Max feedback latency:** set after the first measured run

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Threat Ref | Secure Behavior | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|------------|-----------------|-----------|-------------------|-------------|--------|
| filled from the plans | | | | | | | | | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `tests/Csps.LegacyMigration.Tests/ReconcileAttributionTests.cs`: D-07 and D-14, one wrong person or time at a time (CUT-01, CUT-02)
- [ ] `tests/Csps.LegacyMigration.Tests/SampleOrdersTests.cs`: the D-06 list (CUT-02)
- [ ] `tests/Csps.ArchitectureTests/LegacyCutoverRunbookTests.cs`: runbook form and changed wording (CUT-01 to CUT-03)
- [ ] New stamp values in `tests/Csps.LegacyMigration.Tests/ReconcileTestSides.cs`

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Production facts, undo practice (D-11, D-17) | CUT-01 | only the owner can use the host panel | the Phase 17 runbook |
| Live import, reconcile, 10 sample orders | CUT-02 | live data, owner present | the Phase 17 runbook, counts and exit codes in the cutover log |
| Two-week watch, phone and VoiceOver checks, checklist signature | CUT-03 | live site, real devices, owner's signature | the watch checklist and the carried-over docs |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency recorded
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
