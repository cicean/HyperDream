## Why

The Terminator plans are spread across four older changes, with unfinished device checks and deferred work mixed with implemented tasks. Consolidating their remaining work preserves the acceptance criteria while making object-edge fidelity the first priority.

## What Changes

- Track remaining scan order, occlusion, HUD, colour, search, sound, performance, latency, living-subject and overall acceptance work in one follow-up.
- Delegate household-object edge development and acceptance to `improve-object-outline-fidelity`; retain cross-links and non-object checks here.
- Defer body and face specialisation and any face-model decision. Consider environment depth only if the existing occlusion presentation fails its device check.
- Preserve the archived source tasks and specs as historical evidence. Migration does not mean implementation or verification.

## Capabilities

### New Capabilities

- `terminator-follow-up`: the retained acceptance requirements and deferred follow-up for the Terminator filter.

### Modified Capabilities

None: there is no existing main spec in this repository. Historical `terminator-vision` deltas remain in the archived changes.

## Impact

Future work may affect the Terminator detector, contour renderer, scan queue, HUD, audio, living-subject presentation, tests and device validation. This planning change adds no model, dependency or permission.
