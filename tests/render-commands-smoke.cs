// CI geometry: Check browser render pass commands across heap growth and pending pipelines
// Usage: dotnet run tests/render-commands-smoke.cs [-- artifacts/redline-web]
// Record exactly what the shipping WebAssembly import sends to a pass. A real
// GPU would reject the synthetic buffers and cannot guarantee a pending compile.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using Mantis.TestSupport;

var folder = args.Length == 0 ? Path.Combine(Repo.Root, "src", "Mantis.Gpu", "Browser") : Path.GetFullPath(args.Single());
await using var site = await StaticSite.Start(folder);
var (playwright, browser) = await Browser.Launch();
using var _ = playwright;
await using var __ = browser;
var page = await browser.NewPageAsync();
await page.RouteAsync(site.Url, route => route.FulfillAsync(new() { ContentType = "text/html", Body = "<!doctype html>" }));
await page.GotoAsync(site.Url);
await page.EvaluateAsync("""
    async () => {
        const { install, compiled } = await import(location.href + 'gpu.js');
        const { layout, enums } = await import(location.href + 'layout.js');
        const memory = new WebAssembly.Memory({initial: 1, maximum: 2});
        const calls = [], buffers = ['vertices', 'indices', 'arguments'];
        const recorder = new Proxy({}, {get: (_, name) => (...args) => {
            if (name === 'setBindGroup' && args.length === 5) {
                const [index, group, data, start, count] = args;
                args = [index, group, ...data.subarray(start, start + count)];
            }
            calls.push([name, ...args]);
        }});
        const device = {
            lost: new Promise(() => {}), addEventListener() {},
            createCommandEncoder: () => ({beginRenderPass: () => recorder}),
            createBuffer: () => buffers.shift(), createBindGroup: () => 'group',
            createShaderModule: () => 'shader', createRenderPipeline: () => 'ready',
            createRenderPipelineAsync: async () => 'compiled'
        };
        const adapter = {features: new Set(), limits: {}, requestDevice: async () => device};
        Object.defineProperty(navigator, 'gpu', {value: {requestAdapter: async () => adapter}});
        let api;
        await install({
            localHeapViewU8: () => new Uint8Array(memory.buffer),
            setModuleImports: (_, imports) => api = imports
        }, null, {background: true, pipelineCache: false});

        // Zeroed descriptors suffice for the recording device except the shader handle.
        const pass = api.commandEncoderBeginRenderPass(api.deviceCreateCommandEncoder(), 0);
        const vb = api.deviceCreateBuffer(0, 0), ib = api.deviceCreateBuffer(0, 0), indirect = api.deviceCreateBuffer(0, 0);
        const group = api.deviceCreateBindGroup(0, 0);
        const moduleAt = layout.RenderPipelineDescriptor.vertex + layout.VertexState.module;
        new DataView(memory.buffer).setUint32(moduleAt, api.deviceCreateShaderModule(0, 0), true);
        const ready = api.deviceCreateRenderPipeline(0, 0, false);
        const pending = api.deviceCreateRenderPipeline(0, 0, true);
        const send = (...words) => {
            const address = 1024;
            new Uint32Array(memory.buffer, address).set(words);
            api.renderPassEncoderCommands(pass, address, words.length);
        };
        const uint32 = Number(Object.keys(enums.IndexFormat).find(i => enums.IndexFormat[i] === 'Uint32'));
        send(1, ready, 2, 0, group, 0, 2, 1, group, 4, 0, 256, 512, 768,
             3, 1, vb, 12, 1, 64, 0, 4, uint32, ib, 0, 0, -1, -1,
             5, 12, 3, 0, 21, 6, 36, 3, 2, -2, 123, 7, indirect, 32);
        send(1, pending, 6, 12, 2, 0, 0, 0);
        memory.grow(1);
        send(5, 9, 1, 0, 0, 7, indirect, 4);
        if (!api.takeHeldDraws()) throw Error('Pending pipeline did not hold its frame');
        await compiled();
        send(1, pending, 2, 3, group, 1, 2048, 5, 11, 23, 32, 12);
        api.renderPassEncoderEnd(pass);
        if (api.takeHeldDraws()) throw Error('Completed pipeline still held its frame');
        const expected = [
            ['setPipeline', 'ready'], ['setBindGroup', 0, 'group'], ['setBindGroup', 1, 'group', 0, 256, 512, 768],
            ['setVertexBuffer', 1, 'vertices', 2 ** 32 + 12, 64], ['setIndexBuffer', 'indices', 'uint32', 0, undefined],
            ['draw', 12, 3, 0, 21], ['drawIndexed', 36, 3, 2, -2, 123], ['drawIndexedIndirect', 'arguments', 32],
            ['setPipeline', 'compiled'], ['setBindGroup', 3, 'group', 2048], ['draw', 11, 23, 32, 12], ['end']
        ];
        if (calls.length !== expected.length || calls.some((row, i) =>
            row.length !== expected[i].length || row.some((v, j) => v !== expected[i][j])))
            throw Error('Unexpected render pass calls ' + JSON.stringify(calls));
    }
    """);
Console.WriteLine("All seven render commands, heap growth and pipeline suppression passed.");
