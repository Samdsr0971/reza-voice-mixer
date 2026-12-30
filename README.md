# Reza Voice Mixer

Your voice + game + music, all together in Discord voice chat.
صدای خودت + بازی + آهنگ، همه با هم توی ویس دیسکورد.

Version 1.1.1 wears the studio-console design created in Google
Stitch (rounded black-and-gold cards, grouped Hardware / Virtual /
Master sections, cassette recorder with live counter, dB readouts) and carries its
own black-and-gold fader icon on the app and the installer.

A black-and-gold console mixer: five hardware input
strips and three virtual strips (game/music loopback, soundboard file
player, second loopback) routed to eight master buses — A1–A5 physical
outputs and B1–B3 virtual (B1 = Discord via VB-CABLE, B2 = recorder
mix, B3 = alt mix / second cable). English by default, Persian
available from the Language selector (the choice is remembered).

## Features

- 8 input strips: device selector, gate + compressor knobs on the
  hardware strips, pan, 3-band EQ, mono, solo, mute, fader + meter
- Lit bus buttons A1–A5 / B1–B3 on every strip — routing is real:
  each strip can feed any combination of the eight buses
- 8 master buses with EQ, fader, meter, mute and limiter each;
  Hardware Out selectors for A1–A5 (plus B1–B3) in the top bar
- Cassette-style recorder/player: record the B2 mix to WAV, play it
  back into the soundboard strip
- Soundboard: play MP3/WAV files into the mix, optional loop
- Preset save/load (JSON), settings remembered between runs
- Echo guard: refuses to capture game sound from the cable itself

## Setup

Download **`RezaMixerSetup.exe`** from the Release — one file with
everything inside: the mixer app and the official VB-CABLE driver
package (donationware by VB-Audio, www.vb-cable.com, included as-is
and unmodified; consider donating at https://vb-audio.com/Cable/).
Press INSTALL, approve the admin prompt, click "Install Driver" in
the VB-Audio window, restart Windows once. Shortcuts are created on
the Desktop and Start Menu; the app lands in
`%LOCALAPPDATA%\RezaVoiceMixer\`.

Then run the mixer, press **START**, and in Discord set
**Settings > Voice & Video > Input Device = CABLE Output**. Keep
Discord **Output Device** on your headset, and never set the Windows
default output to CABLE Input, or it echoes. By default every strip
routes to **B1** (Discord); light up **A1** on a strip to also hear
it in your headset. B2 is the recorder mix; B3 is a second alt mix.

`RezaVoiceMixer.exe` in the Release is the portable mixer only, for
PCs where VB-CABLE is already installed.

## Build

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

Made for Reza — Samdsr0971
