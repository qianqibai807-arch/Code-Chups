# Code Chups

Detect chord changes in a Windows command prompt. Audio stays on your PC. Microphone samples are processed in memory and never saved.

## Quick start

Open Command Prompt in the extracted folder. If you downloaded the source, run `build.cmd` first. The portable ZIP includes chups.exe.

```bat
chups --help
chups mic
```

Play a steady chord for at least half a second. Press Ctrl+C to stop. If capture fails, check Windows microphone access for desktop apps and the default recording device (44.1 kHz mono).

To analyze an existing recording, replace the example path with your file.

```bat
chups file "C:\Audio\my take.wav"
chups file "C:\Audio\my take.wav" > chords.txt
```

Use standard RIFF WAV with integer PCM (format 1), 16 or 24 bits, mono or stereo, 8 to 192 kHz. Convert MP3, float or extensible WAV files to this format before analysis.

## Reading the output

Each line gives the start of a changed estimate in minutes, seconds and milliseconds. A dash means silence or no clear match.

| Example | Quality |
| --- | --- |
| C | Major |
| Cm | Minor |
| Cdim | Diminished |
| C7 | Dominant seventh |
| Cmaj7 | Major seventh |
| Cm7 | Minor seventh |

All twelve roots use sharp spelling for accidentals. The detector uses a Hann window and FFT to match spectral peaks to chord templates at A4 = 440 Hz. It processes consecutive 320 ms blocks and skips a final fragment under 100 ms. Timing is approximate. Clear sustained chords work best. Harmonics, fast changes, vocals and overlapping instruments can produce incorrect labels. Inversions share the same label.

## Development

Use Windows with .NET Framework 4.x and its C# compiler. No NuGet packages are required.

```bat
build.cmd
test.cmd
```

Tests cover isolated chord frames at three sample rates, silence, single notes and four in-memory WAV layouts. They do not access the microphone. Exit codes are 0 for success, 1 for processing errors and 2 for invalid arguments.
