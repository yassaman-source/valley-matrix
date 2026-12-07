using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Valley.AI;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Valley.UnityLayer
{
    /// <summary>
    /// ILLMRuntime backed by the native iOS plugin. The C API is specified in
    /// UnityProject/NativeContract/ValleyLLM.h. Anywhere else (Editor, Android, desktop) it throws
    /// NotSupportedException, which AiGateway turns into "no AI" so the scripted fallbacks run.
    /// UNVERIFIED: not compiled or run on a device yet.
    /// </summary>
    public sealed class IosLlmRuntime : ILLMRuntime
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern int valley_llm_init(string modelPath, int contextTokens);
        [DllImport("__Internal")] private static extern int valley_llm_generate(string prompt, int maxTokens, float temperature, byte[] outBuffer, int outCapacity);
        [DllImport("__Internal")] private static extern void valley_llm_cancel();
        [DllImport("__Internal")] private static extern void valley_llm_shutdown();
        [DllImport("__Internal")] private static extern int valley_thermal_state();

        /// <summary>0 nominal, 1 fair, 2 serious, 3 critical (NSProcessInfo.thermalState).</summary>
        public static int ThermalState { get { return valley_thermal_state(); } }

        private readonly object gate = new object();
        private bool ready;

        public bool Initialize(string modelPath, int contextTokens)
        {
            lock (gate)
            {
                ready = valley_llm_init(modelPath, contextTokens) == 0;
                return ready;
            }
        }

        public Task<string> GenerateAsync(string prompt, GenParams p, CancellationToken ct)
        {
            if (!ready) throw new InvalidOperationException("LLM not initialized");
            ct.Register(valley_llm_cancel);
            // Blocking native call on a worker thread. Never call it from the main thread.
            return Task.Run(() =>
            {
                lock (gate)
                {
                    var buffer = new byte[4096];
                    int written = valley_llm_generate(prompt, p.MaxTokens, p.Temperature, buffer, buffer.Length);
                    if (written < 0) throw new InvalidOperationException("native error " + written);
                    return Encoding.UTF8.GetString(buffer, 0, Math.Min(written, buffer.Length - 1));
                }
            });
        }

        public void Shutdown() { lock (gate) { ready = false; valley_llm_shutdown(); } }
#else
        /// <summary>Always 0 (nominal) outside an iOS device build.</summary>
        public static int ThermalState { get { return 0; } }
        public bool Initialize(string modelPath, int contextTokens) { return false; }
        public Task<string> GenerateAsync(string prompt, GenParams p, CancellationToken ct)
        {
            throw new NotSupportedException("Native LLM is only available on iOS device builds.");
        }
        public void Shutdown() { }
#endif
    }
}
