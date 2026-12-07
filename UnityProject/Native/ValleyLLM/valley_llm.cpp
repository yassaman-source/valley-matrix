// Valley AI native LLM plugin: thin wrapper over llama.cpp (MIT) implementing
// UnityProject/NativeContract/ValleyLLM.h. One model at a time; switching models = shutdown then init.
#include "../../NativeContract/ValleyLLM.h"
#include "llama.h"

#include <atomic>
#include <cstdio>
#include <cstring>
#include <mutex>
#include <string>
#include <vector>

namespace {
std::mutex g_mutex;
std::atomic<bool> g_cancel{false};
bool g_backend = false;
llama_model* g_model = nullptr;
llama_context* g_ctx = nullptr;
std::vector<llama_token> g_cached; // tokens currently in the KV cache (sequence 0)

void quietLog(ggml_log_level, const char*, void*) {}

void freeAll() {
    if (g_ctx) { llama_free(g_ctx); g_ctx = nullptr; }
    if (g_model) { llama_model_free(g_model); g_model = nullptr; }
    g_cached.clear();
}

// Cut a trailing incomplete UTF-8 sequence so C# never sees broken characters.
size_t utf8SafeLen(const std::string& s) {
    size_t n = s.size();
    size_t i = n;
    int back = 0;
    while (i > 0 && back < 4) {
        unsigned char c = (unsigned char)s[i - 1];
        if ((c & 0xC0) == 0x80) { i--; back++; continue; }
        int need = (c >= 0xF0) ? 4 : (c >= 0xE0) ? 3 : (c >= 0xC0) ? 2 : 1;
        if (need > back + 1) return i - 1; // incomplete lead byte + continuations
        return n;
    }
    return n;
}
} // namespace

extern "C" {

int valley_llm_init(const char* modelPath, int contextTokens) {
    if (!modelPath || contextTokens < 64) return -2;
    std::lock_guard<std::mutex> lock(g_mutex);
    freeAll();
    if (!g_backend) { llama_log_set(quietLog, nullptr); llama_backend_init(); g_backend = true; }

    llama_model_params mp = llama_model_default_params();
#ifdef __APPLE__
    mp.n_gpu_layers = 99;
#else
    mp.n_gpu_layers = 0;
#endif
    g_model = llama_model_load_from_file(modelPath, mp);
    if (!g_model) return -3;

    llama_context_params cp = llama_context_default_params();
    cp.n_ctx = (uint32_t)contextTokens;
    cp.n_batch = 512;
    cp.n_threads = 4;
    cp.n_threads_batch = 4;
    g_ctx = llama_init_from_model(g_model, cp);
    if (!g_ctx) { freeAll(); return -4; }
    g_cancel = false;
    return 0;
}

int valley_llm_generate(const char* prompt, int maxTokens, float temperature,
                        unsigned char* outBuffer, int outCapacity) {
    if (!prompt || !outBuffer || outCapacity < 2 || maxTokens < 1) return -2;
    std::lock_guard<std::mutex> lock(g_mutex);
    if (!g_model || !g_ctx) return -1;
    g_cancel = false;

    const llama_vocab* vocab = llama_model_get_vocab(g_model);
    const int nCtx = (int)llama_n_ctx(g_ctx);

    // Tokenize (ChatML control tokens like <|im_start|> must be parsed).
    int plen = (int)std::strlen(prompt);
    std::vector<llama_token> toks(plen + 16);
    int n = llama_tokenize(vocab, prompt, plen, toks.data(), (int)toks.size(), true, true);
    if (n < 0) {
        toks.resize(-n);
        n = llama_tokenize(vocab, prompt, plen, toks.data(), (int)toks.size(), true, true);
    }
    if (n <= 0) return -3;
    toks.resize(n);
    if (n + 1 >= nCtx) return -4;
    int room = nCtx - n - 1;
    if (maxTokens > room) maxTokens = room;

    // Reuse the KV prefix shared with the previous prompt (system prompt is usually identical).
    llama_memory_t mem = llama_get_memory(g_ctx);
    size_t common = 0;
    while (common < g_cached.size() && common < toks.size() - 1 && g_cached[common] == toks[common]) common++;
    if (common < g_cached.size()) {
        if (!llama_memory_seq_rm(mem, 0, (llama_pos)common, -1)) { llama_memory_clear(mem, true); common = 0; }
    }
    g_cached.resize(common);

    // Decode the new part of the prompt in batches.
    size_t pos = common;
    while (pos < toks.size()) {
        int chunk = (int)std::min<size_t>(512, toks.size() - pos);
        llama_batch b = llama_batch_get_one(toks.data() + pos, chunk);
        if (llama_decode(g_ctx, b) != 0) { llama_memory_clear(mem, true); g_cached.clear(); return -5; }
        for (int i = 0; i < chunk; i++) g_cached.push_back(toks[pos + i]);
        pos += chunk;
        if (g_cancel) { outBuffer[0] = 0; return 0; }
    }

    llama_sampler* smpl = llama_sampler_chain_init(llama_sampler_chain_default_params());
    if (temperature <= 0.0f) {
        llama_sampler_chain_add(smpl, llama_sampler_init_greedy());
    } else {
        llama_sampler_chain_add(smpl, llama_sampler_init_top_k(40));
        llama_sampler_chain_add(smpl, llama_sampler_init_top_p(0.9f, 1));
        llama_sampler_chain_add(smpl, llama_sampler_init_temp(temperature));
        llama_sampler_chain_add(smpl, llama_sampler_init_dist(LLAMA_DEFAULT_SEED));
    }

    std::string out;
    const std::string stop = "<|im_end|>";
    int rc = 0;
    for (int i = 0; i < maxTokens; i++) {
        if (g_cancel) break;
        llama_token t = llama_sampler_sample(smpl, g_ctx, -1);
        if (llama_vocab_is_eog(vocab, t)) break;
        char piece[256];
        int pl = llama_token_to_piece(vocab, t, piece, sizeof(piece), 0, false);
        if (pl > 0) out.append(piece, pl);
        size_t sp = out.find(stop);
        if (sp != std::string::npos) { out.resize(sp); break; }
        llama_batch b = llama_batch_get_one(&t, 1);
        if (llama_decode(g_ctx, b) != 0) { rc = -5; break; }
        g_cached.push_back(t);
    }
    llama_sampler_free(smpl);
    if (rc < 0) { llama_memory_clear(mem, true); g_cached.clear(); return rc; }

    size_t len = utf8SafeLen(out);
    if (len > (size_t)outCapacity - 1) { len = (size_t)outCapacity - 1; out.resize(len); len = utf8SafeLen(out); }
    std::memcpy(outBuffer, out.data(), len);
    outBuffer[len] = 0;
    return (int)len;
}

void valley_llm_cancel(void) { g_cancel = true; }

void valley_llm_shutdown(void) {
    g_cancel = true;
    std::lock_guard<std::mutex> lock(g_mutex);
    freeAll();
}

#ifndef __APPLE__
int valley_thermal_state(void) { return 0; }
#endif

} // extern "C"
