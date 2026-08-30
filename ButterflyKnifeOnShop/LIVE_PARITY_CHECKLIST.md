# Butterfly KnifeFramework migration — human live parity checklist

Do not mark an item passed until a human verifies it in a local game with only Framework and this candidate installed.

- [ ] A. Plugin startup: dependency and registration log report proxy 206 / skin 134.
- [ ] B. One selector contains Original M9 and Butterfly Knife only.
- [ ] C. Original M9 purchase remains native.
- [ ] D. Butterfly purchase gives native Item 63 with skin 134.
- [ ] E. Idle grip exactly matches the accepted pre-migration pose.
- [ ] F. Blade and handle seating/direction match the accepted build.
- [ ] G. Inspect works with the native baseline and Butterfly flourish.
- [ ] H. Native inspect audio occurs once.
- [ ] I. Mechanical pivots animate without intersection or drift.
- [ ] J. Attack cancels transient flourish safely.
- [ ] K. Switch away and back restores the Butterfly visual.
- [ ] L. Drop leaves no dangling visual; M. pickup returns the first-person visual.
- [ ] N. Inventory appearance only if it was previously supported.
- [ ] O. Scene transition leaves no stale visual or selector state.
- [ ] P. Existing Item 63 / skin 134 save resolves after load; do not claim pass without testing it.
- [ ] Q. Provider failure/unregister falls back to native M9.
- [ ] R. Remove Butterfly DLL and restart: Framework returns to vanilla-only passthrough.
