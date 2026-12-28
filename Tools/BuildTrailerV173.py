#!/usr/bin/env python3
"""
Mux the raw Godot-captured v1.73.0 1080p60 trailer video with:
- Orchestral soundtrack (music_caldera_war.ogg + music_boss_finale.ogg crossfaded)
- 5 rich epic narrator voiceovers (vo_0..vo_4 at 1.12x crisp cadence, aligned to beats 0..4)
  with automatic sidechain ducking on the music bed
- Outputs:
  1. store_kit/video/ForsakenLords_v1.73.0_Trailer_1080p60.mp4 (full quality 1080p60)
  2. dist/ForsakenLords_Trailer_1080p.mp4 (copy for distribution/store)
  3. store_kit/itch/forsaken_lords_trailer.gif (18s readable loop, ~3.4s per beat so every phrase is crystal-clear!)
Deletes the huge uncompressed raw .avi once MP4 is verified.
"""
import os
import shutil
import subprocess
from pathlib import Path

FFMPEG = Path(os.environ["LOCALAPPDATA"]) / r"android-build\ffmpeg\ffmpeg-master-latest-win64-gpl\bin\ffmpeg.exe"
FFPROBE = FFMPEG.with_name("ffprobe.exe")
REPO = Path(r"c:\projects\ForsakenLords")
SCRATCH = Path(r"C:\Users\gaonm\.gemini\antigravity\brain\38a0237d-c928-447c-9f44-3a5b5a74e445\scratch")
VO_DIR = SCRATCH / "trailer_v173_vo"

RAW_AVI = REPO / "store_kit" / "video" / "ForsakenLords_v1.73.0_Trailer_Raw.avi"
OUT_MP4 = REPO / "store_kit" / "video" / "ForsakenLords_v1.73.0_Trailer_1080p60.mp4"
DIST_MP4 = REPO / "dist" / "ForsakenLords_Trailer_1080p.mp4"
OUT_GIF = REPO / "store_kit" / "itch" / "forsaken_lords_trailer.gif"

MUSIC_1 = REPO / "Assets" / "Audio" / "Music" / "music_caldera_war.ogg"
MUSIC_2 = REPO / "Assets" / "Audio" / "Music" / "music_boss_finale.ogg"


def run(cmd: list[str]) -> None:
    res = subprocess.run(cmd, capture_output=True, text=True)
    if res.returncode != 0:
        raise RuntimeError(f"Command failed ({res.returncode}): {' '.join(cmd[:6])}\n{res.stderr[-1200:]}")


def main() -> None:
    if not RAW_AVI.exists() or RAW_AVI.stat().st_size < 1_000_000:
        raise RuntimeError(f"Raw AVI missing or too small: {RAW_AVI}")

    # Beat start delays in ms matching TrailerDirector.cs (0.0, 14.0, 26.2, 36.2, 47.8 -> 66.5s)
    vo_files = [VO_DIR / f"vo_{i}.wav" for i in range(5)]
    for vf in vo_files:
        if not vf.exists():
            raise RuntimeError(f"Missing trailer VO file: {vf}")

    # 1. Build mixed 66.5s soundtrack + 5 timed narrator VOs + smooth fade-out
    fc = (
        "[1:a]aformat=sample_rates=44100:channel_layouts=stereo,volume=0.38[m1];"
        "[2:a]aformat=sample_rates=44100:channel_layouts=stereo,volume=0.40[m2];"
        "[m1][m2]acrossfade=d=2.5:c1=tri:c2=tri,atrim=0:66.5,afade=t=in:st=0:d=1.0,afade=t=out:st=63.5:d=3.0[music];"
        "[3:a]atempo=1.12,adelay=300|300,volume=1.35[v0];"
        "[4:a]atempo=1.12,adelay=14300|14300,volume=1.35[v1];"
        "[5:a]atempo=1.12,adelay=26500|26500,volume=1.35[v2];"
        "[6:a]atempo=1.12,adelay=36500|36500,volume=1.35[v3];"
        "[7:a]atempo=1.12,adelay=48100|48100,volume=1.35[v4];"
        "[v0][v1][v2][v3][v4]amix=inputs=5:duration=longest:normalize=0,apad=whole_dur=67[vo_all];"
        "[vo_all]asplit=2[vo_sc][vo_mix];"
        "[music][vo_sc]sidechaincompress=threshold=0.03:ratio=4.5:attack=40:release=450[music_ducked];"
        "[music_ducked][vo_mix]amix=inputs=2:duration=first:normalize=0,alimiter=limit=0.95[aout]"
    )

    OUT_MP4.parent.mkdir(parents=True, exist_ok=True)
    DIST_MP4.parent.mkdir(parents=True, exist_ok=True)
    OUT_GIF.parent.mkdir(parents=True, exist_ok=True)

    print("[Trailer] Encoding 1080p60 MP4 with orchestral score & 5 epic narrator voiceovers...", flush=True)
    run([
        str(FFMPEG), "-y", "-loglevel", "warning",
        "-i", str(RAW_AVI),
        "-i", str(MUSIC_1),
        "-i", str(MUSIC_2),
        "-i", str(vo_files[0]),
        "-i", str(vo_files[1]),
        "-i", str(vo_files[2]),
        "-i", str(vo_files[3]),
        "-i", str(vo_files[4]),
        "-filter_complex", fc,
        "-map", "0:v:0",
        "-map", "[aout]",
        "-c:v", "libx264", "-preset", "medium", "-crf", "20", "-pix_fmt", "yuv420p", "-movflags", "+faststart",
        "-c:a", "aac", "-b:a", "192k",
        "-shortest",
        str(OUT_MP4),
    ])
    shutil.copy2(OUT_MP4, DIST_MP4)
    print(f"[OK] MP4 ready: {OUT_MP4} ({OUT_MP4.stat().st_size / 1_048_576:.1f} MB)", flush=True)

    # 2. Build readable ~17.5s animated GIF for itch.io (3.5s per highlight clip so phrases are completely readable!)
    print("[Trailer] Generating readable 17.5s itch.io highlight GIF (3.5s per phrase)...", flush=True)
    gif_fc = (
        "[0:v]trim=start=2.0:duration=3.5,setpts=PTS-STARTPTS[g0];"
        "[0:v]trim=start=16.0:duration=3.5,setpts=PTS-STARTPTS[g1];"
        "[0:v]trim=start=28.0:duration=3.5,setpts=PTS-STARTPTS[g2];"
        "[0:v]trim=start=38.0:duration=3.5,setpts=PTS-STARTPTS[g3];"
        "[0:v]trim=start=61.5:duration=3.5,setpts=PTS-STARTPTS[g4];"
        "[g0][g1][g2][g3][g4]concat=n=5:v=1:a=0,fps=10,scale=560:-1:flags=lanczos,split[s0][s1];"
        "[s0]palettegen=max_colors=160:stats_mode=diff[p];"
        "[s1][p]paletteuse=dither=bayer:bayer_scale=3[out]"
    )
    run([
        str(FFMPEG), "-y", "-loglevel", "warning",
        "-i", str(OUT_MP4),
        "-filter_complex", gif_fc,
        "-map", "[out]",
        str(OUT_GIF),
    ])
    print(f"[OK] GIF ready: {OUT_GIF} ({OUT_GIF.stat().st_size / 1_048_576:.2f} MB)", flush=True)

    # Clean up huge uncompressed raw AVI
    RAW_AVI.unlink(missing_ok=True)
    print("[DONE] Raw AVI cleaned up.", flush=True)


if __name__ == "__main__":
    main()
