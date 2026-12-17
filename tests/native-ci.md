# Native graphics smoke test

On an Ubuntu Linux runner with the .NET 10 SDK, run these commands from the repository root.

```sh
sudo apt-get update
sudo apt-get install -y libvulkan1 mesa-vulkan-drivers xvfb xauth xdotool python3-pil
dotnet build src/Mantis.Cli -c Release
dotnet build src/Mantis.Desktop -c Release
/usr/bin/python3 tests/native-smoke.py
```

A Release build of the full solution also builds both projects. If you use a virtual environment, install Pillow there and run the script with its Python interpreter.

The test selects Mesa Lavapipe from `/usr/share/vulkan/icd.d`. For a custom Mesa installation, export `VK_DRIVER_FILES` with the absolute path to its `lvp_icd*.json` manifest. The reported adapter must be Lavapipe or llvmpipe. The runner needs no physical GPU or existing display.

The test checks three paths in sequence.

1. It records a verified CLI trace, captures both camera views at spawn and every replay input, and checks each native state against the trace. At 512 × 288 it compares the key and gate areas when the player is clear. A second render of tick 165 through the CLI must reproduce the 3D pixels and write a matching metadata sidecar.
2. It checks breach visibility, crossing, draw calls and the bytes uploaded for a single rebuilt chunk. Timing checks cover consistency only. Software rendering speeds depend on the runner.
3. It launches the interactive host in a private Xvfb display. Xdotool targets the host window by process ID, collects the key, switches from 2D to 3D, opens the gate, moves to the exit and quits. The host must return a completed state and exit successfully.

The trace, PNGs and sidecar live in a temporary directory and are removed on exit.
