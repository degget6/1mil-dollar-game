#!/bin/bash
# four.sh n seed cfg... in a bench folder (see README): four players on every cfg.json, 2n nights each, one line for each in four.py.
# 0:.7 plays like the owner (his cards, his umbrella), 0:.35 runs from boss to boss, 2:.8 is good with the owner's cards, 2:.9 is good and takes what comes. KB=blade.hero for others: 3.3 Volt, 4.4 Raven, 0.1 Vesper with the katana.
n=$1; seed=$2; shift 2; KB=${KB:-2.1}; mkdir -p out/h; B="lightning+fire+wind+b_area"
for c in "$@"; do for p in "0 .7 $B" "0 .35 $B" "2 .8 $B" "2 .9 base"; do for k in 0 1; do echo "$c $p $k"; done; done; done | xargs -P 4 -L 1 bash -c '
  t=$0.$1.$2.$3.'$KB'; b='${KB%.*}'; h='${KB#*.}'; timeout 900 dotnet ${DLL:-out/bench.dll} picks -only $3 -hero $h -s $1 -leave $2 -n '$n' -blade $b -seed $(('$seed'+$4*100)) -hz 20 -cap 100 -th 1 -f $0.json -raw out/h/$t.$4.json >out/h/log.$t.$4 2>&1 || echo "bad $t"'
KB=$KB python3 "$(dirname "$0")/four.py" "$@"
