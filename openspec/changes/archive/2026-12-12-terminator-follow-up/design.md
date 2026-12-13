## Context

Four historical Terminator changes contain overlapping work and device checks. Their task checkboxes record historical status, not proof that the current build has passed. Their proposals, designs, specs and supporting analyses remain available in the dated archive directories.

## Goals / Non-Goals

**Goals:** Preserve every outstanding task and acceptance criterion with a source mapping; prioritize household-object edge fit; share device evidence without treating partial evidence as complete acceptance.

**Non-Goals:** Implementing this consolidation, adding a face model, requiring environment depth before its conditional check, or reviving the superseded person frame or segmentation shader replacement.

## Decisions

1. **Object edges first.** `improve-object-outline-fidelity` owns household-object edge diagnosis, correction and its fit and timing checks. This change tracks the separate historical stability, occlusion and full-sequence acceptance, referencing shared evidence rather than duplicating a fix.
2. **Verify before developing.** Existing code does not establish device acceptance. Check behaviour first and make a targeted correction where the relevant acceptance fails; preserve legacy implementation requests as investigation candidates, not presumed requirements for a particular algorithm.
3. **Defer living-subject specialisation.** Body and face checks, pose/face-model decisions and related latency tuning remain open without blocking object-edge work. No model download or installation is authorised by this plan.
4. **Preserve separate gates.** Matched 30-second edge-performance trials, the older 66 fps and latency checks, the 60-second comparison and the film rubric are distinct even if they reuse footage.
5. **Keep the historical deltas intact.** There is no `terminator-vision` main spec; archived deltas contain additions, modifications and removals from different revisions. Do not silently sync or claim that all historical requirements were satisfied. The task source map points to the archived records.

## Risks / Trade-offs

- Shared footage may not show every scene or metric → capture missing evidence separately.
- Smoothing can improve stability while increasing lag → measure edge fit, frame-to-frame movement and motion lag separately.
- Archived tasks may be mistaken for completed work → retain their unchecked boxes and label them as transferred, not verified.
- Archived deltas include superseded requirements → consult later changes and the review dispositions before future spec reconciliation.

## Migration Plan

Move the four reviewed changes into the archive without syncing specs, leaving their task states intact and linking their remaining work here. The active object-edge change remains separate. Roll back this planning consolidation by restoring the archived directories and their original task files, without altering unrelated workspace changes.

## Open Questions

- Which object-outline stage causes the measured edge offset?
- For search, should an idle detected scene and an unrecognised scene both enter search mode after one second?
- For person latency, is reduced pose update frequency acceptable for rapidly moving arms?
- For the deferred face presentation, should a face model be used and should profiles be fixed by track id? Model download requires separate approval.
- Which archived requirements should eventually form a coherent main `terminator-vision` spec? Reconcile their superseded and conflicting revisions before syncing.
