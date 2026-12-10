"""Prepare the ElevenLabs MCP exports for offline Unity playback (requires ffmpeg)."""
import array
import json
from pathlib import Path
import subprocess
import wave

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / 'Assets/Resources/FunadosAudio'
LIMITS = {'hit-light': .18, 'hit-heavy': .28, 'hit-spike': .36,
          'dodge': .24, 'launch': .34, 'recovery': .42, 'ko': .85,
          'swing': .35, 'swing-heavy': .45, 'jump': .4, 'jump-air': .5}


def prepare(manifest, evidence=ROOT / 'Evidence/ElevenLabs-2026-12-01'):
    source = evidence / 'originals'
    DEST.mkdir(parents=True, exist_ok=True)
    report = []
    for item in manifest:
        kind = item['kind']
        target = DEST / (kind + '.wav')
        filters = ['silenceremove=start_periods=1:start_duration=0.005:start_threshold=-45dB:start_silence=0.01']
        if kind in LIMITS:
            seconds = LIMITS[kind]
            filters += [f'atrim=duration={seconds}', f'afade=t=out:st={seconds-.035}:d=0.035']
        filters += ['afade=t=in:d=0.003']
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', str(source / (kind + '.mp3')),
                        '-af', ','.join(filters), '-ac', '1', '-ar', '44100', '-c:a', 'pcm_s16le', str(target)], check=True)
        with wave.open(str(target), 'rb') as wav:
            params = wav.getparams()
            samples = array.array('h', wav.readframes(wav.getnframes()))
        peak = max(abs(s) for s in samples)
        if not peak:
            raise ValueError(f'Silent generated audio: {kind}')
        gain = (0.8 if kind.startswith('voice-') else 0.9) * 32767 / peak
        samples = array.array('h', (round(s * gain) for s in samples))
        with wave.open(str(target), 'wb') as wav:
            wav.setparams(params)
            wav.writeframes(samples.tobytes())
        report.append({**{k: v for k, v in item.items() if k != 'url'},
                       'seconds': len(samples) / 44100,
                       'peak': max(abs(s) for s in samples) / 32768,
                       'rms': (sum((s / 32768) ** 2 for s in samples) / len(samples)) ** .5})
        print(kind, f'{len(samples) / 44100:.3f}s')
    (evidence / 'audio-report.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    return report


if __name__ == '__main__':
    import sys
    # Optional second argument: evidence folder (relative to the repo) holding originals/.
    folder = ROOT / sys.argv[2] if len(sys.argv) > 2 else ROOT / 'Evidence/ElevenLabs-2026-12-01'
    prepare(json.loads(Path(sys.argv[1]).read_text(encoding='utf-8')), folder)
