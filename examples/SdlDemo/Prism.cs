using System.Runtime.InteropServices;

// Prism 0.18.3. The demo ships the Windows x64 runtime. Other hosts can
// supply an ABI-compatible native library through the normal loader path.
sealed partial class Prism : IDisposable
{
    nint context, backend;
    public bool Enabled => backend != 0;

    public void Toggle()
    {
        if (Enabled) { Dispose(); return; }
        try
        {
            var config = prism_config_init();
            context = prism_init(ref config);
            if (context != 0) backend = prism_registry_create_best(context);
            if (!Enabled)
            {
                Dispose();
                Console.Error.WriteLine("Prism could not initialize a speech backend.");
            }
        }
        catch (Exception e) when (e is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            Console.Error.WriteLine(e.Message);
            Dispose();
        }
    }

    public void Say(string text)
    {
        if (Enabled && prism_backend_output(backend, text, 0) != 0)
            Console.Error.WriteLine("Prism could not deliver the announcement. Press F3 twice to reconnect.");
    }

    public void Dispose()
    {
        if (backend != 0) prism_backend_free(backend);
        if (context != 0) prism_shutdown(context);
        context = backend = 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Config
    {
        public byte Version;
        public nint Registry, Availability, Userdata;
        public uint PollInterval, DebounceSamples;
        public byte AutoPowerManage;
        public nint BaselineCallback;
    }

    public static void CheckRuntime()
    {
        if (!OperatingSystem.IsWindows() || RuntimeInformation.ProcessArchitecture != Architecture.X64) return;
        // Verify the shipped ABI without starting a reader or requesting speech.
        _ = prism_config_init();
        var library = NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory, "prism.dll"));
        try
        {
            foreach (string name in new[] { nameof(prism_init), nameof(prism_registry_create_best),
                nameof(prism_backend_output), nameof(prism_backend_free), nameof(prism_shutdown) })
                _ = NativeLibrary.GetExport(library, name);
        }
        finally { NativeLibrary.Free(library); }
    }

    [LibraryImport("prism")] private static partial Config prism_config_init();
    [LibraryImport("prism")] private static partial nint prism_init(ref Config config);
    [LibraryImport("prism")] private static partial nint prism_registry_create_best(nint context);
    [LibraryImport("prism", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int prism_backend_output(nint backend, string text, byte interrupt);
    [LibraryImport("prism")] private static partial void prism_backend_free(nint backend);
    [LibraryImport("prism")] private static partial void prism_shutdown(nint context);
}
