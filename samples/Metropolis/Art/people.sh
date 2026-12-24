#!/bin/sh
# Build every figure: people.sh BLENDER MPFB_DATA UAL1.glb OUTPUT_DIR [FIGURE...]
blender=$1 data=$2 library=$3 out=$4
shift 4
[ $# -gt 0 ] || set -- salaryman manager student worker neighbor office shopper artist aunt friend rider
here=$(cd "$(dirname "$0")" && pwd)
printf '%s\n' "$@" | xargs -P 3 -I{} sh -c '"$1" -b --python "$2/people.py" -- "$3" "$4" {} "$5" > "$5/{}.log" 2>&1; grep -E "Error|WALK|RUN|LEVEL" "$5/{}.log"' _ "$blender" "$here" "$data" "$library" "$out"
