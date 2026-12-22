**Render checks keep their Ubuntu packages, 2026-12-22**

Follows [PR 412](https://github.com/TorstenDittmann/mantis/pull/412).

In PR 412's own run (51041667808) nine of the ten render shards passed in 7.6 to 14.8 minutes, `lighting` the longest. `post` was cancelled at 20 minutes because installing its packages took 17.7 of them: the Ubuntu mirror sent 101 MB at 97 kB/s. The same install also used up a job in runs 51022097519 (`post`) and 51019780676 (`geometry`).

- Only the `input` shard installs Weston, which only `tests/window-smoke.cs` runs. Weston and what it needs were about 70 of the 101 MB.
- The downloaded packages stay in the Actions cache under a key made from the exact package versions, so the mirror is only asked for them when one changes.

Remaining: the first run after a package update still downloads from the mirror, and `apt-get update` always does.

Next action: none.
