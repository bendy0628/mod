# Phase 3B Karambit grip and Inspect confirmation

Automated/offline validation is complete. These checks require the running
game and are the only remaining confirmation; no calibration controls exist.

1. Start with KnifeFramework, Butterfly, and Karambit only. Confirm all three register and no native M9 overlaps the Karambit.
2. Equip Karambit and confirm the approved Framework GripPose remains position `(0.4500001, -1.70841372, 2.50262976)`, Euler `(65, 10, -160)`, scale `1.0`, with the controller's reverse-grip Idle contact (handle in palm, ring/index relationship, wrapped fingers, readable blade).
3. Move and look around; confirm parent-level sway/bob continues while the controller keeps the Karambit hand/knife contact stable.
4. Trigger the normal/remapped Inspect input. Confirm native networking/audio still fire, the native M9 visual clip is suppressed for this Karambit only, and the compact PresentStart → PresentBlade → Hold → Return timeline shows the blade and ring without a spin or release/regrab.
5. Run 20 complete Inspects and confirm no hand/knife separation or accumulated drift.
6. During Inspect, attack once. Confirm the native Inspect/attack transition remains unchanged, including timing, damage, and networking.
7. During Inspect, switch, drop, pick up, and disable/re-enable. Confirm no stuck hand or orphan animation.
8. Recheck purchase, inventory, save/load, Butterfly, and Original M9 only as regression checks; they must remain unchanged. Remote-player Inspect synchronization remains native and is a separate follow-up if needed.
