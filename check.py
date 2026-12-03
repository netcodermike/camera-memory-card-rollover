"""Verify sample output and malformed inputs with an already built project."""
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parent
COMMAND = ["dotnet", str(ROOT / "bin/Release/net8.0/App.dll")]


def run(path, expected_code=0):
    result = subprocess.run([*COMMAND, str(path)], cwd=ROOT, text=True, capture_output=True, timeout=20)
    assert result.returncode == expected_code, (result.returncode, result.stdout, result.stderr)
    return json.loads(result.stdout) if expected_code == 0 else result.stderr.strip()


def variant(data, expected_code=0):
    with TemporaryDirectory() as directory:
        path = Path(directory) / "input.json"
        path.write_text(json.dumps(data), encoding="utf-8")
        return run(path, expected_code)


sample = json.loads((ROOT / "sample.json").read_text(encoding="utf-8"))
report = run(ROOT / "sample.json")
assert variant({}, 2), "Expected a clear error for missing input fields"

assert (report["assigned"], report["rejectedCount"]) == (4, 2)
assert report["rollovers"] == [{"beforeShot": "Drone pass", "from": "A", "to": "C", "skippedCards": ["B"]}]
assert [row["reason"] for row in report["rejected"]] == ["over-capacity", "insufficient-remaining"]
assert [row["headroomBytes"] for row in report["cards"]] == [0, 4000, 4000]
assert [row["card"] for row in report["assignments"]] == ["A", "A", "C", "C"]
tiny = variant({"cards": [{"id": "A", "capacityBytes": 3, "reserveBytes": 0}],
                "shots": [{"id": "too-big", "bytes": 4}, {"id": "fits", "bytes": 3}]})
assert [row["shot"] for row in tiny["assignments"]] == ["fits"] and tiny["cards"][0]["headroomBytes"] == 0
assert variant({"cards": [], "shots": []}, 2)
assert variant({"cards": [{"id": "A", "capacityBytes": 10, "reserveBytes": 11}], "shots": []}, 2)
print("Sample, edge case and invalid input checks passed.")
