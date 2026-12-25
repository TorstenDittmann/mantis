#!/bin/bash
# Paint a thing of the turntable for the scroll: shoot.sh NAME STAGE EYE [height] [tone] writes Art/tale/pictures/NAME.png.
# TICK chooses the moment of something that moves. For example: shoot.sh hihi show:ape "0,1.3,-4.6:0,1.15,0:36" 760
set -e; cd "$(git rev-parse --show-toplevel)"; T=$(mktemp -d); P=samples/NightParade
for pass in albedo normals depth; do NIGHT_STAGE=$2 NIGHT_EYE=$3 dotnet src/Mantis.Cli/bin/Release/net11.0/mantis.dll capture --project $P --tick ${TICK:-40} --quality review --width 1000 --height 1000 --pass $pass --out $T/$1-$pass.png > /dev/null; done
dotnet run -c Release --file $P/Art/tale/ink.cs -- $T $1 $P/Art/tale/pictures/$1.png ${4:-640} ${5:-1}; rm -r $T
