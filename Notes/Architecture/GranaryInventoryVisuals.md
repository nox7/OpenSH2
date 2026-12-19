# Granary inventory visuals

Granary resources remain in the existing `EstateInventory`. A granary's
`BuildingStorage` holds its apples, bread, cheese and meat; the estate totals
already sum those stores. Rendering reads these stores and never adds another
resource counter. Multiple granaries show their own stored goods rather than
each duplicating the estate total. Deposits, withdrawals and transfers trigger
the existing inventory change notifications.

The installed `granary.bdg` supplies `granary_closed.GR2` and `granary_open.GR2`.
The existing `S2MBuildingInteriorView` switches these using the map camera's
distance, hysteresis, or forced Open/Closed modes. Each granary receives a
`S2MGranaryInterior` identity/visibility binding. Its food is drawn only while
that same interior is open and the building is active and registered in the
inventory. Food is also hidden while an AI placement is still being prepared.

The SH2 Reforged granary display reference specifies these full appearances:

| Food | Slots | Goods per full slot | Full display threshold | Native models |
| --- | ---: | ---: | ---: | --- |
| Apples | 24 | 2 | 48 | `apples_01`–`apples_02` |
| Bread | 15 | 6 | 90 | `bread_01`–`bread_06` |
| Cheese | 12 | 4 | 48 | `cheese_01`–`cheese_04` |
| Meat | 22 | 3 | 66 | `meat_01`–`meat_03` |

These are **visual saturation thresholds, not storage caps**. The reference's
granary simulation does not impose these display limits on its stock. Main's
`granaryVisualSettings` exposes Enabled and each food's full threshold. A custom
threshold changes the percentage represented by the native slots; any nonzero
quantity displays at least one unit, and quantities above the threshold retain
the full appearance without truncating the inventory.

`S2MGranaryLayout` places four apple columns (two on either side of a central
aisle) across six rows at floor level. Bread occupies the left shelving and
cheese the right. Meat hangs around the upper perimeter, leaving the entrance
clear. Partial stacks use the corresponding smaller native model. Local
offsets use the granary's 3×3-cell frame: centre `(1.5, 1.5)`, floor lift 0.35,
shelf lift 0.5, and hanging lift 1.51 cells. The complete layout follows the
building's transform, so rotation, saved height, terrain height scaling, map
reflections and the world scale stay aligned with the shell.

`S2MGranaryAssets` loads the 15 native variants once during map loading, including
maps where AI will later place their first granary. `S2MGranaryRenderer` shares
the generated meshes/materials and submits instanced draws in batches of up to
256. There is no GameObject per food item or per stack. Layouts are rebuilt only
when a store's displayed quantities change; saturation avoids unnecessary
rebuilds as already-full stocks increase. Closed granaries defer layout work
until their interiors become visible.

The renderer discovers initial building bindings once. The common building
renderer binds subsequent granaries automatically, including the staged AI
construction path. This is a render binding, not a second storage/hauling
registry. Destroyed or cancelled inactive bindings are removed, including cases
where Unity never calls `OnDestroy` for an unpublished object.

Validation: `Notes/tools/GranaryValidation.cs`, run as `GranaryValidation.Run` in
the isolated Unity validation project. It verifies native assets and rendered
full/partial interiors, empty/partial/full/overflow quantities, custom visual
thresholds, the centre aisle, same-estate multiple stores without duplicated
totals, foreign-estate isolation, update caching, camera visibility, stock
changes while hidden, late staged building publication, rotation and cleanup.
