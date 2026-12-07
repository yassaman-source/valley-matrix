// ValleyLLM.h : C contract between Unity (C#) and the native iOS LLM plugin.
// Owner of the implementation: the "Noema AI" agent. Owner of the C# side: Valley.UnityLayer.IosLlmRuntime.
// Copy this header and the implementation into UnityProject/Assets/Plugins/iOS/ when it exists.
// STATUS: contract only, nothing implements it yet.
#ifndef VALLEY_LLM_H
#define VALLEY_LLM_H

#ifdef __cplusplus
extern "C" {
#endif

// Loads the model. modelPath is an absolute path (e.g. under Application.persistentDataPath or the app bundle).
// contextTokens: context window to allocate (keep small, memory is shared with graphics).
// Returns 0 on success, negative on error. Safe to call again after valley_llm_shutdown.
int valley_llm_init(const char* modelPath, int contextTokens);

// BLOCKING generation; C# calls it on a worker thread, never the main thread.
// prompt: UTF-8, NUL-terminated.
// Writes UTF-8 into outBuffer, always NUL-terminated and truncated to outCapacity-1 bytes.
// Returns the number of bytes written (excluding the NUL), or a negative error code.
// If valley_llm_cancel() is called during generation, return what exists so far (or 0).
int valley_llm_generate(const char* prompt, int maxTokens, float temperature, unsigned char* outBuffer, int outCapacity);

// Requests the running generation to stop as soon as possible. Callable from any thread.
void valley_llm_cancel(void);

// Device thermal state for the C# TokenBudget: 0 nominal, 1 fair, 2 serious, 3 critical
// (map from NSProcessInfo.thermalState). Callable from any thread. Cheap.
int valley_thermal_state(void);

// Frees the model. After this, valley_llm_generate must return a negative error.
void valley_llm_shutdown(void);

#ifdef __cplusplus
}
#endif
#endif
