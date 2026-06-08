#!/usr/bin/env python3
"""
vllm-proxy — Routes LLM requests to the appropriate backend server.

Image content is placed before text tokens in multimodal requests, as
Qwen2-VL / Qwen3-VL are trained with image tokens first.
"""

import argparse
import asyncio
import base64
import mimetypes
import os
import time
from pathlib import Path
from typing import Optional

from fastapi import FastAPI, HTTPException
from fastapi.responses import PlainTextResponse
from pydantic import BaseModel
import uvicorn
import httpx
from openai import AsyncOpenAI

# ─── Debug flags ──────────────────────────────────────────────────────────────

DEBUG_PRINT_PAYLOAD = False   # set to False to silence full-payload dumps

# ─── Configuration ────────────────────────────────────────────────────────────

parser = argparse.ArgumentParser()
parser.add_argument("--host", default="0.0.0.0")
parser.add_argument("--port", type=int, default=1234)
parser.add_argument("--server1", default="http://localhost:8080/v1")
parser.add_argument("--server2", default="http://localhost:8081/v1")
parser.add_argument("--server3", default="http://localhost:8082/v1")

args = parser.parse_args()

# ─── App ──────────────────────────────────────────────────────────────────────

app = FastAPI(title="vllm-proxy", version="0.2.0")

# ─── Image helpers ────────────────────────────────────────────────────────────

def _image_path_to_data_uri(image_path: str) -> str:
    p = Path(image_path)
    if not p.exists() or not p.is_file():
        raise HTTPException(status_code=400, detail=f"Image not found: {p}")

    mime, _ = mimetypes.guess_type(str(p))
    if not mime:
        mime = "image/jpeg"

    try:
        b64 = base64.b64encode(p.read_bytes()).decode("ascii")
    except Exception as e:
        raise HTTPException(status_code=400, detail=f"Failed to read/encode image: {e}")

    return f"data:{mime};base64,{b64}"


# ─── Routes ───────────────────────────────────────────────────────────────────

@app.get("/")
async def version():
    return {
        "version": app.version,
        "server1": args.server1,
        "server2": args.server2,
        "server3": args.server3,
    }


# ─── Request models ───────────────────────────────────────────────────────────

class ChatMessage(BaseModel):
    role: str  # "system", "user", or "assistant"
    content: str


class GenerateRequest(BaseModel):
    model: Optional[str] = "qwen2_5_vl_7b"
    server: Optional[int] = None        # 1, 2, 3
    messages: list[ChatMessage]
    image_path: Optional[str] = ""      # attached to the last user message
    temperature: float = 0.7            # Qwen VL recommendation
    top_p: float = 0.8                  # Qwen VL recommendation
    top_k: int = 20                     # Qwen VL recommendation (vLLM only, ignored for OpenAI)
    max_tokens: Optional[int] = 250


# ─── Helpers ──────────────────────────────────────────────────────────────────

def _normalize_message_content(content):
    """Normalize OpenAI/vLLM message.content to a plain string when possible."""
    if isinstance(content, str):
        return content
    if isinstance(content, list):
        parts = []
        for block in content:
            if isinstance(block, dict) and block.get("type") == "text":
                parts.append(block.get("text", ""))
            elif isinstance(block, str):
                parts.append(block)
        return "".join(parts)
    return content


def _get_vllm_host(server: int | None) -> str:
    if server == 2: return args.server2
    if server == 3: return args.server3
    return args.server1


# ─── Chat caller ──────────────────────────────────────────────────────────────

async def call_chat(payload, model: str, server: int | None = None):
    """Route GPT models to OpenAI, all others to the configured vLLM server."""
    use_openai = "gpt" in (model or "").lower()

    if use_openai:
        api_key = os.getenv("OPENAI_API_KEY")
        if not api_key:
            raise HTTPException(status_code=500, detail="OPENAI_API_KEY is not set")
        client = AsyncOpenAI(api_key=api_key)
        openai_payload = {k: v for k, v in payload.items() if k != "top_k"}  # not supported by OpenAI
        try:
            resp = await client.chat.completions.create(**openai_payload)
        except Exception as e:
            raise HTTPException(status_code=502, detail=f"OpenAI request failed: {e}")
        try:
            content = resp.choices[0].message.content
        except Exception:
            raise HTTPException(status_code=500, detail="Unexpected OpenAI response shape")
        return _normalize_message_content(content)

    # vLLM path
    vllm_host = _get_vllm_host(server)
    url = f"{vllm_host.rstrip('/')}/chat/completions"
    server_label = f"server{server if server in (1, 2, 3) else 1}"
    print(f"[{time.strftime('%H:%M:%S')}] Routing to {server_label}: {vllm_host}")

    max_retries = 3
    for attempt in range(max_retries + 1):
        try:
            async with httpx.AsyncClient(timeout=120.0) as client:
                response = await client.post(url, json=payload)
                response.raise_for_status()
            break
        except httpx.HTTPStatusError as e:
            if e.response.status_code < 500:
                print(f"[{time.strftime('%H:%M:%S')}] vLLM client error (not retrying): {e}")
                raise HTTPException(
                    status_code=502,
                    detail=f"vLLM request failed after {attempt+1} attempts: {e}",
                )
            if attempt < max_retries:
                delay = 2 ** (attempt + 1)
                print(
                    f"[{time.strftime('%H:%M:%S')}] vLLM request failed "
                    f"(attempt {attempt+1}/{max_retries+1}): {e}. Retrying in {delay}s..."
                )
                await asyncio.sleep(delay)
            else:
                print(f"[{time.strftime('%H:%M:%S')}] vLLM request failed after {max_retries+1} attempts: {e}")
                raise HTTPException(
                    status_code=502,
                    detail=f"vLLM request failed after {max_retries+1} attempts: {e}",
                )
        except httpx.HTTPError as e:
            if attempt < max_retries:
                delay = 2 ** (attempt + 1)
                print(
                    f"[{time.strftime('%H:%M:%S')}] vLLM request failed "
                    f"(attempt {attempt+1}/{max_retries+1}): {e}. Retrying in {delay}s..."
                )
                await asyncio.sleep(delay)
            else:
                print(f"[{time.strftime('%H:%M:%S')}] vLLM request failed after {max_retries+1} attempts: {e}")
                raise HTTPException(
                    status_code=502,
                    detail=f"vLLM request failed after {max_retries+1} attempts: {e}",
                )

    data = response.json()
    if isinstance(data, dict) and "error" in data:
        msg = (
            data["error"].get("message", data["error"])
            if isinstance(data["error"], dict)
            else data["error"]
        )
        raise HTTPException(status_code=502, detail=f"vLLM error: {msg}")

    try:
        content = data["choices"][0]["message"]["content"]
    except Exception:
        raise HTTPException(
            status_code=500,
            detail="Unexpected vLLM response shape: missing choices/message/content",
        )

    return _normalize_message_content(content)


# ─── Generate endpoint ────────────────────────────────────────────────────────

@app.post("/generate")
async def generate(req: GenerateRequest):

    model = req.model
    server = req.server
    image_path = req.image_path
    temperature = req.temperature
    top_p = req.top_p
    top_k = req.top_k
    max_tokens = req.max_tokens

    if image_path is not None:
        image_path = image_path.strip()
        if image_path == "":
            image_path = None

    t_start = time.time()
    print(
        f"[{time.strftime('%H:%M:%S')}] Received request: model='{model}', "
        f"messages={len(req.messages)}, "
        f"image={'yes' if image_path else 'no'}, "
        f"temperature={temperature}, "
        f"max_tokens={max_tokens}"
    )

    messages = []
    for i, msg in enumerate(req.messages):
        is_last = (i == len(req.messages) - 1)

        if is_last and msg.role == "user" and image_path is not None:
            # CHANGE 1: image token BEFORE text (Qwen2-VL / Qwen3-VL convention)
            messages.append({
                "role": "user",
                "content": [
                    {"type": "image_url", "image_url": {"url": _image_path_to_data_uri(image_path)}},
                    {"type": "text", "text": msg.content},
                ],
            })
        else:
            messages.append({"role": msg.role, "content": msg.content})

    payload = {
        "model": model,
        "messages": messages,
        "temperature": temperature,
        "top_p": top_p,
        "top_k": top_k,
    }
    if "thinking" in (model or "").lower():
        payload["max_completion_tokens"] = 4096
    elif max_tokens is not None:
        payload["max_completion_tokens"] = max_tokens

    if "thinking" in (model or "").lower():
        payload["chat_template_kwargs"] = {"enable_thinking": True}

    if DEBUG_PRINT_PAYLOAD:
        print(f"\n{'─'*60} PAYLOAD DUMP {'─'*60}")
        for msg in messages:
            role = msg["role"]
            content = msg["content"]
            if isinstance(content, list):
                print(f"[{role}]")
                for block in content:
                    if block.get("type") == "image_url":
                        print("  <image>")
                    elif block.get("type") == "text":
                        print(f"  {block['text']}")
            else:
                print(f"[{role}] {content}")
        print(f"{'─'*134}\n")

    response_text = await call_chat(payload, model, server)
    elapsed = time.time() - t_start
    print(f"[{time.strftime('%H:%M:%S')}] Response ({elapsed:.1f}s): {response_text!r}")
    return PlainTextResponse(content=response_text)


# ─── Entry point ──────────────────────────────────────────────────────────────

if __name__ == "__main__":
    uvicorn.run(app, host=args.host, port=args.port)
