#!/usr/bin/env python3
"""
Gemini 3.8 Flash-Lite TTS Batched Voice Pack Generator & FFmpeg Fantasy DSP Masterer
for Forsaken Lords. Uses Python standard library only (zero pip installs).

Packs missing voice lines into <= 8 balanced single- or 2-speaker batches
(<= 17 lines, <= 2 distinct voices per batch) with <long pause> <long pause>
separators, caches every raw batch WAV to disk immediately before splitting,
and splits returned WAVs via resilient RMS quiet-run detection so all ~129
Warcraft-style voice lines synthesize safely within Free Tier daily quotas.

Reads GEMINI_API_KEY strictly from environment — never logs or prints it.
"""
import argparse
import array
import base64
import io
import json
import math
import os
import re
import subprocess
import sys
import tempfile
import time
import urllib.error
import urllib.request
import wave
from pathlib import Path

API_URL = "https://generativelanguage.googleapis.com/v1beta/interactions"
DEFAULT_MODEL = "gemini-3.8-flash-lite-tts"
DEFAULT_CACHE_DIR = r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch\voice_batches"

DSP_CHAINS = {
    "dry": "highpass=f=85,lowpass=f=9500,acompressor=threshold=-18dB:ratio=2.5:attack=10:release=120",
    "helm": "highpass=f=110,equalizer=f=320:t=q:w=1.4:g=2.5,equalizer=f=2400:t=q:w=2.0:g=2.0,aecho=0.8:0.75:14|23:0.18|0.12,acompressor=threshold=-18dB:ratio=3:attack=8:release=100",
    "reverb": "highpass=f=90,aecho=0.8:0.88:38|72:0.24|0.15,acompressor=threshold=-18dB:ratio=2.5:attack=12:release=140",
    "shimmer": "highpass=f=130,equalizer=f=4200:t=q:w=1.2:g=3.0,aecho=0.8:0.86:28|55|95:0.26|0.18|0.10",
    "epic": "highpass=f=70,equalizer=f=140:t=q:w=1.0:g=3.0,aecho=0.8:0.84:24|48:0.18|0.10,acompressor=threshold=-20dB:ratio=3.5:attack=6:release=120",
    "workshop": "highpass=f=95,equalizer=f=240:t=q:w=1.3:g=2.5,equalizer=f=3000:t=q:w=1.6:g=2.0,aecho=0.8:0.72:18:0.14,acompressor=threshold=-18dB:ratio=3:attack=8:release=100",
    "field": "highpass=f=100,equalizer=f=2200:t=q:w=1.4:g=2.2,aecho=0.8:0.70:32:0.10,acompressor=threshold=-18dB:ratio=3:attack=6:release=100",
    "broadcast": "highpass=f=80,equalizer=f=160:t=q:w=1.0:g=2.2,equalizer=f=3200:t=q:w=1.5:g=2.0,aecho=0.8:0.75:26:0.12,acompressor=threshold=-20dB:ratio=3.5:attack=5:release=110",
    # Monstrous ancient dragon handled via multi-layer filter_complex in master_to_ogg()
    "dragon": "DRAGON_COMPLEX",
    # Dark Dreadlord: pitch down ~2 semitones (0.89x) + dark ominous echo
    "dreadlord": "asetrate=24000*0.89,aresample=24000,atempo=1.12,highpass=f=55,equalizer=f=130:t=q:w=1.0:g=4.5,aecho=0.8:0.84:38|80:0.26|0.16,acompressor=threshold=-20dB:ratio=3.5:attack=8:release=140",
    # Alien Hive Mind & Cerebrate: 3-layer Overmind psychic chorus handled via filter_complex in master_to_ogg()
    "hivemind": "HIVEMIND_COMPLEX",
}

RETRY_RE = re.compile(r"retry in\s+(\d+(?:\.\d+)?)\s*s", re.IGNORECASE)
TAG_RE = re.compile(r"<([^>]+)>")
_last_call_ts = 0.0


class DailyQuotaExhaustedError(RuntimeError):
    """Raised immediately when Free Tier daily request cap is hit."""


def extract_audio_b64(resp_obj: dict) -> str:
    steps = resp_obj.get("steps") or []
    for step in reversed(steps):
        if step.get("type") == "model_output":
            for part in reversed(step.get("content") or []):
                if part.get("type") == "audio" and part.get("data"):
                    return part["data"]
    out_audio = resp_obj.get("output_audio")
    if isinstance(out_audio, dict) and out_audio.get("data"):
        return out_audio["data"]
    raise RuntimeError(f"No audio payload found in response keys={list(resp_obj.keys())}")


def unique_voices_in_batch(items: list) -> list:
    seen = []
    for ln in items:
        v = ln["voice"]
        if v not in seen:
            seen.append(v)
    return seen


def call_gemini_tts_batch(api_key: str, model: str, items: list, min_interval: float, max_retries: int = 4) -> bytes:
    global _last_call_ts
    voices = unique_voices_in_batch(items)
    if len(voices) > 2:
        raise ValueError(f"Gemini multi-speaker supports at most 2 voices, got {voices}")

    multi = len(voices) == 2
    speaker_map = {voices[0]: "SpeakerA"}
    if multi:
        speaker_map[voices[1]] = "SpeakerB"

    content = []
    for idx, ln in enumerate(items):
        txt = ln["text"].strip()
        if idx < len(items) - 1:
            txt = f"{txt} <long pause> <long pause>"
        meta = {
            "type": "speech_metadata",
            "style": ln.get("style", ""),
        }
        if multi:
            meta["speaker"] = speaker_map[ln["voice"]]
        content.append({
            "type": "text",
            "text": txt,
            "annotations": [meta],
        })

    if multi:
        speech_config = {
            "speakers": [
                {"speaker": "SpeakerA", "voice": voices[0]},
                {"speaker": "SpeakerB", "voice": voices[1]},
            ]
        }
    else:
        speech_config = [{"voice": voices[0]}]

    payload = {
        "model": model,
        "input": [{
            "type": "user_input",
            "content": content,
        }],
        "response_format": {"type": "audio"},
        "generation_config": {
            "speech_config": speech_config,
        },
        "store": False,
    }
    body = json.dumps(payload).encode("utf-8")
    headers = {
        "x-goog-api-key": api_key,
        "Content-Type": "application/json",
    }

    delay = 22.0
    for attempt in range(1, max_retries + 1):
        elapsed = time.time() - _last_call_ts
        if _last_call_ts > 0 and elapsed < min_interval:
            wait = min_interval - elapsed
            print(f"    [pace] waiting {wait:.1f}s for rate limit...", flush=True)
            time.sleep(wait)

        req = urllib.request.Request(API_URL, data=body, headers=headers, method="POST")
        try:
            _last_call_ts = time.time()
            with urllib.request.urlopen(req, timeout=180) as resp:
                raw = resp.read().decode("utf-8")
            obj = json.loads(raw)
            b64 = extract_audio_b64(obj)
            return base64.b64decode(b64)
        except urllib.error.HTTPError as err:
            err_body = ""
            try:
                err_body = err.read().decode("utf-8", errors="replace")[:800]
            except Exception:
                pass
            if err.code == 429 and "requests per day" in err_body.lower():
                raise DailyQuotaExhaustedError(f"HTTP 429 Daily quota exhausted: {err_body}") from err
            if err.code in (429, 500, 502, 503, 504) and attempt < max_retries:
                wait = delay
                m = RETRY_RE.search(err_body)
                if m:
                    wait = max(wait, float(m.group(1)) + 3.0)
                print(f"    [retry {attempt}/{max_retries}] HTTP {err.code} — waiting {wait:.1f}s...", flush=True)
                time.sleep(wait)
                delay = min(delay * 1.6, 65.0)
                continue
            raise RuntimeError(f"HTTP {err.code}: {err_body}") from err
        except Exception as err:
            if attempt < max_retries:
                print(f"    [retry {attempt}/{max_retries}] {err} — waiting {delay:.1f}s...", flush=True)
                time.sleep(delay)
                delay = min(delay * 1.6, 65.0)
                continue
            raise


def wrap_pcm_wav(samples: array.array, framerate: int) -> bytes:
    buf = io.BytesIO()
    with wave.open(buf, "wb") as wf:
        wf.setnchannels(1)
        wf.setsampwidth(2)
        wf.setframerate(framerate)
        wf.writeframes(samples.tobytes())
    return buf.getvalue()


def estimate_line_weight(text: str) -> float:
    tags = TAG_RE.findall(text)
    clean = re.sub(r"\s+", " ", TAG_RE.sub(" ", text)).strip()
    chars = sum(1 for c in clean if c.isalnum())
    words = len(clean.split())
    inner_punct = len(re.findall(r"[.!?]+", clean[:-1])) if len(clean) > 1 else 0
    commas = clean.count(",")
    pause_bonus = 0.0
    for t in tags:
        tl = t.lower()
        if "short pause" in tl:
            pause_bonus += 0.50
        elif "long pause" in tl:
            pause_bonus += 0.90
        elif any(k in tl for k in ("sigh", "groan", "grunt", "chuckle")):
            pause_bonus += 0.45
    return max(0.70, chars * 0.058 + words * 0.06 + inner_punct * 0.35 + commas * 0.18 + pause_bonus)


def _attempt_dp_split(samples: array.array, sr: int, rms_vals: list, texts: list,
                      quiet_thresh: float, min_run: int, min_dur: float = 0.30, max_dur: float = 12.0):
    win = max(1, int(sr * 0.020))
    n_wins = len(rms_vals)
    count = len(texts)
    speech_thresh = max(quiet_thresh + 60.0, 300.0)
    first_speech = next((i for i, r in enumerate(rms_vals) if r >= speech_thresh), 0)
    last_speech = next((i for i in range(n_wins - 1, -1, -1) if rms_vals[i] >= speech_thresh), n_wins - 1)
    if last_speech <= first_speech + 10:
        return None, None, f"no speech bounds (first={first_speech}, last={last_speech})"

    # Collect interior quiet runs as (start_sec, end_sec, dur_sec, mid_win)
    gaps = []
    i = first_speech
    while i <= last_speech:
        if rms_vals[i] < quiet_thresh:
            s = i
            while i <= last_speech and rms_vals[i] < quiet_thresh:
                i += 1
            length = i - s
            if length >= min_run and s > first_speech + 5 and i < last_speech - 5:
                gaps.append((s * 0.020, i * 0.020, length * 0.020, (s + i) // 2))
        else:
            i += 1

    m = len(gaps)
    if m < count - 1:
        return None, None, f"found {m}/{count - 1} quiet runs at rms<{quiet_thresh}, min_run={min_run}"

    weights = [estimate_line_weight(t) for t in texts]
    top_gap_sum = sum(sorted((g[2] for g in gaps), reverse=True)[:count - 1])
    total_speech = max(1.0, (last_speech - first_speech) * 0.020 - top_gap_sum)
    w_sum = sum(weights)
    exps = [total_speech * w / w_sum for w in weights]

    # Boundary nodes: 0 = first_speech, 1..m = candidate gaps, m+1 = last_speech
    b_start = [first_speech * 0.020] + [g[0] for g in gaps] + [last_speech * 0.020]
    b_end = [first_speech * 0.020] + [g[1] for g in gaps] + [last_speech * 0.020]
    gap_score = [0.0] + [
        min(1.2, g[2]) * 2.2 + (0.6 if g[2] >= 0.50 else -0.6 if g[2] < 0.34 else 0.0)
        for g in gaps
    ] + [0.0]

    neg_inf = -1e18
    dp = [[neg_inf] * (m + 2) for _ in range(count + 1)]
    prev = [[-1] * (m + 2) for _ in range(count + 1)]
    dp[0][0] = 0.0

    for k in range(1, count + 1):
        exp_k = exps[k - 1]
        j_start = m + 1 if k == count else k
        j_end = m + 1 if k == count else m
        for j in range(j_start, j_end + 1):
            p_start = 0 if k == 1 else k - 1
            p_end = 0 if k == 1 else j - 1
            for p in range(p_start, p_end + 1):
                if dp[k - 1][p] <= neg_inf / 2:
                    continue
                dur = b_start[j] - b_end[p]
                if dur < min_dur or dur > max_dur:
                    continue
                ratio = math.log(max(0.25, dur) / max(0.25, exp_k))
                score = dp[k - 1][p] - 3.8 * (ratio * ratio) + gap_score[j]
                if score > dp[k][j]:
                    dp[k][j] = score
                    prev[k][j] = p

    if dp[count][m + 1] <= neg_inf / 2:
        return None, None, f"DP infeasible at rms<{quiet_thresh}, min_run={min_run} (gaps={m}, need={count - 1})"

    chosen_nodes = []
    cur = m + 1
    for k in range(count, 0, -1):
        p = prev[k][cur]
        chosen_nodes.append((p, cur))
        cur = p
    chosen_nodes.reverse()

    pad = int(sr * 0.06)
    slices = []
    durs = []
    pause_secs = []
    for k, (p_node, c_node) in enumerate(chosen_nodes):
        a_sample = first_speech * win if p_node == 0 else gaps[p_node - 1][3] * win
        b_sample = min(len(samples), (last_speech + 3) * win) if c_node == m + 1 else gaps[c_node - 1][3] * win
        a = max(0, a_sample - pad)
        b = min(len(samples), b_sample + pad)
        dur = (b_start[c_node] - b_end[p_node])
        durs.append(dur)
        if c_node <= m:
            pause_secs.append(round(gaps[c_node - 1][2], 2))
        slices.append(wrap_pcm_wav(samples[a:b], sr))

    meta = {
        "rms_thresh": quiet_thresh,
        "min_run": min_run,
        "total_runs": m,
        "chosen_pause_sec": pause_secs,
        "durations": [round(d, 2) for d in durs],
        "expected": [round(e, 2) for e in exps],
    }
    return slices, meta, ""


def split_wav_by_silence(wav_bytes: bytes, count: int, texts: list = None):
    if count == 1:
        with wave.open(io.BytesIO(wav_bytes), "rb") as wf:
            dur = wf.getnframes() / float(wf.getframerate())
        return [wav_bytes], True, {"rms_thresh": 0, "min_run": 0, "durations": [round(dur, 2)], "expected": [round(dur, 2)]}

    if not texts or len(texts) != count:
        texts = ["placeholder sentence text"] * count

    with wave.open(io.BytesIO(wav_bytes), "rb") as wf:
        nch = wf.getnchannels()
        sw = wf.getsampwidth()
        sr = wf.getframerate()
        raw = wf.readframes(wf.getnframes())

    if sw != 2:
        return [], False, {"error": f"unsupported sample width {sw}"}

    samples = array.array("h")
    samples.frombytes(raw)
    if sys.byteorder != "little":
        samples.byteswap()
    if nch > 1:
        samples = array.array("h", (samples[i] for i in range(0, len(samples), nch)))

    win = max(1, int(sr * 0.020))  # 20ms windows
    n_wins = len(samples) // win
    if n_wins < count * 10:
        return [], False, {"error": f"wav too short: {len(samples) / float(sr):.2f}s for {count} lines"}

    rms_vals = []
    for wi in range(n_wins):
        off = wi * win
        acc = 0.0
        for j in range(off, off + win):
            v = samples[j]
            acc += v * v
        rms_vals.append(math.sqrt(acc / win))

    attempts = []
    for thresh in (260.0, 360.0, 480.0, 620.0):
        for min_run in (11, 10, 8):
            slices, meta, err = _attempt_dp_split(samples, sr, rms_vals, texts, thresh, min_run)
            if slices is not None:
                return slices, True, meta
            attempts.append(err)

    return [], False, {
        "error": f"total_dur={len(samples) / float(sr):.2f}s failed all thresholds",
        "last_attempt": attempts[-1] if attempts else "none",
        "first_attempt": attempts[0] if attempts else "none",
    }


def master_to_ogg(ffmpeg_exe: str, wav_bytes: bytes, out_path: Path, dsp_name: str) -> None:
    trim = "silenceremove=start_periods=1:start_silence=0.05:start_threshold=-42dB,areverse,silenceremove=start_periods=1:start_silence=0.12:start_threshold=-42dB,areverse"
    with tempfile.NamedTemporaryFile(suffix=".wav", delete=False) as tf:
        tf.write(wav_bytes)
        tmp_wav = Path(tf.name)
    try:
        out_path.parent.mkdir(parents=True, exist_ok=True)
        if dsp_name == "dragon":
            fc = (
                f"[0:a]{trim},asplit=2[a][b];"
                "[a]asetrate=24000*0.64,aresample=24000,atempo=1.42,tremolo=f=32:d=0.45,asoftclip=type=tanh:threshold=0.75[main];"
                "[b]asetrate=24000*0.48,aresample=24000,atempo=1.82,lowpass=f=520,tremolo=f=24:d=0.70,volume=0.62[sub];"
                "[main][sub]amix=inputs=2:normalize=0,"
                "highpass=f=38,equalizer=f=90:t=q:w=0.8:g=7.5,equalizer=f=260:t=q:w=1.2:g=3.5,"
                "equalizer=f=1550:t=q:w=1.4:g=4.5,lowpass=f=4400,"
                "aecho=0.8:0.88:52|108|170:0.32|0.22|0.14,"
                "acompressor=threshold=-20dB:ratio=4.5:attack=5:release=160,"
                "loudnorm=I=-16:TP=-1.5:LRA=11[out]"
            )
            cmd = [
                ffmpeg_exe, "-y", "-loglevel", "error",
                "-i", str(tmp_wav),
                "-filter_complex", fc,
                "-map", "[out]",
                "-ar", "22050", "-ac", "1",
                "-c:a", "libvorbis", "-b:a", "48k",
                str(out_path),
            ]
        elif dsp_name == "hivemind":
            fc = (
                f"[0:a]{trim},asplit=3[a][b][c];"
                "[a]asetrate=24000*0.72,aresample=24000,atempo=1.28,tremolo=f=26:d=0.32,asoftclip=type=tanh:threshold=0.78[main];"
                "[b]asetrate=24000*0.52,aresample=24000,atempo=1.68,lowpass=f=420,volume=0.68[sub];"
                "[c]asetrate=24000*0.93,aresample=24000,atempo=1.07,bandpass=f=1900:w=900,adelay=24|24,aphaser=in_gain=0.4:out_gain=0.74:delay=3.0:decay=0.4:speed=0.5,volume=0.34[whisper];"
                "[main][sub][whisper]amix=inputs=3:normalize=0,"
                "highpass=f=36,equalizer=f=88:t=q:w=0.9:g=6.5,equalizer=f=280:t=q:w=1.2:g=2.5,"
                "equalizer=f=2100:t=q:w=1.5:g=3.2,lowpass=f=5600,"
                "aecho=0.82:0.88:44|96|158:0.34|0.24|0.14,"
                "acompressor=threshold=-20dB:ratio=4.2:attack=5:release=150,"
                "loudnorm=I=-16:TP=-1.5:LRA=11[out]"
            )
            cmd = [
                ffmpeg_exe, "-y", "-loglevel", "error",
                "-i", str(tmp_wav),
                "-filter_complex", fc,
                "-map", "[out]",
                "-ar", "22050", "-ac", "1",
                "-c:a", "libvorbis", "-b:a", "48k",
                str(out_path),
            ]
        else:
            dsp = DSP_CHAINS.get(dsp_name, DSP_CHAINS["dry"])
            af = f"{trim},{dsp},loudnorm=I=-16:TP=-1.5:LRA=11"
            cmd = [
                ffmpeg_exe, "-y", "-loglevel", "error",
                "-i", str(tmp_wav),
                "-af", af,
                "-ar", "22050", "-ac", "1",
                "-c:a", "libvorbis", "-b:a", "48k",
                str(out_path),
            ]
        res = subprocess.run(cmd, capture_output=True, text=True)
        if res.returncode != 0:
            raise RuntimeError(f"FFmpeg failed ({res.returncode}): {res.stderr.strip()}")
    finally:
        try:
            tmp_wav.unlink(missing_ok=True)
        except Exception:
            pass


def pack_batches(todo: list, max_lines: int) -> list:
    """
    Group missing lines by voice, split oversized voices evenly (<= max_lines),
    then greedily pair remaining small voice groups into <= 2-voice batches
    each having <= max_lines lines.
    """
    by_voice = {}
    for ln in todo:
        by_voice.setdefault(ln["voice"], []).append(ln)

    chunks = []
    for voice, glines in by_voice.items():
        if len(glines) <= max_lines:
            chunks.append(glines)
        else:
            n_parts = math.ceil(len(glines) / float(max_lines))
            base = len(glines) // n_parts
            rem = len(glines) % n_parts
            pos = 0
            for p in range(n_parts):
                sz = base + (1 if p < rem else 0)
                chunks.append(glines[pos:pos + sz])
                pos += sz

    # Sort descending so largest chunks anchor bins and smallest fill gaps cleanly
    chunks.sort(key=len, reverse=True)
    batches = []
    used = [False] * len(chunks)
    for i in range(len(chunks)):
        if used[i]:
            continue
        used[i] = True
        cur = list(chunks[i])
        cur_voices = unique_voices_in_batch(cur)
        if len(cur_voices) < 2 and len(cur) < max_lines:
            # Find best single partner that keeps total <= max_lines (largest that fits)
            best_j = -1
            best_len = -1
            for j in range(i + 1, len(chunks)):
                if used[j]:
                    continue
                cand = chunks[j]
                if len(cur) + len(cand) <= max_lines and cand[0]["voice"] not in cur_voices:
                    if len(cand) > best_len:
                        best_len = len(cand)
                        best_j = j
            if best_j != -1:
                used[best_j] = True
                cur.extend(chunks[best_j])
        batches.append(cur)

    return batches


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--script", default="Tools/voice_script.json")
    parser.add_argument("--out-dir", default="Assets/Audio/Voices")
    parser.add_argument("--ffmpeg", default="ffmpeg")
    parser.add_argument("--model", default=DEFAULT_MODEL, help="Gemini TTS model ID")
    parser.add_argument("--cache-dir", default=DEFAULT_CACHE_DIR, help="Directory to cache raw batch WAVs before splitting")
    parser.add_argument("--test", default="", help="Generate only this exact line ID")
    parser.add_argument("--only", default="", help="Generate only line IDs starting with this prefix")
    parser.add_argument("--force", action="store_true", help="Overwrite existing .ogg files")
    parser.add_argument("--force-api", action="store_true", help="Ignore cached raw batch WAVs and re-call API")
    parser.add_argument("--dry-run", action="store_true", help="Print batch plan and exit without calling API")
    parser.add_argument("--resplit-cache", action="store_true", help="Offline re-split & re-master all cached batch_*.wav files using DP aligner (0 API calls)")
    parser.add_argument("--max-batch-lines", type=int, default=17, help="Max lines per single/2-speaker batch")
    parser.add_argument("--interval", type=float, default=21.5, help="Min seconds between API requests (Free Tier 3 RPM)")
    args = parser.parse_args()

    manifest = json.loads(Path(args.script).read_text(encoding="utf-8"))
    model = args.model or manifest.get("model", DEFAULT_MODEL)
    lines = manifest.get("lines", [])
    out_dir = Path(args.out_dir)
    cache_dir = Path(args.cache_dir)

    if args.resplit_cache:
        line_map = {ln["id"]: ln for ln in lines}
        wavs = sorted(cache_dir.glob("batch_*.wav"))
        if not wavs:
            print(f"No cached batch_*.wav files found in {cache_dir}", file=sys.stderr)
            return 1
        total_ok = 0
        total_failed = []
        for wav_path in wavs:
            meta_path = wav_path.with_suffix(".json")
            if not meta_path.exists():
                print(f"  SKIP {wav_path.name}: missing sidecar {meta_path.name}", file=sys.stderr)
                continue
            meta = json.loads(meta_path.read_text(encoding="utf-8"))
            batch = [line_map[lid] for lid in meta["line_ids"] if lid in line_map]
            wav_bytes = wav_path.read_bytes()
            slices, ok, info = split_wav_by_silence(wav_bytes, len(batch), [ln["text"] for ln in batch])
            if not ok:
                msg = f"split failed ({info})"
                print(f"  SPLIT WARN {wav_path.name}: {msg}", file=sys.stderr)
                total_failed.extend((ln["id"], msg) for ln in batch)
                continue
            print(f"[resplit] {wav_path.name} ({len(batch)} lines, rms<{info['rms_thresh']} min_run={info['min_run']})", flush=True)
            for ln, sl, dur, exp in zip(batch, slices, info["durations"], info["expected"]):
                out_path = out_dir / f"{ln['id']}.ogg"
                master_to_ogg(args.ffmpeg, sl, out_path, ln.get("dsp", "dry"))
                flag = "  <-- CHECK" if (dur > exp * 1.9 or dur < exp * 0.45) else ""
                print(f"    OK {ln['id']}.ogg | speech={dur:.2f}s (exp {exp:.2f}s) | {out_path.stat().st_size} B{flag}", flush=True)
                total_ok += 1
        print(f"\nOffline DP resplit done: ok={total_ok}, failed={len(total_failed)}", flush=True)
        return 1 if total_failed else 0

    if args.test:
        lines = [ln for ln in lines if ln["id"] == args.test]
    elif args.only:
        lines = [ln for ln in lines if ln["id"].startswith(args.only)]

    if not lines:
        print("No matching voice lines found.", file=sys.stderr)
        return 1

    todo = []
    skipped = 0
    for ln in lines:
        out_path = out_dir / f"{ln['id']}.ogg"
        if out_path.exists() and out_path.stat().st_size > 1024 and not args.force:
            skipped += 1
        else:
            todo.append(ln)

    print(f"Total selected={len(lines)}, skipped={skipped}, to_generate={len(todo)} via {model}", flush=True)
    if not todo:
        return 0

    batches = pack_batches(todo, max(1, args.max_batch_lines))
    print(f"Packed {len(todo)} lines into {len(batches)} API batch(es) (interval={args.interval:.1f}s, cache={cache_dir})\n", flush=True)

    batch_plans = []
    api_calls_needed = 0
    for b_idx, batch in enumerate(batches, 1):
        voices = unique_voices_in_batch(batch)
        slug = "_".join(voices)
        wav_path = cache_dir / f"batch_{b_idx:02d}_{slug}.wav"
        meta_path = cache_dir / f"batch_{b_idx:02d}_{slug}.json"
        cached = wav_path.exists() and wav_path.stat().st_size > 4096 and not args.force_api
        if not cached:
            api_calls_needed += 1
        batch_plans.append((b_idx, batch, voices, wav_path, meta_path, cached))
        print(f"  Batch {b_idx:02d}/{len(batches):02d}: {len(batch):2d} lines | voices={voices} | {'CACHED' if cached else 'API'} | {batch[0]['id']}..{batch[-1]['id']}", flush=True)

    if args.dry_run:
        print(f"\nDry run complete: {len(batches)} batches, {api_calls_needed} API call(s) needed.")
        return 0

    api_key = os.environ.get("GEMINI_API_KEY", "").strip()
    if api_calls_needed > 0 and not api_key:
        print("ERROR: GEMINI_API_KEY is not set in the environment.", file=sys.stderr)
        return 2

    cache_dir.mkdir(parents=True, exist_ok=True)
    total_ok = 0
    total_failed = []
    print("", flush=True)

    for b_idx, batch, voices, wav_path, meta_path, cached in batch_plans:
        print(f"[{b_idx}/{len(batches)}] voices={voices} lines={len(batch)} ({batch[0]['id']}..{batch[-1]['id']})", flush=True)
        try:
            if cached:
                wav_bytes = wav_path.read_bytes()
                print(f"  [cache hit] {wav_path.name} ({len(wav_bytes)} B)", flush=True)
            else:
                wav_bytes = call_gemini_tts_batch(api_key, model, batch, args.interval)
                wav_path.write_bytes(wav_bytes)
                meta_path.write_text(json.dumps({
                    "model": model,
                    "voices": voices,
                    "line_ids": [ln["id"] for ln in batch],
                }, indent=2), encoding="utf-8")
                print(f"  [cached raw] {wav_path.name} ({len(wav_bytes)} B)", flush=True)

            slices, ok, info = split_wav_by_silence(wav_bytes, len(batch), [ln["text"] for ln in batch])
            if not ok:
                msg = f"split failed ({info}); raw WAV preserved at {wav_path}"
                print(f"  SPLIT WARN: {msg}", file=sys.stderr, flush=True)
                total_failed.extend((ln["id"], msg) for ln in batch)
                continue

            print(
                f"  [split ok] rms<{info.get('rms_thresh')} min_run={info.get('min_run')} "
                f"pauses={info.get('chosen_pause_sec', [])}",
                flush=True,
            )
            for ln, sl, dur in zip(batch, slices, info.get("durations", [0.0] * len(batch))):
                out_path = out_dir / f"{ln['id']}.ogg"
                master_to_ogg(args.ffmpeg, sl, out_path, ln.get("dsp", "dry"))
                print(f"    OK {ln['id']}.ogg | raw={dur:.2f}s | {out_path.stat().st_size} B", flush=True)
                total_ok += 1
        except DailyQuotaExhaustedError as err:
            print(f"  ABORT (daily quota exhausted): {err}", file=sys.stderr, flush=True)
            total_failed.extend((ln["id"], str(err)) for ln in batch)
            break
        except Exception as err:
            print(f"  FAIL batch {b_idx}: {err}", file=sys.stderr, flush=True)
            total_failed.extend((ln["id"], str(err)) for ln in batch)

    print(f"\nVoice generation done: ok={total_ok}, skipped={skipped}, failed={len(total_failed)}", flush=True)
    if total_failed:
        for lid, msg in total_failed:
            print(f"  FAILED: {lid} -> {msg}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
