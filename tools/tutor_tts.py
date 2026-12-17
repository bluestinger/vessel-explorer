#!/usr/bin/env python3
"""Generate tutor voice lines via edge-tts from tutor_lines.json.

Reads VesselExplorer/Assets/_Project/Data/Quests/tutor_lines.json,
writes mp3 per key into VesselExplorer/Assets/_Project/Audio/Tutor/.
Retries each line; skips already-existing non-empty files unless --force.
"""
import asyncio
import json
import os
import sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                    "..", "VesselExplorer", "Assets", "_Project")
VOICE = "zh-CN-XiaoxiaoNeural"
RATE = "+8%"  # slightly brisk for a demo guide


async def gen_one(text, out_path):
    import edge_tts
    await edge_tts.Communicate(text, VOICE, rate=RATE).save(out_path)


async def main(force):
    with open(os.path.join(ROOT, "Data", "Quests", "tutor_lines.json"), encoding="utf-8") as f:
        lines = json.load(f)["lines"]
    out_dir = os.path.join(ROOT, "Audio", "Tutor")
    os.makedirs(out_dir, exist_ok=True)
    failed = []
    for key, text in lines.items():
        out_path = os.path.join(out_dir, f"tutor_{key}.mp3")
        if not force and os.path.exists(out_path) and os.path.getsize(out_path) > 1000:
            print("skip (exists)", key)
            continue
        ok = False
        for attempt in range(3):
            try:
                await gen_one(text, out_path)
                ok = os.path.getsize(out_path) > 1000
                if ok:
                    break
            except Exception as e:
                print(f"  retry {attempt + 1} for {key}: {e}")
                await asyncio.sleep(1.5)
        print(("OK " if ok else "FAIL ") + key)
        if not ok:
            failed.append(key)
    if failed:
        print("FAILED:", ",".join(failed))
        sys.exit(1)
    print("tutor_tts done")


if __name__ == "__main__":
    asyncio.run(main("--force" in sys.argv))
