#!/bin/bash
# Usage: run.sh OUT, from the root of the patched clone. WINDOWS=0 leaves out the windowed runs.
out=$1; mkdir -p "$out"; export MANTIS_RENDER_SCALE=1
cli="dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll benchmark --project samples/Ridgeway --quality standard --width ${W:-1920} --height ${H:-1080} --tick 500"
W3=wide,low,forest=3
shipped="noground flatground noplants nograss noshrubs nopines still plain nocasters noshadows"
wood="$W3,noground $W3,flatground $W3,noplants $W3,nograss $W3,noshrubs $W3,nopines $W3,still $W3,plain $W3,nocasters $W3,noshadows $W3,noimpostor $W3,nolevels $W3,onlyimpostor $W3,rich $W3,rich,noimpostor $W3,rich,nolevels $W3,grassreach=40 $W3,grassreach=150 $W3,pineshadowreach=60 $W3,pineshadowreach=200 $W3,pinereach=130 wide,low,forest=2 wide,low,forest=4.5 wide,low,forest=6"
n=0
off() { n=$((n+1)); RIDGEWAY_VARIANT=$1 $cli --frames ${F:-240} > "$out/off-$(printf %03d $n)-$1.json" 2>> "$out/errors.txt" || echo "FAILED off $1"; }
win() { n=$((n+1)); t="$out/traces"; mkdir -p "$t"; f="win-$(printf %03d $n)-$1"; RIDGEWAY_VARIANT=$1,until=980 MANTIS_VSYNC=0 $cli --windowed --frames 36000 --trace "$t/$f.json" > "$out/$f.json" 2>> "$out/errors.txt" || echo "FAILED win $1"; }
rev() { echo "$@" | tr ' ' '\n' | sed '1!G;h;$!d'; }
batch() { base=$1; shift; i=0; for v in "$@"; do [ $((i % 4)) = 0 ] && off $base; off $v; i=$((i+1)); done; off $base; }
RIDGEWAY_VARIANT=$W3 $cli --frames 60 > /dev/null 2>&1; RIDGEWAY_VARIANT=none $cli --frames 60 > /dev/null 2>&1   # warm-up
batch none $shipped; batch $W3 $wood; batch $W3 $(rev $wood); batch none $(rev $shipped)
[ "$WINDOWS" = 0 ] && exit
wins="$W3 none $W3,noplants $W3,nograss $W3,nopines $W3,noground $W3,flatground $W3,nocasters $W3,noshadows $W3,noimpostor $W3,onlyimpostor $W3,rich $W3,rich,noimpostor $W3,rich,nolevels wide,low,forest=2 wide,low,forest=6"
win $W3
for v in $wins $(rev $wins); do win $v; done
