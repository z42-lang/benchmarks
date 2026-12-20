export async function load({names}) {
    const {default:init, Z42VM} = await import('/z42.js');
    await init();
    const packages = new Map();
    for (const name of names.filter(n => n.endsWith('.zpkg'))) {
        packages.set(name, new Uint8Array(await (await fetch(name)).arrayBuffer()));
    }
    const version = 'Z42 interp';
    const measure = (id, data, loops, warmup) => {
        let out = '', start, end;
        const decoder = new TextDecoder();
        const vm = new Z42VM({fileResolver:name => packages.get(name), stdoutHandler(bytes) {
            const stamp = performance.now();
            const text = decoder.decode(bytes);
            if (text.trim() === 'warmup') globalThis.benchMark('warmup');
            else if (text.trim() === 'begin') {
                globalThis.benchMark('begin');
                start = performance.now();
            }
            else if (text.trim() === 'end') {
                end = stamp;
                globalThis.benchMark('end');
            }
            else out += text;
        }});
        try {
            vm.runApp('candidate.zpkg', undefined, [data, String(loops), String(warmup), id, 'browser']);
            if (!(end >= start)) throw Error("Missing WASM timing markers");
            return JSON.stringify({...JSON.parse(out), wall_ns:Math.round((end-start)*1e6)});
        } finally { vm.dispose(); }
    };
    return {measure, version};
}
