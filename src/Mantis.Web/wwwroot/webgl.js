const vertex = `#version 300 es
layout(location = 0) in vec3 position;
layout(location = 1) in vec3 normal;
layout(location = 2) in vec4 color;
layout(location = 3) in vec2 uv;
layout(location = 4) in mat4 model;
layout(location = 8) in vec4 tint;
uniform mat4 viewProjection;
out vec4 albedo;
out vec2 coord;

void main() {
    gl_Position = viewProjection * model * vec4(position, 1.0);
    // The shared projection uses a 0..1 depth range. WebGL expects -1..1.
    gl_Position.z = 2.0 * gl_Position.z - gl_Position.w;
    vec3 sun = normalize(vec3(-.5, 1., .35));
    float light = all(equal(normal, vec3(0.))) ? 1.
        : .58 + .42 * max(0., dot(normalize(mat3(model) * normal), sun));
    albedo = color * tint * vec4(vec3(light), 1.);
    coord = uv;
}`;

const fragment = `#version 300 es
precision highp float;
uniform sampler2D atlas;
in vec4 albedo;
in vec2 coord;
out vec4 pixel;

void main() {
    pixel = albedo * texture(atlas, coord);
    if (pixel.a < .01) discard;
}`;

export function createRenderer(canvas, runtime) {
    const gl = canvas.getContext('webgl2', { alpha: false, antialias: false });
    if (!gl) throw new Error('WebGL 2 is unavailable. Enable graphics acceleration or use a browser with software rendering.');

    const program = gl.createProgram();
    function addShader(type, source) {
        const shader = gl.createShader(type);
        gl.shaderSource(shader, source);
        gl.compileShader(shader);
        if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(shader));
        gl.attachShader(program, shader);
        gl.deleteShader(shader);
    }
    addShader(gl.VERTEX_SHADER, vertex);
    addShader(gl.FRAGMENT_SHADER, fragment);
    gl.linkProgram(program);
    if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(program));
    gl.useProgram(program);
    const vp = gl.getUniformLocation(program, 'viewProjection');
    gl.enable(gl.DEPTH_TEST);
    gl.depthFunc(gl.LEQUAL);
    gl.enable(gl.BLEND);
    gl.blendFuncSeparate(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA, gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
    gl.bindTexture(gl.TEXTURE_2D, gl.createTexture());
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.NEAREST);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.NEAREST);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);

    const meshes = [], instances = [];
    const stats = { drawCalls: 0, uploadedBytes: 0 };
    function setTexture(data, width, height) {
        gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, width, height, 0, gl.RGBA, gl.UNSIGNED_BYTE,
            runtime.localHeapViewU8(), data >>> 0);
        stats.uploadedBytes += width * height * 4;
    }

    // .NET owns the source data. WebGL copies directly from the current wasm
    // heap within each synchronous import, so growing the heap is safe.
    function upload(target, slot, src, bytes, mode) {
        gl.bindBuffer(target, slot.buffer);
        if (slot.capacity >= bytes) {
            gl.bufferSubData(target, 0, runtime.localHeapViewU8(), src >>> 0, bytes);
        } else {
            gl.bufferData(target, runtime.localHeapViewU8(), mode, src >>> 0, bytes);
            slot.capacity = bytes;
        }
        stats.uploadedBytes += bytes;
    }

    function setMesh(id, vertices, byteLength, indices, count) {
        const mesh = meshes[id] ??= {
            vao: gl.createVertexArray(),
            vertex: { buffer: gl.createBuffer() },
            index: { buffer: gl.createBuffer() }
        };
        gl.bindVertexArray(mesh.vao);
        upload(gl.ARRAY_BUFFER, mesh.vertex, vertices, byteLength, gl.STATIC_DRAW);
        upload(gl.ELEMENT_ARRAY_BUFFER, mesh.index, indices, count * 4, gl.STATIC_DRAW);
        mesh.count = count;
        // Vertex: XYZ, normal, RGBA, UV. Instance: 4x4 model matrix, RGBA.
        for (let i = 0; i < 9; i++) gl.enableVertexAttribArray(i);
        gl.vertexAttribPointer(0, 3, gl.FLOAT, false, 48, 0);
        gl.vertexAttribPointer(1, 3, gl.FLOAT, false, 48, 12);
        gl.vertexAttribPointer(2, 4, gl.FLOAT, false, 48, 24);
        gl.vertexAttribPointer(3, 2, gl.FLOAT, false, 48, 40);
        for (let i = 4; i < 9; i++) gl.vertexAttribDivisor(i, 1);
    }

    function setInstances(id, data, count) {
        const group = instances[id] ??= { buffer: gl.createBuffer() };
        upload(gl.ARRAY_BUFFER, group, data, count * 80, gl.DYNAMIC_DRAW);
        group.count = count;
    }

    function submit(matrix, color, draws, count) {
        const data = runtime.localHeapViewF32(), ids = runtime.localHeapViewI32();
        const p = color >>> 2, start = draws >>> 2;
        gl.viewport(0, 0, canvas.width, canvas.height);
        gl.clearColor(data[p], data[p + 1], data[p + 2], data[p + 3]);
        gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
        // Column-major GLSL reads System.Numerics row vectors transposed.
        gl.uniformMatrix4fv(vp, false, data, matrix >>> 2, 16);
        for (let i = start; i < start + count; i += 2) {
            const mesh = meshes[ids[i]], group = instances[ids[i + 1]];
            gl.bindVertexArray(mesh.vao);
            if (mesh.group !== group) {
                gl.bindBuffer(gl.ARRAY_BUFFER, group.buffer);
                for (let j = 0; j < 5; j++)
                    gl.vertexAttribPointer(j + 4, 4, gl.FLOAT, false, 80, j * 16);
                mesh.group = group;
            }
            gl.drawElementsInstanced(gl.TRIANGLES, mesh.count, gl.UNSIGNED_INT, 0, group.count);
        }
        stats.drawCalls = count / 2;
    }
    runtime.setModuleImports('renderer', { setTexture, setMesh, setInstances, submit });
    return stats;
}
