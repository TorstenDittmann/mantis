// Adapted from https://vgpu.sh/primitives/flow-xdog-lines (MIT).
float vgpuXdogThreshold(float value, float threshold, float sharpness) {
    return 1. + tanh(sharpness * min(value - threshold, 0.));
}
