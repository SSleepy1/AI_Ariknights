# Project Bastion Cost Budget Ledger

## Trial Settings

- Trial approved: 2026-08-13.
- Owner-confirmed cumulative spend at baseline: RMB 156.19.
- Additional trial budget from baseline: RMB 500.
- Total ceiling during the trial: RMB 656.19.
- Default cap for one ordinary demonstrable module: RMB 80.
- Warning threshold under the default cap: RMB 56 (70%).
- Billing source: amounts reported by the owner. Codex has no live RMB billing access.
- Currency values use the owner's confirmed RMB billing display and remain unchanged until the owner supplies a newer cumulative bill.

## Operating Rules

- State the cap before implementing a new module.
- Sol keeps architecture, Tick ordering, cross-system debugging, final review, and beginner teaching.
- Approved routine implementation, test expansion, Builder work, and mechanical verification should use the owner's V4Pro Harness workflow when the project routing rules allow it.
- At 70%, freeze optional polish, speculative abstractions, extra variants, and non-blocking test growth.
- At 100%, stop adding feature behavior and close the smallest runnable, honestly verified handoff unless the owner explicitly increases the cap.
- Ask for one cumulative-bill update when a module finishes; do not repeatedly interrupt the owner during implementation.

## Ledger

| Increment | Start cumulative | Module cap | End cumulative | Derived cost | Remaining additional budget | Status / note |
|---|---:|---:|---:|---:|---:|---|
| Trial baseline | RMB 156.19 | N/A | RMB 156.19 | N/A | RMB 500 | Owner confirmed the billing display is denominated in RMB; this is still a reported snapshot, not live access. |
| Phase 2G remaining work | RMB 156.19 | RMB 80 | RMB 172.00 | RMB 15.81 | RMB 484.19 | Settled from the owner's reported cumulative bill after implementation, verification, review, and local completion. Used 19.8% of the module cap. |
| Phase 2H wave rhythm | RMB 172.00 | RMB 80 | RMB 178.00 | RMB 6.00 | RMB 478.19 | Settled from the owner's reported Phase 2H incremental spend after implementation, verification, four review rounds, and consolidated review. Used 7.5% of the module cap. |
| Phase 2I redeployment cooldown | RMB 178.00 | RMB 80 | RMB 183.00 | RMB 5.00 | RMB 473.19 | Settled from the owner's reported Phase 2I incremental spend after implementation, verification, four review rounds, and consolidated review. Used 6.25% of the module cap. |
| Phase 2J multi-cell deployment | RMB 183.00 | RMB 80 | RMB 201.00 | RMB 18.00 | RMB 455.19 | Settled from the owner's reported Phase 2J incremental spend after implementation, verification, four review rounds, and consolidated review. Used 22.5% of the module cap. |
| Phase 2K level editor MVP | RMB 201.00 | RMB 80 | RMB 216.00 | RMB 15.00 | RMB 440.19 | Settled from the owner's reported Phase 2K incremental spend after implementation, acceptance repairs, four review rounds, and consolidated review. Used 18.75% of the module cap. |
| Phase 2L single-route wave authoring | RMB 216.00 | RMB 80 | RMB 241.00 | RMB 25.00 | RMB 415.19 | Settled from the owner's reported Phase 2L incremental spend after implementation, acceptance repairs, four review rounds, and consolidated review. Used 31.25% of the module cap. |

## Update Formula

When the owner reports a new cumulative amount:

```text
derived module cost = new cumulative amount - module start cumulative amount
remaining additional budget = RMB 500 - sum of derived post-baseline module costs
```

If the owner can provide only an approximate number, retain the `~` marker and report a range rather than false precision.
