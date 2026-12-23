# Camera Memory Card Rollover

Assign an ordered synthetic shot list to memory cards and report rollover points, over-capacity shots, and card headroom.

![Excerpt of the sample command output](docs/demo.webp)

## Run

Install the .NET 8 SDK and run these commands from the repository root.

```sh
dotnet build --nologo -c Release
dotnet bin/Release/net8.0/App.dll sample.json
```

List the available cards in the order you plan to use them. Provide each card capacity and reserve in bytes, then list shots in capture order. Headroom is the usable space left after accounting for the reserve and assigned shots.

A shot stays on the current card if it fits. Otherwise the planner advances to the first later card that can hold that shot. It reports skipped cards. A rejected shot leaves the current card available for a smaller shot. The planner uses the explicit shot sizes in the input.

## Verify

After building, run `python check.py` with Python 3.11 or newer.
The checks cover the sample, edge cases, and invalid inputs.

## Report field `strandedBytes`

Usable bytes left behind on earlier cards after rolling forward, excluding reserved capacity.

Every JSON object must have unique field names, including nested records.
