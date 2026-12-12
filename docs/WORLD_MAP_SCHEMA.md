# World, map, zone and location schema

Status: current vocabulary contract plus a future expansion plan. No second
map, route, world pool, content catalog, admission rule, or S6-4b concurrency
change is authorized by this document.

The reconciled projection now identifies the current map, selected world zone,
and exact Raider location separately. Exact-location shared participation remains
unchanged.

## Vocabulary

| Term | Meaning | Authority |
|---|---|---|
| `WorldId` | One live authoritative raid instance with one server timeline, one condition, one selected zone, shared opportunities, one robot and its admitted actual Raiders. | Runtime identity |
| `MapId` | The validated route/location graph used by that world. A map can have more than one potential route or zone grouping. | Versioned data |
| `ZoneId` | The selected AFK-original world zone identity. It is not the Raider's current node and does not broaden event eligibility by itself. | Lore/domain identity |
| `LocationId` | One exact graph node used by co-presence, search, hazard, robot and extraction eligibility. | Authoritative gameplay location |
| Condition | Shared environmental condition/danger selected for the world, such as Light Fog or Overtime Red. It is not a map or zone. | `RaidConditions` |

The legacy `RaidProjection.Location` field currently carries the selected zone
name. `MapId`, `ZoneId`, `ZoneName`, and `ExactLocation` are now explicit so
future clients and persistence do not infer a route node from the legacy name.

## Current world

Current map ID: `desperanza-surface-route-v1`.

Current selected zone IDs:

| Stable ID | Player-facing name |
|---|---|
| `damp_battlegrounds` | Damp Battlegrounds |
| `arc_ruins` | Chassis Graveyard |
| `stella` | The Staycation Celebration |

These IDs preserve the stable identities in
[zones.md](lore/entities/zones.md). Zone wrappers provide AFK identity; they do
not currently replace or alter the route graph.

Exact location IDs/names in the one current map:

| Location ID | Current name | Connected locations |
|---|---|---|
| `entry_tunnel` | Entry Tunnel | `market` |
| `market` | Market | `entry_tunnel`, `salvage_yard`, `service_depot`, `extraction_platform` |
| `salvage_yard` | Salvage Yard | `market`, `extraction_platform` |
| `service_depot` | Service Depot | `market`, `extraction_platform` |
| `extraction_platform` | Extraction Platform | `market`, `salvage_yard`, `service_depot` |

The runtime currently uses the display names as stable location keys. The
Location IDs above are the target migration vocabulary; a future migration must
pin aliases and restore behavior rather than silently changing saved
opportunity/thread/location references.

## Current shared-event rule

Shared participation remains exact-location at the server commit/join cutoff:

```text
same WorldId
+ same current LocationId
+ actual admitted participant
+ event still open
+ eligible activity/state
```

Same `MapId`, `ZoneId`, condition, danger, or nearby graph edge does not make
Raiders co-present. Traveling Raiders are not present at their origin.

A future same-zone rule is a separate product/balance decision. It must define:

- zone membership and whether it is route-distance or district grouping;
- late join and interruption behavior;
- which event types use zone versus exact location;
- privacy and UI wording;
- how deadlines, hazard impacts, loot finite stock, and robot state remain
  one authoritative object.

## Current projection contract

`RaidProjection` now exposes:

```text
MapId
ZoneId
ZoneName
ExactLocation
```

alongside the historical `Location` field. `ExactLocation` is the owner's
current graph node. `PlayerView.Location`, opportunity location, robot location
and hazard location remain exact-location facts.

The normal UI may show zone and exact location when useful. It must not expose
an internal map/version ID as a primary label.

## Future map definition

The first data-model extension should define:

```text
MapDefinition
  MapId
  SchemaVersion
  DisplayName
  Locations[]
    LocationId
    DisplayName
    ConnectedLocationIds[]
    OpportunityIds[]
    RobotSpawnRules[]
    HazardEligibility
  DefaultRouteRules
  ContentVersion
```

Validation must fail on:

- duplicate or empty IDs;
- unknown references;
- disconnected required graph nodes;
- no extraction path from any required field location;
- duplicate opportunity location ownership;
- robot/opportunity/event references to a missing location;
- incompatible content/schema versions;
- route changes without an approved deterministic selection baseline.

The current five-location graph should be the first data fixture before adding a
new route. Its generated event/state hash must remain identical when converted
to data.

## Expansion order

1. **Schema-only proof**
   - Add the `WorldId`/`MapId`/`ZoneId`/`LocationId` contract and explicit
     projection fields.
   - Pin the current graph and zone IDs as validated data.
   - Preserve exact same-location eligibility and all timing/outcomes.
2. **Telemetry**
   - Record map, zone, exact location, committed event, participant count and
     shared outcome in crossing metrics.
   - Keep presentation-only ambient rows out of shared committed outcomes.
3. **Route extensions within one map**
   - Add reviewed links/locations only after deterministic route and balance
     tests.
   - Preserve the existing graph nodes, stable IDs and extraction semantics.
4. **A new map or separate world pool**
   - Requires S6-4b bounded multi-world concurrency, population/fairness
     telemetry, validated public admission, quiet-world migration policy and
     separate content/balance approval.
   - Never teleport, copy, strand or represent saved Raiders as live
     participants.

## Content and scale gates

The lore zone list is a content reference, not a queue of approved maps.
`Buried City`, `The Breach`, `Sunken Highrise`, `Forgotten Fields`, bosses,
stronger robots, new loot and chained events remain separately authored and
balance-gated.

Opening a second active map also requires:

- a measured human population;
- bounded map assignment and solo fallback;
- no private inventory/history in matching;
- explicit S6-4b lock/shard/fairness behavior;
- no duplicate active world for an account;
- restart and settlement parity across map worlds;
- removal/deletion/retention policy for map/event telemetry.

AI-directed map events or AI agents remain unapproved future options. Any model
choice still needs server validation, explicit recording, privacy review,
deterministic fallback, and separate human/AI telemetry.

## Rules/version boundary

Adding `MapId`/`ZoneId`/`ZoneName`/`ExactLocation` as explicit projection
metadata does not change rules. Opening/closing a route, changing travel edges,
loot/robot locations, shared eligibility, admission grouping, or condition mix
is a gameplay/balance change and requires a new bounded rules/version slice.
