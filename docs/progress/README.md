# Handoffs

[Progress log](../progress.md) · [Roadmap](https://github.com/users/TorstenDittmann/projects/2) · [Contributor instructions](../../AGENTS.md)

Each handoff is its own file in this folder, named `YYYY-MM-DD-topic.md`, such as `2026-12-18-sky-02-weather.md`. Use the date you write it and a short lowercase topic, usually the roadmap ID followed by a word or two. Names sort by date, so the newest handoffs are at the bottom of the folder listing. Run `ls docs/progress | tail` to see them.

Branches that work in parallel each add a new file, so they never edit the same lines and do not conflict. Do not add new entries to [progress.md](../progress.md). It keeps the handoffs written before this folder existed. If two handoffs on the same day would share a name, make the topic more specific.

## Handoff format

Write a short entry that names the affected roadmap IDs and links their issues, the change and why it matters, a reproducible verification command and its result, any remaining failures and the next action. Start with a bold title line, as in the earlier log. Link a commit or CI run when available. Links are relative to this folder, so a document in `docs/` is `../name.md` and a test is `../../tests/name.py`. For hardware claims, link the [candidate record](../releases.md#candidate-record). Never mark a missing external result as passed.

`dotnet run tools/roadmap.cs -- --check` rejects a file in this folder with another name or a broken link.
