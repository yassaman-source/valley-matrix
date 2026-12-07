// Plugin contract test. Usage: valley_llm_test <tiny.gguf>
#include "../../../NativeContract/ValleyLLM.h"
#include <cstdio>
#include <cstring>
#include <string>
#include <thread>
#include <chrono>

static int fails = 0;
#define CHECK(c) do { if (!(c)) { std::printf("FAIL line %d: %s\n", __LINE__, #c); fails++; } } while (0)

int main(int argc, char** argv) {
    if (argc < 2) { std::printf("need model path\n"); return 2; }
    unsigned char buf[256];
    const char* prompt = "<|im_start|>user\nabc<|im_end|>\n<|im_start|>assistant\n";

    CHECK(valley_llm_generate(prompt, 8, 0.0f, buf, sizeof buf) < 0);   // not initialised
    CHECK(valley_llm_init("/nonexistent.gguf", 256) < 0);
    CHECK(valley_llm_init(argv[1], 256) == 0);

    int n1 = valley_llm_generate(prompt, 16, 0.0f, buf, sizeof buf);
    CHECK(n1 >= 0 && n1 <= 255 && buf[n1] == 0);
    std::string a((char*)buf);
    // greedy is deterministic, also when the KV prefix is reused on the second call
    int n2 = valley_llm_generate(prompt, 16, 0.0f, buf, sizeof buf);
    CHECK(n2 == n1 && a == std::string((char*)buf));
    // a different prompt after a shared prefix still works
    CHECK(valley_llm_generate("<|im_start|>user\nabd<|im_end|>\n<|im_start|>assistant\n", 8, 0.8f, buf, sizeof buf) >= 0);
    // truncation to outCapacity-1 with NUL
    unsigned char small[4];
    int n3 = valley_llm_generate(prompt, 32, 0.0f, small, sizeof small);
    CHECK(n3 >= 0 && n3 <= 3 && small[n3] == 0);
    // prompt too long for the 256-token context
    std::string longp(1000, 'a');
    CHECK(valley_llm_generate(longp.c_str(), 8, 0.0f, buf, sizeof buf) < 0);
    // bad args
    CHECK(valley_llm_generate(nullptr, 8, 0.0f, buf, sizeof buf) < 0);
    // cancel from another thread returns promptly with partial text
    std::thread th([] { std::this_thread::sleep_for(std::chrono::milliseconds(5)); valley_llm_cancel(); });
    int n4 = valley_llm_generate(prompt, 200, 0.8f, buf, sizeof buf);
    th.join();
    CHECK(n4 >= 0);
    CHECK(valley_thermal_state() >= 0 && valley_thermal_state() <= 3);
    // shutdown then re-init (model switch) then shutdown
    valley_llm_shutdown();
    CHECK(valley_llm_generate(prompt, 8, 0.0f, buf, sizeof buf) < 0);
    CHECK(valley_llm_init(argv[1], 256) == 0);
    CHECK(valley_llm_generate(prompt, 8, 0.0f, buf, sizeof buf) >= 0);
    valley_llm_shutdown();

    std::printf(fails ? "FAILED (%d)\n" : "ALL PASSED\n", fails);
    return fails ? 1 : 0;
}
