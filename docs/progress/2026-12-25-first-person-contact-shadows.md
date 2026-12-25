**Rendering · Hands throw no contact shadow on the world**

The docs said that [contact shadows](../render-graph.md#keep-hands-in-front-of-the-world) leave `Batch.FirstPerson` draws out. The hands took none, but still threw one on whatever stood close behind them. A thin tool over the ground, such as an ice axe, drew a dark comb of eight steps beside its real shadow.

- The world now ignores the depth of first-person draws when it looks for contact shadows. Their shadow in the shadow map stays, and every other pass still sees them.

Projects with prepared surface functions need `mantis prepare` to get this.

`first-person-smoke` holds a thin hand in front of a wall. Before, 584 pixels of the wall were too dark, now none are.

```sh
dotnet run tests/first-person-smoke.cs
```
