## 1. Establish the baseline

- [x] 1.1 Identify the installed APK and compare master with unmodified tuning on the same Quest 3, noting build options, refresh rate and permission state.
- [x] 1.2 Add synthetic cabinet, mug-handle and competing-seam fixtures to the existing contour tests. Mark the expected visible outer edges and distinctive corners; score distance in both directions.
- [x] 1.3 Add the transient, development-only frozen-frame comparison; verify each overlay uses one eye and one source frame and that normal operation neither stores nor transmits frames.

## 2. Isolate and correct the edge error

- [ ] 2.1 For each failing fixture record the first divergence: raw mask, fitted trace, edge snap or displayed placement. Repeat once with crop refinement enabled and once without.
- [x] 2.2 Correct only the demonstrated object-path failure. Add a regression test that fails on the old path; retain coverage for rectangles, curved silhouettes and partially occluded props.
- [ ] 2.3 Repeat on the Quest with stationary props, then with a slow pan. Report the two-direction fit percentages and corner errors per fixture, without pooling results.

## 3. Check timing and composition

- [ ] 3.1 With diagnostics off, run the matched timing trials. Compare p95 CPU/GPU frame time, missed frames and frame age. If the budget regresses, isolate the cost before changing visual quality.
- [ ] 3.2 Review a complete outline reveal and panel transition in-headset and on a cast with phone controls hidden. Correct confirmed in-headset caption clipping or overlap; compare contrast under fixed lighting.
- [ ] 3.3 Record revisions, measurements and unresolved limitations in test notes. Keep the candidate only if the edge, distinctive-feature and timing criteria pass.
