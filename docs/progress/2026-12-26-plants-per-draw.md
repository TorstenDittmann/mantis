**Rendering · Dense grass can take fewer draws**

No Man's Village draws 321,000 grass plants on its dam. With 4,096 plants to a draw, they made 81 pages and 162 of 1,033 draws.

- `FoliageLayer.PlantsPerDraw` says how many plants of a layer share a draw of a level, from 64 to 65,536. The default stays 4,096. Shadows keep their groups of neighboring tiles.
- `foliage-smoke` walks its forest with 65,536 per draw as well. All nine pictures equal those with the default, on the desktop and in the browser, also after an edit and an eviction.
- `foliage-smoke -- --measure` now edits one spot of a flat meadow with 230,400 plants in two levels. 4,096, 16,384 and 65,536 plants per draw gave 116, 30 and 8 draws, and an edit wrote 2.3, 2.6 and 10.4 MB of plants again. The time of `TerrainFoliage.Append` hardly changed, 6.9, 6.3 and 5.8 ms, because placing the plants takes most of it. The copy to the graphics card is not in it.

Nobody has measured the frame time of fewer draws on a graphics card yet.
