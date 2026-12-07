# Changelog

## [Unreleased]

## [1.4.0] - 2026-12-07

### Changed

- Colors and notifications now follow *projected* usage, which is the current usage
  extrapolated to the end of the window at its rate so far, rather than the raw
  percentage. For example, 25% used half way through a 5h session is on pace for 50%,
  and 50% used at that point is on pace for 100%. This applies to both the session (5h)
  and weekly windows, so running out is flagged well before the bar is nearly full.
  - Progress bars and the Traffic Light lens blend smoothly from green (on pace for 50%
    or less) through orange (80%) to red (100% or more). The bar length still shows
    actual usage, and the caption under each bar shows the projection ("on pace for N%").
  - The tray icon turns amber at 80% projected and red at 100%.
  - Notifications fire each time the projection crosses 80% or 100% going up, never when
    it drops back. Each threshold has its own 15-minute cooldown, so crossing 80% and then
    100% shortly after sends both, but bobbing back and forth over one threshold doesn't
    send repeated alerts.

## [1.3.1] - 2026-09-09

### Fixed

- "Session limit reset" notifications could fire spuriously on an ordinary poll-to-poll
  dip in reported usage, even nowhere near the limit. The notification now only fires
  when a session that had actually reached the 80%+ critical band is then seen back down
  near zero - the only combination a real reset actually produces.

## [1.3.0] - 2026-09-08

### Added

- Automatic update checks on launch: if a newer version is published to GitHub
  Releases, it's downloaded in the background and a "Restart to update" option
  appears in the right-click menu (plus a toast notification) - nothing is applied
  or restarted without that explicit click.

## [1.2.0] - 2026-09-08

### Added

- The Traffic Light view now shows remaining session time underneath the percentage,
  sized for readability against the housing's hex-grid texture.

## [1.1.0] - 2026-09-08

### Added

- New "Traffic Light" view: a single light (green/amber/red) reporting session (5h)
  usage only, sized to take as little screen space as possible. Switch between it and
  the original Detailed view via the right-click "View" submenu; the chosen view is
  remembered across restarts.

### Changed

- Removed the "Sign out" button from the panel - it was redundant with the right-click
  context menu's own "Sign out" item, and freed up room for the new view.

## [1.0.0] - 2026-09-07

### Added

- Small always-on-top panel showing Claude session (5h) and weekly usage as progress
  bars, polling every minute (configurable) even while hidden.
- Sign-in via OAuth (browser + paste-code flow), matching Claude Code's own login.
- Tray icon that recolors (green/amber/red) to reflect usage status, with live numbers
  in its tooltip.
- Native OS notifications when usage crosses into amber/red, or when the session limit
  resets.
- Draggable, edge-snapping panel that remembers its position across monitors and
  restarts.
- Right-click context menu (Sign out / Quit) and a Settings dialog (poll interval,
  launch at login).
- Windows and macOS (Apple Silicon) installers via Velopack, built and published
  automatically from a GitHub Actions release pipeline.
