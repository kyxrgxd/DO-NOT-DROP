# Platform Zero · Engineering notes

[Play on Windows](https://github.com/kyxrgxd/DO-NOT-DROP/releases/tag/v0.7.0) · [Project overview](../README.md) · [Reproduce the checks](CHECKS.md)

**DO NOT DROP** is a first-person horror game for one to four players. The player interface is in Russian. One crew runs the lost property office on a station platform where a train has arrived 23 years late. Every shift ends at the same counter. What counts as a successful delivery changes with each ticket.

![A suitcase at the lost property counter](shots/counter.png)

## Who decides whether a throw connected?

A player can throw a glass container into a colleague’s hands. A catch keeps it worth two seats. A collision can break it and add a second trip. A handoff, throw and departure can all be requested during the same frame.

[DepotGame](../Assets/Depot/Application/DepotGame.cs) translates keyboard, mouse and voice input into commands. [Shift](../Assets/Depot/Simulation/Shift.cs) consumes one command per active player, processes movement and resolves the interactions. Only the host advances this state. A solo run uses the same path locally.

- A long frame is split into steps no larger than 1/30 second. One-shot actions are consumed on the first step.
- A recipient cannot immediately act on a newly received case in the same step. The train also checks whether departure was available **before** the crew started interacting. Two people pressing the same key cannot turn the last delivery into an accidental departure in that step.
- [Departure](../Assets/Depot/Simulation/Contracts/Departure.cs) records who made it back to platform 00. If someone is outside, the crew has up to twelve seconds to wait, cancel or go back for them. The service book credits only players who boarded.

[LanRoom](../Assets/Depot/Networking/LanRoom.cs) distributes snapshots over TCP. Round identifiers prevent stale inputs crossing into another shift. Clients smooth the local camera and render their own views. This is a trusted LAN game. There is no public matchmaking, encryption, or host migration.

## One radio call, two different audiences

A voice can guide another player across a corridor and give the caller away to the Listener. The [voice pipeline](../Assets/Depot/Voice) carries mono PCM in 20 ms frames, separate from the JSON snapshots. The host can route speech between two telephones even when the players are out of proximity range. It also computes a sound level from the samples.

The [hearing system](../Assets/Depot/Simulation/Hearing/HearingSystem.cs) uses a small Unity Entities buffer and a synchronous Burst-compiled reduction. For each sound it subtracts distance and an extra penalty for intervening rooms from the sound’s range. A tie keeps the earlier event. The system needs one target for the current step, so an asynchronous job queue would add a dependency for little work. All eight character identities share the same two active visitor slots per shift.

## A floor plan the artist can edit

The [map](../Assets/Depot/Simulation/StationMap.cs) locates sixteen rooms on a grid. The walls have independent depths and clipped corners. A door connects the walkable areas on both sides. A seeded route selects connections and goals. In the [scene](../Assets/Scenes/Platform00.unity), the designer can move or rotate 51 furniture anchors. The editor checks occupancy and clear paths before accepting a room configuration.

The same geometry feeds player collision, line of sight, path queries and [the station renderer](../Assets/Depot/Station/Station.cs). A pier, apartment and cinema can reuse a furniture footprint with different meshes. The [ticket catalogue](../Assets/Depot/Resources/Tickets.asset) keeps player-facing labels and instructions editable.

| A rule the team can use | Implementation |
|---|---|
| A second player can lure a toy boat away with another whistle. | [Ferry](../Assets/Depot/Simulation/Contracts/Ferry.cs) chooses a caller for each boat within two open connections. The host owns the path. Guests receive positions, motion flags and destinations. |
| A teammate can damage the film while trying to help. | [Cinema](../Assets/Depot/Simulation/Contracts/Cinema.cs) tests direction, distance and line of sight. Once the reel is loaded, the crew can light two different screens at once. |
| Light attracts one creature while eye contact stops another. | [Passenger rules](../Assets/Depot/Simulation/Encounters/PassengerRules.cs) and [visitor movement](../Assets/Depot/Simulation/Visitors.cs) use the local conditions of the current contract. |

![A crew member in the harbour during a surge](shots/relay.png)

## From a C# model to a close-up

[CastSculpt](../Assets/Depot/Cast/CastSculpt.cs) builds a mesh for each articulated part. Paint and surface information travel in vertex data. A [shared shader](../Assets/Depot/Station/Resources/DepotEnamel.shader) handles the finishes. The visitor on an archive card uses the same character construction and pose code as the one that chased the player.

[SoundBank](../Assets/Depot/Audio/SoundBank.cs) synthesises the sound library at load time. The river’s pressure release and the cinema’s damaged film loop are [short cues](../Assets/Depot/Audio/RiverSounds.cs). They return at the creature’s position during a shift.

## Reproducing a run

Open Unity **6000.6.8f1** with Windows build support and choose **DO NOT DROP → Open Platform 00**. In the shift settings, enable **Lock Preview Seed**. Select the corresponding ticket in Play mode. Seed 6 is useful for the harbour relay and seed 8 for the cinema.

The menu command **DO NOT DROP → Build Windows x64** runs the simulation checks, loads the ticket catalogue and instantiates the casts. The optional diagnostic build compiles scripted input drivers under `DEPOT_TEST`. The distributable excludes those drivers.

[Unity instructions](UNITY.md) · [Network and voice](NETWORKING.md) · [Verification limits](CHECKS.md)
