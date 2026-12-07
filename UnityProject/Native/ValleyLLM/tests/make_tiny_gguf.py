#!/usr/bin/env python3
"""Writes a tiny random-weight llama GGUF (a few hundred KB) for plugin tests. No downloads.
Usage: make_tiny_gguf.py <llama.cpp dir> <out.gguf>"""
import sys
sys.path.insert(0, sys.argv[1] + "/gguf-py")
import numpy as np
from gguf import GGUFWriter, GGMLQuantizationType, TokenType

out = sys.argv[2]
rng = np.random.default_rng(1)
chars = list("abcdefghijklmnopqrstuvwxyz.,!?\n") + ["▁"]
toks = ["<unk>", "<s>", "</s>", "<|im_start|>", "<|im_end|>"] + chars
types = [TokenType.UNKNOWN, TokenType.CONTROL, TokenType.CONTROL, TokenType.CONTROL, TokenType.CONTROL] + [TokenType.NORMAL] * len(chars)
V, E, L, H, FF, CTX = len(toks), 32, 2, 4, 64, 256

w = GGUFWriter(out, "llama")
w.add_name("valley-tiny-test")
w.add_context_length(CTX); w.add_embedding_length(E); w.add_block_count(L)
w.add_feed_forward_length(FF); w.add_head_count(H); w.add_head_count_kv(H)
w.add_layer_norm_rms_eps(1e-5); w.add_rope_dimension_count(E // H)
w.add_tokenizer_model("llama")
w.add_token_list([t.encode() for t in toks]); w.add_token_scores([0.0] * V); w.add_token_types(types)
w.add_bos_token_id(1); w.add_eos_token_id(4); w.add_unk_token_id(0)

def t(name, *shape, ones=False):
    a = np.ones(shape, np.float32) if ones else (rng.standard_normal(shape) * 0.2).astype(np.float32)
    w.add_tensor(name, a)

t("token_embd.weight", V, E); t("output_norm.weight", E, ones=True); t("output.weight", V, E)
for i in range(L):
    p = "blk.%d." % i
    t(p + "attn_norm.weight", E, ones=True); t(p + "ffn_norm.weight", E, ones=True)
    for n in ("attn_q", "attn_k", "attn_v", "attn_output"): t(p + n + ".weight", E, E)
    t(p + "ffn_gate.weight", FF, E); t(p + "ffn_up.weight", FF, E); t(p + "ffn_down.weight", E, FF)
w.write_header_to_file(); w.write_kv_data_to_file(); w.write_tensors_to_file(); w.close()
