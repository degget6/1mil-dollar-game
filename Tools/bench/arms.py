# How much each skill is worth: one good player takes it first and keeps growing it, 60 nights each.
# Build the bench (build.sh), then for every skill: dotnet bench.dll picks -only SKILL -hero 1 -s 2 -leave .8 -n 30 -blade 2 -seed 21000 -hz 20 -cap 100 -th 1 -f balance.json -raw OUT/SKILL.0.json (and SKILL.1.json with -seed 21100)
# arms.py OUT balance.json
import glob, json, sys
at = lambda a, k: sorted(a)[min(len(a) - 1, int(k * len(a)))]
arms = [w['id'] for w in json.load(open(sys.argv[2]))['weapons']]; rows = []
for skill in sorted({f.rsplit('/', 1)[1].split('.')[0] for f in glob.glob(sys.argv[1] + '/*.?.json')}):
    nights = [x for f in glob.glob(f'{sys.argv[1]}/{skill}.?.json') for x in json.load(open(f))]; long = [x['T'] / 60 for x in nights]; share = ''
    if skill in arms: i = arms.index(skill); share = f"{100 * sum(x['DmgBy'][i] / max(1, sum(x['DmgBy'])) for x in nights) / len(nights):.0f}% of the damage"
    rows.append((sum(long) / len(long), f"{skill:10} n{len(nights)} mean {sum(long) / len(long):5.1f} min, half over {at(long, .5):.1f}, a quarter over {at(long, .75):.1f}, lost in city 1 {100 * sum(x['Stage'] == 0 for x in nights) // len(nights)}% {share}"))
print('\n'.join(line for _, line in sorted(rows, reverse=True)))
