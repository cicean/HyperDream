## Why

The reference motorcycle sequence reads as an inspection of individual vehicles: attention, outline and readout move together. On Quest 3, a bracket or a shared flat outline can identify the class yet still point to the wrong unit or miss its physical edge in one eye.

## What Changes

- Inspect eligible instances in turn, including neighbors of the same class. Keep one subject selected through its reveal and readout; do not restart the pass on a small head turn.
- Give large objects a steady, thin white outer silhouette. Use recognition to select the subject and local contrast to refine its edge, not to outline every contrast transition. Fit smaller objects only when reliable; ignore tiny ones.
- Match the physical subject across eyes but fit its visible boundary separately in each. Retain the red scene and compact analysis HUD; neither a bracket nor a floating grid substitutes for the silhouette.
- Improve recognition so outlines start from a finer mask: run the segmentation model at a higher input resolution and refresh class-agnostic segmentation often enough to inspect large objects without a COCO name, such as a shipping box.
- Fit each outline to a combined edge map: the recognition mask boundary weighted by color difference in the full-resolution, unfiltered camera image. The red filtered view and the low-resolution grayscale model input are not used for edge fitting.
- Place outlines in the room using stereo depth. The registration trial passed at about 5 m with one consensus depth but failed near 2 m, where both the depth-placed and the existing outline missed the oven. Near objects need depth per point and a correct 2D shape.
- Accept only a binocular headset comparison against the accepted build. The archived Room experiment did not provide reliable refrigerator depth; no Room update is required.

## Capabilities

### New Capabilities

- `per-eye-edge-outline`: Sequential instance inspection with binocular silhouettes and synchronized readouts.

### Modified Capabilities

None.

## Impact

Terminator object tracking, scan selection, camera-frame association, contour refinement and XR highlight rendering. Reuses the HUD. Changes the segmentation model's input size and the FastSAM refresh cadence, and adds an edge pass on the target region; frame time must be checked on device. No spatial permission or change to other filters is assumed.
