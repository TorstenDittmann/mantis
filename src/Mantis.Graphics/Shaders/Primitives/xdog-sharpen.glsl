// Adapted from https://vgpu.sh/primitives/flow-xdog-lines (MIT).
float vgpuXdogSharpen(float narrow, float wide, float amount) {
    return narrow + amount * (narrow - wide);
}
