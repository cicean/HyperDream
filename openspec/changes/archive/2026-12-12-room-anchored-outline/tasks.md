## 1. Read-only Room scan check

- [x] 1.1 Confirm the SDK can read the existing Room scan; record whether the refrigerator and box appear in it
- [x] 1.2 Temporarily grant the spatial permission for the trial and verify it can be revoked
- [ ] 1.3 If the scan is outdated or missing the objects, ask the user to update it

## 2. Size tiers and simple contours

- [ ] 2.1 Add large / medium-small / tiny classification and the ignore threshold, with EditMode tests
- [ ] 2.2 Merge each object to one outer contour and drop fragments below the size threshold, with tests

## 3. Room-based placement

- [ ] 3.1 Place large-object outlines at the Room-derived distance
- [ ] 3.2 Project the outline per eye
- [ ] 3.3 Hide medium/small outlines that fail the trust check

## 4. Headset validation

- [ ] 4.1 Record both eyes and the phone cast for refrigerator, box and mug against the accepted build
- [ ] 4.2 Confirm each eye follows its visible edge on large objects and stays steady for 5 seconds
- [ ] 4.3 Compare frame time with the accepted build

## 5. Close-out

- [ ] 5.1 If either eye does not improve, revert, restore the accepted APK and record the result
- [ ] 5.2 Revoke the spatial permission and verify it is denied; remove temporary files
- [ ] 5.3 Update `docs/test-notes.md` with results
