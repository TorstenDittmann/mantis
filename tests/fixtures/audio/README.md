# Audio fixtures

Original synthetic signals, generated and encoded with FFmpeg and libvorbis 1.3.7. The `.ref.wav`
files are libvorbis's own 16-bit decodes of the Ogg files, used as reference PCM by
[AudioFileTests](../../Mantis.Tests/AudioFileTests.cs). They are released with the repository under
its MIT license.

```sh
ffmpeg -f lavfi -i "aevalsrc=0.4*sin(2*PI*(220+2400*t)*t)+0.05*sin(2*PI*9000*t)|0.3*sin(2*PI*330*t)*exp(-2*t)+0.1*sin(2*PI*5000*t):s=44100:d=1" \
  -c:a libvorbis -q:a 3 -metadata LOOPSTART=11025 -metadata LOOPLENGTH=22050 -fflags +bitexact -flags:a +bitexact chirp-stereo.ogg
ffmpeg -f lavfi -i "aevalsrc=0.5*sin(2*PI*440*t)*lt(t\,0.2)+0.25*sin(2*PI*1250*t)*gt(t\,0.2)*exp(-6*(t-0.2)):s=48000:d=0.4" \
  -c:a libvorbis -q:a 2 -fflags +bitexact -flags:a +bitexact tone-mono.ogg
ffmpeg -c:a libvorbis -i chirp-stereo.ogg -c:a pcm_s16le -fflags +bitexact -flags:a +bitexact -map_metadata -1 chirp-stereo.ref.wav
ffmpeg -c:a libvorbis -i tone-mono.ogg -c:a pcm_s16le -fflags +bitexact -flags:a +bitexact -map_metadata -1 tone-mono.ref.wav
```
