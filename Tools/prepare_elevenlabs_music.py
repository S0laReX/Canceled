"""Prepare instrumental MCP exports as normalized mono PCM game loops."""
import array
import json
import math
from pathlib import Path
import subprocess
import sys
import wave

ROOT = Path(__file__).resolve().parents[1]
EVIDENCE = ROOT / 'Evidence/ElevenLabs-Music-2026-12-01'
DEST = ROOT / 'Assets/Resources/FunadosAudio'
RATE = 22050


def prepare(manifest, evidence=EVIDENCE):
    DEST.mkdir(parents=True, exist_ok=True)
    report = []
    for item in manifest:
        track = item['track']
        decoded = evidence / f'decoded-{track}.wav'
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i',
                        str(evidence / 'originals' / f'music-{track}.mp3'),
                        '-ac', '1', '-ar', str(RATE), '-c:a', 'pcm_s16le', str(decoded)], check=True)
        with wave.open(str(decoded), 'rb') as wav:
            data = array.array('h', wav.readframes(wav.getnframes()))
        # Keep sixteen bars at the requested tempo. Crossfade the following tail into
        # the start, preserving the loop duration and continuity at the wrap point.
        frames = round(RATE * 60 / item['bpm'] / 4) * 16 * 16
        blend = round(RATE * .08)
        if len(data) < frames + blend:
            raise ValueError(f'Generated track {track} is too short for the intended loop')
        samples = array.array('f', (s / 32768 for s in data[:frames]))
        for i in range(blend):
            weight = i / (blend - 1)
            samples[i] = (data[frames + i] / 32768) * (1 - weight) + samples[i] * weight
        # Smooth a 2 ms neighborhood of the wrap to remove a possible sample click.
        boundary = (samples[0] + samples[-1]) * .5
        for i in range(44):
            weight = i / 43
            samples[i] = boundary * (1 - weight) + samples[i] * weight
            samples[-1-i] = boundary * (1 - weight) + samples[-1-i] * weight
        rms = math.sqrt(sum(s * s for s in samples) / frames)
        peak = max(abs(s) for s in samples)
        gain = .17 / rms
        if peak * gain > .9:
            for _ in range(4):
                limited = array.array('f', (.9 * math.tanh(s * gain / .9) for s in samples))
                measured = math.sqrt(sum(s * s for s in limited) / frames)
                gain *= .17 / measured
            output = array.array('h', (round(s * 32767) for s in limited))
        else:
            output = array.array('h', (round(s * gain * 32767) for s in samples))
        with wave.open(str(DEST / f'music-{track}.wav'), 'wb') as wav:
            wav.setparams((1, 2, RATE, 0, 'NONE', 'not compressed'))
            wav.writeframes(output.tobytes())
        measured_rms = math.sqrt(sum((s / 32768) ** 2 for s in output) / frames)
        seam = abs(output[0] - output[-1]) / 32768
        if not .1496 <= measured_rms <= .1904 or seam > .02:
            raise ValueError(f'Track {track} failed loudness/seam check: rms={measured_rms}, seam={seam}')
        report.append({**{k: v for k, v in item.items() if k != 'url'},
                       'samples': frames, 'seconds': frames / RATE,
                       'rms': measured_rms, 'peak': max(abs(s) for s in output) / 32768,
                       'seam_jump': seam})
        decoded.unlink()
        print(f'music-{track}: {frames/RATE:.2f}s, RMS {measured_rms:.4f}, seam {seam:.5f}')
    (evidence / 'music-report.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')


if __name__ == '__main__':
    # Optional second argument: evidence folder (relative to the repo) holding originals/.
    folder = ROOT / sys.argv[2] if len(sys.argv) > 2 else EVIDENCE
    prepare(json.loads(Path(sys.argv[1]).read_text(encoding='utf-8')), folder)
