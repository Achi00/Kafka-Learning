# Kafka-Learning

### Rides.Api handlers

HTTP in, event out. They use the outbox only.

### Trips.Worker handlers
event in, event out. They use the inbox (the incoming event might be duplicate) and the outbox (they publish `TripCreated`).
Trips.Workers RideRequestedHandler uses both inbox and outbox

# Trip versions

Determines how many changes it has gone through. All trips start with default `Version = 1`.

| Dispatch | Receives | Meaning | Action |
|---|---|---|---|
| Nothing | `TripCreated` V1 | Normal start | Apply |
| V1 | `TripCancelled` V2 | Next in sequence | Apply; stop matching |
| V2 | `TripCreated` V1 | Old: replay or duplicate | Ignore |
| V1 | `SomeEvent` V3 | Gap: V2 is missing | Do not apply |
| Nothing | `TripCancelled` V2 | V1 has not arrived | Record cancellation; ignore `TripCreated` when it arrives |

