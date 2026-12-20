export async function load({variant}) {
    const {dotnet} = await import('/dotnet.js');
    const interpreter = variant === 'csharp-interp';
    if (interpreter) dotnet.withRuntimeOptions([
        '--no-jiterpreter-traces-enabled',
        '--no-jiterpreter-interp-entry-enabled',
        '--no-jiterpreter-jit-call-enabled'
    ]);
    const runtime = await dotnet.create();
    // Mono's internal diagnostics can change across releases. Fail closed if
    // the runtime cannot confirm the mode requested for this exact page.
    const options = runtime.INTERNAL.jiterpreter_get_options();
    const jiterpreter = {};
    for (const key of ['enableTraces', 'enableInterpEntry', 'enableJitCall']) {
        if (options[key] !== Number(!interpreter)) throw Error(variant + ': unexpected ' + key);
        jiterpreter[key] = options[key];
    }
    const app = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
    const measure = app.Program.Measure;
    const version = app.Program.Version();
    return {measure, version, jiterpreter};
}
