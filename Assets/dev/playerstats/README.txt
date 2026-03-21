Local test stats (editor only)
================================

Copy example.json to YOUR_STEAM_ID.json (filename must be your Steam64 id).

When Application.IsEditor is true, these files override FileSystem.Data for:
- UTimeTracker / UMaxSpeedTracker load
- PersistentLeaderboardState disk rows

Shipped game / dedicated server without editor: ignored.
