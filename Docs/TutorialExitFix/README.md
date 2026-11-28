# Tutorial exit jump failure

Base: integration `46dd6858a60e28ba5eeb06eff0bfee0e66bf99b1` (merged PR #89).

## Reproduction

Complete the target and wall objectives. As Spirit, start around `(4, 1.05, 16)` and press W + Space toward the exit. The old trigger at z=20.3 extends only from y=0 to y=2. The tutorial jump launches at 8 m/s, so the Spirit passes above it and misses completion. There is no back wall beyond the short exit floor. The Spirit falls and CameraFollow follows it down, leaving the HUD and Spirit over a dark background.

Walking into the ready exit works. An unfinished run can also walk off the open back edge without completing.

## Fix

TutorialGuide now extends the exit volume upward to cover the legal jump and character height, preserving its bottom and horizontal footprint. A solid back wall at the far end of Exit_Floor keeps unfinished runs inside. It does not cover the entry to the finish area. Campaign exit rules, puzzle requirements, Spirit movement and jump speed are unchanged.

## Evidence

The real-physics regression run before the fix passed the walking control and failed the jumping and unfinished-boundary cases. After the fix, all three pass.

`TutorialExitJumpTests` loads the authored tutorial and runs SpiritController with real physics. It supplies forward movement and calls the same RequestJump used by keyboard input; it does not call the exit trigger callback directly.

The browser before/after videos use a temporary capture helper to solve the puzzles and position the player near the exit. W + Space then drive real movement. The setup is labelled in both recordings. The helper is preserved as text with the evidence and removed from the normal playable source/build. These are focused exit reproductions, not full campaign playthroughs.

Before: the Spirit crosses the exit and falls, reproducing the dark screen. After: the same input displays YOU'RE READY while airborne in the exit.

Validation results and full-suite limitations are recorded with the build evidence.

Full PlayMode suite: 386/387 passed. The sole failure is `EnemyRouteW3Tests.Level02GuardsCompleteW3BehaviorChecks` (expects 5 Guards, finds 7). It also fails with the original TutorialGuide restored; this fix leaves that scene and test unchanged.
