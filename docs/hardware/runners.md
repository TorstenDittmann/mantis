# Run the hardware checks on self-hosted runners

[hardware.yml](../../.github/workflows/hardware.yml) runs the build, the unit suite, every rendering smoke test that works on a physical GPU and an Outpost reference capture at 1920 × 1080 on a Mac with Metal and on a Windows PC with Vulkan. GitHub's hosted runners have no GPU, so these jobs need machines of your own. Start the workflow by hand from the Actions tab and pick `all`, `macos-metal` or `windows-vulkan`. The receipts are uploaded as `hardware-<platform>`.

## Register a runner

Add a runner under the repository's **Settings → Actions → Runners → New self-hosted runner** and give it these labels in addition to the defaults:

| Platform | Labels | Backend |
| --- | --- | --- |
| Apple silicon Mac | `self-hosted`, `macOS`, `ARM64`, `gpu` | Metal |
| Windows PC with a discrete GPU | `self-hosted`, `Windows`, `X64`, `gpu` | Vulkan |

- Run the runner as the signed-in user with `./run.sh` or `run.cmd`, not as a background service. Metal and Vulkan windows and the WebGPU browser need a logged-in desktop session.
- Install Google Chrome, or set `CHROMIUM_PATH` in the runner's `.env` file. Without it the tests download Playwright's Chromium on first use.
- On Windows install Git for Windows, so steps can use `bash`, and the MSVC build tools, which cargo needs to build naga. The [Windows record](windows-webgpu-2026-12-20.md) could not build naga without the linker.
- Keep the machine on AC power with sleep turned off. Close other GPU work during a run: timings from a busy machine are upper bounds.

## What stays manual

- `--confirm-physical`: the workflow leaves it out, because it records a person's check of the adapter. Recapture with it when a reviewed reference is needed.
- Keyboard, mouse, resize and the Steam overlay. They need a person, Screen Recording and Accessibility permission on macOS, and a signed-in Steam client.
- The tests that need `xvfb-run` or `xdotool` (native, command-native, playability, profile, hot-reload, framegraph), the `web` and WorldBench smoke tests, which assert Lavapipe, and `resolution` and `pipeline-cache`, which fail on fast GPUs and in current Chrome for reasons the [Metal record](macos-metal-2026-12-20.md#follow-ups) describes.
