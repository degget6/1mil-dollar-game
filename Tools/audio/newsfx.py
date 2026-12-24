# Extra sounds built on synth.py. Run (group = sfx | wind | old | cyber | air | gun | tram | winter | check):
#   Blender -b -P newsfx.py -- <group>
import os, sys
here = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, here)
import synth
from synth import *
from measure import measure

synth.OUT = os.path.join(here, "out")
LUFS.update(coin=-19.5, buy=-15.5, shop_in=-15.0, shop_out=-17.0, fire=-19.0, fire_burst=-14.0, pull=-16.0, shadow=-18.0,
    time_slow=-15.5, shield_on=-15.5, shield_off=-15.5, phoenix=-14.0, sky=-12.7, eclipse=-13.5, siren=-16.0, disco=-19.0,
    airmail=-17.0, turbo=-15.0, thermos=-17.0, door_open=-14.5, travel=-16.0, robot_death=-19.0, robot_talk=-19.5,
    jump=-18.5, jump_double=-17.5, land=-18.5, land_heavy=-14.0, gust=-18.0, tornado=-16.5, hurricane=-13.7, guard_hit=-17.5, guard_break=-15.0, charge_warn=-15.5, tram_bell=-15.5, tram_pass=-14.5, lantern_on=-15.5, lantern_out=-17.5, freeze=-20.0, snowstep=-22.5,
    clown_laugh=-20.0, radio=-22.0, moonstep=-25.0, shot=-18.5)
SOFT.update(gust=(5000, .35), guard_hit=(6000, .35), land=(4500, .3), jump=(5500, .3), tornado=(4500, .3), shot=(5200, .45))  # heard hundreds of times in a run

def end(x, d, f=.08):  # cut to d seconds with a soft tail
    x = x[:N(d)].copy(); k = min(len(x), N(f)); x[-k:] *= np.linspace(1, 0, k) ** 2; return x

def square(f): return np.tanh(4 * osc(f))

def choir(m, d, a="u", b="a"):
    f = hz(m)
    return voice(d, [f * .97, f, f * 1.005, f], vow(a, b, 1.1), .12, .008, 0, 1.1)

def make():
    for i, (m, gap) in enumerate([(95, .035), (97, .03), (93, .042)], 1):
        y = mix((ping(hz(m), .14, .05, (1, 2.76, 4.07), (1, .35, .15)), 0, .7), (ping(hz(m + 7), .12, .05, (1, 2.76), (1, .3)), gap, .8),
                (norm(nburst(.02, 5000, 12000, .003)), 0, .25))
        sfx(f"coin_{i}", end(y, .15, .03))

    scrape = svf(noise(.45), sweep(2200, 6500, .45), 5) * bump(.45, .75, 1.5) * (1 + .5 * sine(70, .45))
    y = mix((ping(hz(88), .5, .2), 0, .6), (ping(hz(93), .6, .25), .09, .7), (norm(nburst(.05, 2000, 9000, .01)), 0, .5),
            (norm(scrape), .2, .5), (ping(3100, .35, .12, (1, 1.47), (1, .5)), .62, .25))
    sfx("buy", end(verb(y, .4, .18, 8000), 1.1, .2))

    def doorbell(a, b): return mix((bell(a, .7, .3), 0, .8), (bell(b, .9, .4), .16, .8))
    warm = sum(rhodes(m, 1.0, .6) for m in (57, 60, 64, 71))
    sfx("shop_in", end(verb(mix((doorbell(88, 84), 0, 1), (warm, .28, .3)), .7, .25), 1.7, .35))
    warm = sum(rhodes(m, .5, .5) for m in (55, 59, 62, 64))
    sfx("shop_out", end(verb(mix((doorbell(79, 84), 0, .9), (warm, .25, .25)), .5, .2), 1.1, .25))

    for i, (a, b, d) in enumerate([(250, 1800, .32), (320, 2300, .28)], 1):
        crackle = np.where(rng.random(N(d)) < .006, rng.uniform(-1, 1, N(d)), 0) * bump(d, .4, 1)
        y = mix((norm(whoosh(d, a, b, a * 2, .9, .3, 1.3)), 0, 1), (norm(filt(noise(d), 80, 500) * bump(d, .2, 2)), 0, .7),
                (norm(filt(crackle, 1500, 8000)), 0, .35))
        sfx(f"fire_{i}", y)

    d = .8; t = T(d)
    crackle = np.where(rng.random(len(t)) < .008, rng.uniform(-1, 1, len(t)), 0) * np.exp(-t / .25)
    roar = svf(noise(d), 2600 * np.exp(-t / .25) + 300, .7, "lp") * dec(d, .2, .015)
    y = mix((norm(roar), 0, 1), (thump(150, 60, .3, .09), 0, .6), (norm(filt(crackle, 1200, 8000)), .04, .5),
            (norm(whoosh(.4, 400, 3000, 800)), 0, .5))
    sfx("fire_burst", end(verb(sat(y, 1.6), .35, .14, 4000), .9, .2))

    d = .8; t = T(d); ramp = (t / d) ** 2.2 * np.clip((d - t) / .03, 0, 1)
    y = svf(noise(d), sweep(1400, 120, d), 3) * ramp * 2 + osc(sweep(260, 55, d)) * ramp * .8 + sat(osc(sweep(131, 40, d)) * 3) * ramp * .35
    sfx("pull", mix((norm(y), 0, 1), (thump(120, 45, .18, .05), d - .02, .6)))

    d = .55; t = T(d)
    air = svf(noise(d), 900 + 1600 * np.sin(np.pi * t / d), 7) * bump(d, .4, 1.6)
    ghost = (osc(hz(76) * (1 + .03 * np.sin(TAU * 7 * t)) * (1.2 - .35 * t / d)) + .5 * osc(hz(82) * (1.2 - .35 * t / d))) * bump(d, .45, 2)
    sfx("shadow", end(verb(mix((norm(air), 0, 1), (norm(ghost), 0, .25)), .8, .4, 6000), 1.0, .25))

    d = 1.3; t = T(d)
    speed = .12 + .88 * (1 - t / d) ** 1.6
    ph = np.cumsum(speed * (1 + .03 * np.sin(TAU * 7 * t))) / SR
    y = sum(np.sin(TAU * hz(m) * ph) + .3 * np.sin(TAU * 2 * hz(m) * ph) for m in (57, 64, 69, 72))
    y = svf(y / 6, 300 + 4000 * speed, .8, "lp") * np.clip(t / .01, 0, 1) * np.clip((d - t) / .25, 0, 1)
    ticks = np.zeros(len(t))
    for s in (0, .12, .28, .49, .77, 1.12):
        k = norm(nburst(.03, 1800, 6000, .004)); i = N(s); ticks[i:i + len(k)] += k
    sfx("time_slow", verb(mix((norm(y), 0, 1), (ticks, 0, .3)), .4, .18))

    y = mix((norm(whoosh(.35, 600, 5000, 3000, 2, .7)), 0, .4), (bell(81, .8, .35), .18, .6), (bell(88, .8, .35), .24, .5),
            (bell(93, .7, .3), .30, .4), (osc(sweep(220, 440, .4)) * bump(.4, .7), 0, .4))
    sfx("shield_on", end(verb(y, .8, .3, 8000), 1.2, .3))
    shards = [(ping(f, .25, .06, (1, 1.71, 2.9), (1, .5, .25)), s, g) for f, s, g in
              [(2350, .0, .5), (3120, .025, .4), (1870, .05, .45), (2760, .09, .3), (3650, .13, .25), (2100, .19, .2)]]
    y = mix((norm(nburst(.12, 2500, 12000, .025)), 0, .8), *shards, (bell(81, .6, .2), .02, .3), (bell(75, .7, .25), .14, .35))
    sfx("shield_off", end(verb(y, .5, .22, 9000), .9, .2))

    d = 2.0; t = T(d)
    swell = np.clip(t / 1.3, 0, 1) ** 1.3 * np.clip((d - t) / .35, 0, 1) * .85 + .15 * np.clip(t / .05, 0, 1) * np.clip((d - t) / .35, 0, 1)
    ch = sum(choir(m, d) for m in (57, 64, 69, 73, 76)) / 3
    gliss = osc(sweep(hz(57), hz(81), d))
    fire = svf(noise(d), sweep(300, 4500, d), 1.0)
    crackle = filt(np.where(rng.random(len(t)) < .004, rng.uniform(-1, 1, len(t)), 0), 1500, 8000)
    y = mix((norm(ch * swell), 0, 1), (gliss * swell, 0, .12), (norm(fire * swell), 0, .45), (norm(crackle * swell), 0, .3),
            *[(bell(m, .7, .25), 1.15 + i * .1, .16) for i, m in enumerate((81, 85, 88, 93))])
    sfx("phoenix", end(verb(y, .9, .3, 7000), 2.0, .3))

    d = 1.5; t = T(d)
    rumble = filt(noise(d), 35, 400) * np.exp(-t / .5) * (1 + .7 * filt(noise(d), None, 14) / .03).clip(0, 3)
    y = mix((norm(nburst(.12, 900, 12000, .02)), 0, .9), (thump(150, 32, d, .35), .02, .9), (norm(rumble), .02, .9),
            (norm(nburst(.08, 1500, 10000, .015)), .09, .6),
            *[(ping(hz(m), .5, .16, (1, 2.76), (1, .3)), .35 + i * .11, .16) for i, m in enumerate((100, 105, 97, 108, 103, 112))])
    sfx("sky", end(verb(sat(y, 1.8), .7, .2, 7000), 1.5, .3))

    d = 2.0
    gong = ping(98, d, 1.0, (1, 1.48, 2.09, 2.74, 3.76, 5.1), (1, .8, .65, .45, .3, .18)) + .5 * ping(98.8, d, 1.0, (1, 1.48, 2.09), (1, .7, .5))
    wet = end(verb(gong, .9, .4, 3500), 1.75, .02)[::-1]
    y = mix((norm(wet), 0, 1), (thump(98, 40, .25, .09), 1.72, .7), (norm(ping(147, .28, .12, (1, 2.09), (1, .4))), 1.72, .3))
    sfx("eclipse", end(y, 2.0, .12))

    d = .8; t = T(d)
    f = 750 + 320 * np.sin(TAU * 2.5 * t - np.pi / 2)
    y = (square(f) * .35 + osc(f) + .2 * osc(f * 2)) * np.clip(t / .02, 0, 1) * np.clip((d - t) / .08, 0, 1)
    sfx("siren", verb(filt(y, 300, 3800), .25, .15))

    d = .22; t = T(d)
    y = square(sweep(2400, 500, d) * (1 + .12 * np.sign(np.sin(TAU * 32 * t)))) * dec(d, .09, .002)
    sfx("disco", verb(mix((filt(y, 300, 5000), 0, .7), (thump(140, 70, .1, .03), 0, .6), (hat(.015), .11, .3)), .15, .14))

    d = .9; t = T(d)
    f = sweep(2400, 700, d) * (1 + .012 * np.sin(TAU * 9 * t))
    env = np.clip(t / .05, 0, 1) * (.4 + .6 * t / d) * np.clip((d - t) / .03, 0, 1)
    y = (osc(f) + .08 * osc(2 * f) + .25 * svf(noise(d), f, 12)) * env
    sfx("airmail", mix((y, 0, 1), (thump(190, 70, .2, .05), d, .9), (norm(nburst(.1, 300, 2500, .025)), d, .5)))

    d = .75; t = T(d)
    f = np.interp(t, [0, .15, .2, .35, .4, .75], [55, 120, 85, 170, 130, 330])
    rev = sat((2 * ((np.cumsum(f) / SR) % 1) - 1) + .6 * osc(f / 2) + .3 * noise(d), 2.5)
    rev = svf(rev, f * 9, .9, "lp") * np.clip(t / .02, 0, 1) * np.clip((d - t) / .08, 0, 1) * (1 + .35 * square(f / 4))
    y = mix((norm(rev), 0, .8), (norm(whoosh(.5, 800, 6000, 4000)), .45, .35),
            *[(bell(m, .5, .18), .66 + i * .06, .28) for i, m in enumerate((88, 93, 97, 100, 105))])
    sfx("turbo", end(verb(y, .4, .2, 8000), 1.4, .25))

    def gulp(f): 
        d = .13
        return osc(sweep(f, f * 2.6, d)) * bump(d, .35, 1.5) + .25 * norm(nburst(d, 200, 900, .03, .01))
    d = .6; t = T(d)
    sigh = voice(d, [250, 270, 210, 165], vow("a", "uh", 1.1), .9, .02, 0, 1) * bump(d, .25, 1.3)
    sfx("thermos", verb(mix((gulp(190), 0, 1), (gulp(170), .18, .9), (gulp(150), .36, .9), (norm(sigh), .6, .7)), .25, .12))

    d = 2.5; t = T(d)
    creak = svf(saw(1, d) * 0 + (2 * ((np.cumsum(np.interp(t, [0, .5, 1.1, d], [38, 55, 42, 60])) / SR) % 1) - 1), 700, 3) * bump(d, .25, 1.5)
    grind = filt(noise(d), 40, 220) * bump(d, .3, 1.5)
    ch = sum(choir(m, 2.0, "o", "a") for m in (60, 64, 67, 72)) * bump(2.0, .55, 1.3)
    y = mix((thump(90, 38, .7, .2), 0, .8), (norm(grind), 0, .6), (norm(creak), 0, .3), (norm(ch), .45, .8),
            *[(bell(m, 1.0, .35), 1.0 + i * .14, .13) for i, m in enumerate((84, 88, 91, 96, 100))])
    sfx("door_open", end(verb(y, .9, .3, 7000), 2.5, .45))

    d = 1.5; t = T(d)
    air = whoosh(d, 150, 3500, 250, 2.2, .6, 1.3) * (1 + .5 * np.sin(TAU * np.cumsum(5 + 22 * np.sin(np.pi * t / d)) / SR))
    tube = whoosh(d, 80, 900, 120, 6, .6, 1.5)
    tone = osc(np.interp(t, [0, .9, d], [110, 520, 140])) * bump(d, .6, 2)
    sfx("travel", end(verb(mix((norm(air), 0, 1), (norm(tube), 0, .5), (tone, 0, .15)), .7, .25), 1.6, .2))

    for i, (f0, d, wob) in enumerate([(520, .9, 14), (700, .75, 22), (380, 1.1, 9)], 1):
        t = T(d); x = t / d
        f = f0 * (1 - .85 * x ** 1.5) * (1 + .09 * np.sin(TAU * wob * t * (1 - .6 * x)))
        y = (square(f) * .4 + osc(f) + .2 * osc(f * 3.01)) * np.clip(t / .01, 0, 1) * np.clip((d - t) / .2, 0, 1)
        clunk = ping(230 + 60 * i, .3, .06, (1, 2.32, 3.9), (1, .6, .3))
        sfx(f"robot_death_{i}", verb(mix((filt(y, 90, 4000), 0, .8), (norm(clunk), d - .08, .6),
                                         (ping(1400 + 200 * i, .12, .04), d + .08, .2)), .2, .12))

    for i, seq in enumerate([[72, 76, 71, 74, 67], [67, 67, 79, 72], [76, 72, 69, 74, 72, 81]], 1):
        parts = []; s = 0
        for k, m in enumerate(seq):
            d = .05 + .025 * ((k + i) % 3); t = T(d)
            f = hz(m) * (1 + (.12 if k % 2 else -.08) * t / d)
            y = square(f) * (.6 + .4 * np.sin(TAU * 45 * t))
            y = svf(y, 900 + 500 * ((k * i) % 3), 2) * np.minimum(1, t / .006) * np.clip((d - t) / .012, 0, 1)
            parts.append((y, s, 1)); s += d + .018
        sfx(f"robot_talk_{i}", mix(*parts))

# ---------- jump, wind, shields ----------
def make_wind():
    # jump: the sole pushes off, then the coat pulls air upwards
    for i, (a, b, d, heel) in enumerate([(380, 1700, .20, 190), (450, 2000, .18, 165), (330, 1500, .22, 210)], 1):
        y = mix((norm(whoosh(d, a, b, b * .8, 1.2, .55, 1.5)), .02, .75), (thump(heel, heel * .55, .07, .018), 0, .7), (norm(nburst(.05, 700, 3200, .012, .003)), 0, .45),
                (osc(sweep(170, 300, .12)) * bump(.12, .4), .01, .22))
        sfx(f"jump_{i}", y)
    y = mix((norm(whoosh(.32, 500, 3000, 1400, 1.5, .4, 1.4)), 0, .8), (osc(sweep(330, 700, .2)) * bump(.2, .35), 0, .3), (bell(88, .35, .12), .03, .14), (thump(150, 80, .1, .03), 0, .45))
    sfx("jump_double", end(verb(y, .4, .18, 7000), .6, .15))
    for i, (h, lo, hi, gap) in enumerate([(135, 350, 2200, .028), (120, 300, 1900, .04), (150, 420, 2500, .02)], 1):   # both feet, then grit
        y = mix((thump(h, h * .5, .12, .035), 0, 1), (norm(nburst(.07, lo, hi, .014, .002)), 0, 1.1), (thump(h * .9, h * .45, .1, .03), gap, .6), (norm(filt(noise(.12), 900, 3500) * bump(.12, .25, 2)), .03, .4))
        sfx(f"land_{i}", y)
    d = .9
    y = mix((thump(120, 34, .7, .17), 0, 1), (norm(nburst(.4, 60, 700, .1)), 0, .8), (norm(nburst(.12, 500, 5000, .025)), 0, .5), (norm(whoosh(.6, 900, 2200, 300, 1, .2, 1.4)), .02, .6))
    sfx("land_heavy", end(verb(sat(y, 1.8), .5, .18, 4500), d, .25))
    # gust: soft front, wide body, a faint whistle that slides away
    for i, (a, b, c, w) in enumerate([(260, 1500, 420, 79), (300, 1750, 380, 76), (230, 1350, 460, 81)], 1):
        d = .5; t = T(d)
        whistle = svf(noise(d), hz(w) * (1.05 - .25 * t / d) * 2, 22) * bump(d, .35, 2)
        y = mix((norm(whoosh(d, a, b, c, .9, .3, 1.5)), 0, 1), (norm(filt(noise(d), 70, 420) * bump(d, .28, 2)), 0, .75), (norm(whistle), 0, .16), (thump(110, 60, .15, .05), .05, .3))
        sfx(f"gust_{i}", end(verb(y, .4, .15, 4500), .7, .2))
    d = 2.2; t = T(d); turn = 1 + .45 * np.sin(TAU * np.cumsum(3.2 + 1.2 * np.sin(np.pi * t / d)) / SR)   # tornado: air that goes round and round
    env = np.clip(t / .25, 0, 1) * np.clip((d - t) / .9, 0, 1)
    y = mix((norm(svf(noise(d), 520 * turn, 1.3) * turn), 0, 1), (norm(filt(noise(d), 45, 260)), 0, .7), (norm(svf(noise(d), 1250 * turn, 9) * turn), 0, .2))
    sfx("tornado", end(verb(y * np.pad(env, (0, len(y) - len(env)))[:len(y)], .6, .2, 4000), d, .3))
    d = 2.5; t = T(d); spin = 1 + .35 * np.sin(TAU * np.cumsum(2 + 4 * np.clip(t / 1.2, 0, 1)) / SR); up = np.clip(t / 1.1, 0, 1) ** 1.4 * np.clip((1.32 - t) / .1, 0, 1)   # rises for 1.2 s, then everyone falls
    y = mix((norm(svf(noise(d), (350 + 1300 * np.clip(t / 1.2, 0, 1)) * spin, 1.0) * spin * up), 0, 1), (norm(filt(noise(d), 35, 220) * up), 0, .9), (norm(svf(noise(d), (900 + 900 * np.clip(t / 1.2, 0, 1)) * spin, 14) * up), 0, .22),
            (thump(110, 30, 1.1, .28), 1.2, 1.3), (norm(nburst(.7, 60, 1800, .16)), 1.2, .9), *[(thump(140 - 12 * k, 60, .15, .04), 1.24 + .055 * k, .45) for k in range(5)])
    sfx("hurricane", end(verb(sat(y, 1.6), .8, .2, 4500), d, .4))
    # shield: a dull metal clank, never a bell
    for i, (f, g) in enumerate([(760, .9), (660, 1.0), (870, .8)], 1):
        y = mix((ping(f, .3, .05, (1, 1.58, 2.41, 3.37), (1, .7, .5, .25)), 0, .7), (thump(190, 95, .12, .03), 0, .4), (norm(nburst(.05, 1200, 6000, .007)), 0, .6 * g))
        sfx(f"guard_hit_{i}", end(verb(y, .2, .1, 5000), .35, .1))
    y = mix((norm(nburst(.25, 700, 7000, .04)), 0, .8), (thump(150, 50, .35, .09), 0, .9), (ping(330, .6, .13, (1, 1.51, 2.33, 3.6), (1, .7, .5, .3)), 0, .6),
            *[(ping(f, .3, .06, (1, 1.62, 2.7), (1, .5, .25)), s, g) for f, s, g in ((520, .16, .4), (450, .29, .32), (610, .39, .22), (490, .46, .14))])   # it bounces on the street
    sfx("guard_break", end(verb(sat(y, 1.4), .4, .15, 5500), .95, .25))
    d = .7; t = T(d)   # charger: a bull's snort and a hoof
    snort = voice(d, [120, 185, 150, 95], vow("uh", "a", .9), .7, .05, .6, 1.2) * bump(d, .4, 1.3)
    y = mix((norm(snort), 0, 1), (norm(whoosh(.3, 500, 1700, 700, 1.2, .6)), 0, .4), (thump(130, 55, .12, .04), .42, .7), (norm(filt(noise(.18), 600, 2800) * bump(.18, .3)), .44, .35))
    sfx("charge_warn", end(verb(sat(y, 1.6), .35, .14, 4000), .85, .2))

# ---------- music ----------
def reed(m, d):  # accordion: detuned reeds with bellows tremolo
    t = T(d)
    y = sum(saw(hz(m) * k, d, ph) for k, ph in ((.996, .1), (1.004, .5))) + .5 * saw(hz(m) * 2.002, d, .8)
    return filt(y, 250, 3200) * np.minimum(1, t / .025) * np.clip((d - t) / .05, 0, 1) * (1 + .15 * np.sin(TAU * 6 * t)) * .4

def pizz(m, d=.45):
    return ping(hz(m), d, .11, (1, 2, 3, 4), (1, .45, .2, .08))

def make_old():  # A minor waltz, 64 bars of 3/4
    s = Song(168, 64); b = s.beat; kicks = []
    s.n = N(64 * 3 * b); s.drums, s.low, s.keys, s.top = (np.zeros((2, s.n)) for _ in range(4))
    at = lambda bar, beat: (bar * 3 + beat) * b
    prog = ["Am9", "Am9", "Dm9", "E7", "Am9", "Fmaj7", "E7", "Am9"]; bprog = ["Fmaj7", "G6", "Cmaj7", "Am9", "Dm9", "Am9", "E7", "E7"]
    mel = [[(0, 76, 2), (2, 72, 1)], [(0, 71, .5), (.5, 72, .5), (1, 69, 2)], [(0, 77, 2), (2, 74, 1)], [(0, 76, .5), (.5, 74, .5), (1, 71, 2)],
           [(0, 72, 1), (1, 76, 1), (2, 81, 1)], [(0, 81, 2), (2, 77, 1)], [(0, 80, 1), (1, 76, 1), (2, 71, 1)], [(0, 69, 2.6)]]
    for bar in range(64):
        sec = (bar // 8)  # 0 intro, 1-2 tune, 3-4 pizzicato, 5-6 tune, 7 turnaround
        root, chord = CH[(bprog if sec in (3, 4) else prog)[bar % 8]]
        low = root + 12 if root < 33 else root
        # oom-pah-pah
        put(s.low, s.c(("b", low + 7 * (bar % 2)), lambda: bass(low + 7 * (bar % 2), b * .9, 500)), at(bar, 0), .45)
        for beat in (1, 2):
            for i, m in enumerate(chord[:3]):
                put(s.keys, s.c(("p", m), lambda: pizz(m)), at(bar, beat) + i * .006, .09, -.4 + i * .3)
        # driving beat
        put(s.drums, s.c("k", kick), at(bar, 0), .65); kicks.append(at(bar, 0))
        if sec:
            put(s.drums, s.c("k2", lambda: kick(90, .1)), at(bar, 1.5), .3)
            for beat in (1, 2):
                put(s.drums, s.c("s", snare), at(bar, beat) + .008, .2 if beat == 1 else .26)
            for e in range(6):
                put(s.drums, hat(.016), at(bar, e / 2), .05 if e % 2 else .09, .3)
        if bar % 8 == 7:
            for i in range(4): put(s.drums, s.c("s", snare), at(bar, 2 + i * .25), .1 + i * .05)
        # clock
        for beat in range(3):
            tick = beat % 2 == 0
            put(s.drums, s.c(("t", tick), lambda: ping(2600 if tick else 1900, .05, .012, (1, 2.3), (1, .5))), at(bar, beat), .12, -.55)
        if sec in (1, 2, 5, 6):
            for beat, m, ln in mel[bar % 8]:
                put(s.top, s.c(("a", m, ln), lambda: reed(m, ln * b * .95)), at(bar, beat), .2, .15)
        if sec in (3, 4):
            for e, i in enumerate((0, 1, 2, 3, 2, 1)):
                m = chord[i] + 12
                put(s.top, s.c(("p2", m), lambda: pizz(m)), at(bar, e / 2), .14, -.3 + e * .12)
            put(s.keys, s.c(("h", chord[2]), lambda: reed(chord[2], 3 * b)), at(bar, 0), .07, .3)
        if sec == 7:
            put(s.keys, s.c(("h", tuple(chord)), lambda: sum(reed(m, 3 * b * .97) for m in chord) / 3), at(bar, 0), .2)
        if sec in (2, 6) and bar % 4 == 0:
            put(s.top, bell(chord[1] + 24, 1.2, .4), at(bar, 0), .07, -.4)
    mixb = s.duck(s.keys, kicks, .25) + s.duck(s.low, kicks, .25) + s.top
    out = s.drums + loop_verb(mixb, 1.5, .25) + loop_verb(s.drums, .5, .08) - s.drums + cnoise(s.n, 2000, 8000) * .001
    master("music_old", sat(out * .8, 1.3), -19.7)

def make_cyber():  # A minor synthwave, 40 bars
    s = Song(118, 40); b = s.beat; kicks = []
    prog = ["Am9", "Fmaj7", "Cmaj7", "G6"]; bprog = ["Dm9", "Fmaj7", "Am9", "E7"]
    hook = [[(0, 81, 1.5), (1.5, 79, .5), (2, 76, 2)], [(0, 77, 1), (1, 76, .5), (1.5, 72, 2.5)],
            [(0, 79, 1.5), (1.5, 76, .5), (2, 72, 2)], [(0, 74, 1), (1, 76, 1), (2, 79, 2)]]
    for bar in range(40):
        sec = "intro" if bar < 4 else "a" if bar < 12 else "b" if bar < 20 else "a2" if bar < 28 else "c" if bar < 32 else "a"
        root, chord = CH[(bprog if sec == "b" else prog)[bar % 4]]
        low = root + 12 if root < 33 else root
        for k in (0, 1, 2, 3):
            if sec != "c" or k == 0:
                put(s.drums, s.c("k", lambda: kick(105, .15)), s.at(bar, k), .75); kicks.append(s.at(bar, k))
        if bar >= 2:
            for k in (1, 3):
                put(s.drums, s.c("s", lambda: verb(snare(), .25, .5)), s.at(bar, k), .4)
        for e in range(8):
            put(s.drums, hat(.05 if e % 2 else .012), s.at(bar, e / 2), .11 if e % 2 else .06, .25)
        if bar % 8 == 7:
            for i, f in enumerate([200, 160, 130, 100]):
                put(s.drums, thump(f * 1.4, f * .7, .3, .1), s.at(bar, 3 + i * .25), .35, -.5 + i * .33)
        for e in range(8):  # driving octave bass
            m = low + (12 if e % 2 else 0)
            put(s.low, s.c(("b", m), lambda: bass(m, .48 * b, 1500)), s.at(bar, e / 2), .4)
        put(s.keys, s.c(("pad", tuple(chord)), lambda: pad(chord, 4 * b + .2, 1800, .15)), s.at(bar, 0), .5)
        if sec != "intro" or bar >= 2:
            arp = [chord[0], chord[2], chord[1], chord[3]]
            for e in range(16):
                m = arp[e % 4] + (12 if e % 8 >= 4 else 0)
                put(s.top, s.c(("a", m), lambda: lead(m, .2 * b, 2400)), s.at(bar, e / 4), .045 if sec != "c" else .07, .5 * np.sin(e * .8))
        if sec in ("a", "a2"):
            for beat, m, ln in hook[bar % 4]:
                put(s.top, s.c(("h", m, ln), lambda: lead(m, ln * b * .95, 3000)), s.at(bar, beat), .11)
        if sec in ("b", "c"):
            put(s.top, bell(chord[3] + 12, 1.4, .5), s.at(bar, 0), .08, .4)
            put(s.top, bell(chord[1] + 12, 1.0, .35), s.at(bar, 2.5), .07, -.4)
    echo = sum(np.roll(s.top, N(b * .75 * k), axis=1) * .38 ** k for k in (1, 2, 3))
    mixb = s.duck(s.keys, kicks, .6) + s.duck(s.low, kicks, .5) + s.duck(s.top + echo[::-1], kicks, .2)
    out = s.drums + loop_verb(mixb, 1.6, .22) + loop_verb(s.drums, .4, .06) - s.drums
    master("music_cyber", sat(out * .8, 1.35), -19.7)

# ---------- the park and the Moon: air, laughs, radio, steps in a suit ----------
def make_air():
    # clowns: "ha-ha" of short breaths, each lower or higher than the last one
    laughs = [([330, 350, 320, 290, 250], .15, "a", 1.15), ([190, 185, 175, 160], .21, "o", .95), ([420, 470, 520, 560, 600, 540], .115, "e", 1.25), ([240, 300, 230, 280, 210], .17, "uh", 1.05)]
    for i, (fs, step, v, size) in enumerate(laughs, 1):
        parts = []
        for k, f in enumerate(fs):
            du = step * .78; y = voice(du, [f * 1.12, f, f * .82], vow(v, "a", size), .35, .02, .25, 1.6) * bump(du, .3, 1.6)
            parts += [(y, k * step, 1 - .09 * k), (norm(nburst(.05, 900, 4500, .02)), k * step - .02 if k else 0, .1)]
        sfx(f"clown_laugh_{i}", verb(mix(*parts), .3, .16, 3500))

    # someone on the radio: a click, a voice without words through a small speaker, hiss, a click
    def radio_voice(d, fs):
        y = sat(filt(voice(d, fs, vow("o", "e"), .2, .05, .2, 2) * (.55 + .45 * np.sin(TAU * 5.3 * T(d)) ** 2), 500, 2400), 4)
        return y * np.where(filt(rng.standard_normal(N(d)), None, 14) > -.02, 1, .25)
    for i, (d, fs) in enumerate([(.8, [120, 135, 110, 95]), (.55, [150, 140, 170]), (1.0, [105, 125, 100, 118, 90])], 1):
        hiss = filt(noise(d + .2), 900, 4200) * (.5 + .5 * (rng.random(N(d + .2)) < .02)); squelch = nburst(.07, 1200, 5000, .025)
        sfx(f"radio_{i}", mix((norm(squelch), 0, .6), (norm(radio_voice(d, fs)), .06, .8), (norm(hiss), .03, .16), (norm(squelch[::-1]), d + .08, .5)))

    for i, (a, b) in enumerate([(92, 44), (84, 40), (98, 47), (88, 42)], 1):  # no air: only what the boot tells the suit
        sfx(f"moonstep_{i}", mix((thump(a, b, .2, .05), 0, 1), (norm(filt(noise(.12), 90, 420) * dec(.12, .035, .006)), .004, .45)))

    d = 32.0; n = N(d); t = np.arange(n) / SR; cyc = lambda k, ph=0.0: np.sin(TAU * k * t / d + ph)
    # park: wind in canvas, rides that creak, a broken carousel that drops notes, far laughs
    buf = np.zeros((2, n)); ev = np.zeros((2, n))
    for c in (0, 1):
        buf[c] = cnoise(n, 40, 160) * (1 + .3 * cyc(3, c)) * .05 + cnoise(n, 260, 800) * (.5 + .5 * cyc(5, c * 1.4)) * .03 + cnoise(n, 900, 2200) * (.35 + .35 * cyc(7, 2 + c)) ** 2 * .03
    def creak(du, f0, f1):  # stick and slip: a train of small knocks through a metal body
        f = f0 + (f1 - f0) * bump(du, .5, 1); y = (np.diff(np.cumsum(f) / SR % 1, prepend=0) < -.5).astype(float)
        return norm(sum(svf(y, np.full(len(y), m), 14) for m in (410, 930, 1480)) * bump(du, .45, .8))
    for s, du, a, b, pan, g in [(1.0, 1.7, 24, 62, -.6, .05), (8.6, 1.2, 40, 75, .5, .04), (13.9, 2.1, 18, 48, -.3, .055), (21.2, 1.4, 30, 70, .7, .045), (27.4, 1.8, 22, 55, -.7, .05)]:
        put(ev, filt(creak(du, a, b), 200, 2600), s, g, pan)
    for s, m, bend in [(4.2, 79, .985), (4.75, 76, 1.01), (5.6, 72, .97), (16.4, 81, .98), (16.8, 77, 1.012), (17.9, 74, .96), (18.0, 73, .97), (25.1, 76, .975)]:  # chimes: single notes, out of tune, not a song
        du = 1.6; f = hz(m) * np.linspace(1, bend, N(du)); put(ev, filt((osc(f) + .4 * osc(f * 2.76) + .2 * osc(f * 5.4)) * dec(du, .45, .003), 400, 3500), s, .032, .35)
    for s, k, pan, g in [(10.9, 1, -.8, .03), (23.3, 3, .6, .024), (30.2, 2, -.4, .03)]:
        put(ev, filt(synth.read(f"clown_laugh_{k}")[0], 250, 1700), s, g / .25, pan)
    master("ambience_park", buf + loop_verb(ev, 2.6, 1.0, 2200), -29, -4)

    # Moon: silence that hums, the pump of the suit, radio crackle, a far beacon
    buf = np.zeros((2, n)); ev = np.zeros((2, n))
    for c in (0, 1):
        hum = sum(np.sin(TAU * round(f * d) / d * t + c * .8) * a for f, a in [(55, 1), (82.5, .5), (110.25, .35), (164, .12)]) * (1 + .3 * cyc(3, c) + .15 * cyc(7))
        buf[c] = hum * .03 + cnoise(n, 25, 110) * .05 * (1 + .4 * cyc(2, 1 + c)) + cnoise(n, 1800, 5200) * .0016 * (1 + .6 * cyc(5, c))
    for k in range(8):  # breathing apparatus, in and out
        put(ev, filt(whoosh(1.5, 260, 620, 420, .8, .5, 1.6), 150, 900), k * 4, .045, 0); put(ev, filt(whoosh(1.7, 420, 300, 200, .8, .4, 1.6), 100, 650), k * 4 + 1.9, .04, 0)
    crack = np.where(rng.random(n) < .00045, rng.uniform(-1, 1, n), 0) * (np.clip(cyc(6, 1) + cyc(11), 0, None))
    for c, g in ((0, .3), (1, .22)): buf[c] += filt(crack, 1100, 4800, circular=True) * g
    for s, k, pan in [(6.3, 1, -.6), (19.6, 3, .5), (28.1, 2, -.2)]:
        put(ev, filt(synth.read(f"radio_{k}")[0], 500, 2600), s, .1, pan)
    for s in (2.6, 13.3, 24.0): put(ev, sine(880, .12) * bump(.12, .5, 1), s, .009, .7)
    master("ambience_moon", buf + loop_verb(ev, .5, .25, 1800), -30, -4)

# ---------- Raven's rifle: a dry crack, a short punch below it, no long tail, because it rings five times a second ----------
def make_gun():
    for i, (f, body) in enumerate([(1500, 150), (1700, 165), (1400, 140), (1600, 158)], 1):
        crack = norm(svf(noise(.09), sweep(f * 2.4, f * .5, .09), 1.1)) * dec(.09, .013, .0004)
        punch = osc(sweep(body, 48, .13)) * dec(.13, .032, .0008); bark = norm(filt(noise(.12), 260, 1500)) * dec(.12, .024, .0006)
        bolt = mix((ping(2350 + 90 * i, .05, .012, (1, 1.51), (1, .5)), 0, .5), (norm(nburst(.012, 3000, 8000, .003)), 0, .5))
        air = norm(filt(noise(.24), 300, 2200)) * dec(.24, .06, .004)
        sfx(f"shot_{i}", end(sat(mix((crack, 0, .8), (punch, 0, 1), (bark, 0, .9), (air, .012, .16), (bolt, .055, .09)), 1.7), .22, .08))

# ---------- the tram of the depot ----------
def make_tram():
    def gong(d=1.1, tau=.32):  # a foot gong under the driver's cabin: brass, a little out of tune, a hard knock first
        return mix((ping(hz(81.3), d, tau, (1, 2.41, 3.86, 5.2, 7.1), (1, .62, .4, .22, .12)), 0, .8), (ping(hz(81.55), d, tau * .8, (1, 2.4), (1, .5)), 0, .35), (norm(nburst(.03, 1800, 7000, .005)), 0, .35))
    hum = filt(saw(55, 1.7) + saw(55.7, 1.7), 40, 420) * bump(1.7, .5, 1.4)
    y = mix((gong(), 0, 1), (gong(), .17, .9), (gong(1.2, .4), .52, 1), (norm(hum), 0, .22))
    sfx("tram_bell", end(verb(y, 1.1, .3, 5000), 2.1, .5))

    d, top = 2.5, 1.1; t = T(d); near = np.exp(-np.abs(t - top) * np.where(t < top, 2.6, 2.1)); dop = np.where(t < top, 1.06, .93); dop = np.convolve(np.pad(dop, N(.09), "edge"), np.ones(N(.18)) / N(.18), "same")[N(.09):N(.09) + N(d)]
    rumble = norm(filt(noise(d), 32, 190)) * near * (1 + .35 * np.sin(TAU * 8.5 * t)); body = norm(filt(noise(d), 200, 1500)) * near ** 1.7
    motor = norm(filt(osc(np.full(N(d), 118.) * dop) + .6 * osc(np.full(N(d), 236.) * dop) + .4 * osc(np.full(N(d), 354.) * dop), 80, 1200)) * near
    squeal = norm(svf(noise(d), 2350 * dop, 26) + .6 * svf(noise(d), 3320 * dop, 30)) * near ** 3 * (.6 + .4 * np.sin(TAU * 13 * t))
    parts = [(rumble, 0, 1), (body, 0, .33), (motor, 0, .3), (squeal, 0, .2)]
    for k in range(16):  # wheels over the joints of the rails: two and two
        at = .1 + (k // 2) * .27 + (k % 2) * .075
        if at < d - .2: parts.append((mix((thump(150, 70, .12, .03), 0, 1), (ping(900, .1, .02, (1, 1.7, 2.9), (1, .6, .4)), 0, .4)), at, .75 * float(np.exp(-abs(at - top) * 2.2))))
    sfx("tram_pass", end(sat(mix(*parts)[:N(d)] * .8, 1.4), d, .5))

# ---------- the winter square ----------
def make_winter():
    # a lantern catches fire: the click of the lighter, gas that lights with a soft thump, a warm glass chord over it
    whoosh = norm(filt(noise(1.0), 120, 1500)) * bump(1.0, .16, 1.5); body = thump(120, 52, .4, .11)
    glass = mix(*[(ping(hz(m), 1.5, .5, (1, 2.01, 3.9), (1, .22, .06)), .1 + k * .055, .5 - .06 * k) for k, m in enumerate((67, 71, 74, 79))])
    click = norm(nburst(.03, 2500, 7000, .004))
    sfx("lantern_on", end(verb(mix((click, 0, .22), (whoosh, .03, .8), (body, .05, .75), (glass, .06, .5)), .9, .22, 6000), 1.7, .5))
    # it goes out: a puff of cold breath, the hiss of a wet wick, glass that cools down
    puff = norm(filt(noise(.45), 180, 1100)) * bump(.45, .2, 1.4); hiss = norm(svf(noise(.8), sweep(5200, 1900, .8), 1.6)) * dec(.8, .2, .03)
    cool = mix(*[(ping(hz(m), .7, .2, (1, 2.76), (1, .3)), .16 + k * .09, .3) for k, m in enumerate((74, 70, 65))])
    sfx("lantern_out", end(verb(mix((puff, 0, .9), (hiss, .06, .3), (cool, 0, .5)), .6, .18, 4500), 1.2, .4))
    # frost creeps over glass: a dry crackle that gets denser, with a thin high ring
    parts = []; at = 0.0
    while at < .95:
        parts.append((norm(nburst(.02, 2200 + 2500 * rng.random(), 8500, .003)), at, .2 + .5 * rng.random())); parts.append((ping(2600 + 2600 * rng.random(), .09, .018, (1, 1.61), (1, .4)), at, .12 + .2 * rng.random())); at += .02 + .11 * rng.random() * (1.1 - at)
    sfx("freeze", end(filt(mix(*parts), 500, 7000), 1.15, .3))
    # feet in dry snow: many small grains pressed together, no heel
    for i in range(1, 5):
        d = .17 + .012 * i; g = np.repeat(rng.random(int(d * 420) + 1) ** 2, int(SR / 420) + 1)[:N(d)]
        crunch = norm(filt(noise(d) * g, 700, 4200)) * bump(d, .32, 1.1); press = norm(filt(noise(d), 90, 480)) * bump(d, .25, 1.4)
        sfx(f"snowstep_{i}", mix((crunch, 0, .7), (press, 0, .55), (thump(105, 62, .1, .03), .005, .3)))

    d = 32.0; n = N(d); t = np.arange(n) / SR; cyc = lambda k, ph=0.0: np.sin(TAU * k * t / d + ph)
    # the square: wind that sings in the wires, dry snow blown over the ground, a few far bells of a sledge, wood that cracks in the frost
    buf = np.zeros((2, n)); ev = np.zeros((2, n))
    for c in (0, 1):
        buf[c] = cnoise(n, 45, 210) * (1 + .35 * cyc(3, c * .7)) * .055 + cnoise(n, 380, 900) * (.5 + .5 * cyc(4, 1 + c * .9)) ** 2 * .035 + cnoise(n, 1500, 3600) * (.4 + .4 * cyc(7, c * 2.1)) ** 2 * .018
        buf[c] += cnoise(n, 610, 650) * (.5 + .5 * cyc(5, 2 + c * .5)) ** 3 * .03
    for s, k, pan, g in [(5.2, 7, -.7, .016), (17.6, 9, .65, .018), (26.8, 6, -.2, .012)]:  # sleigh bells: uneven shakes, not a song
        for j in range(k):
            for f in (3150, 3720, 4480): put(ev, ping(f * (1 + .02 * rng.random()), .28, .06, (1, 1.52), (1, .35)), s + j * .29 + .03 * rng.random(), g * (.5 + .5 * np.sin(np.pi * (j + .5) / k)) * (.5 + .5 * rng.random()), pan)
    for s, pan in [(2.4, .5), (11.7, -.5), (21.9, .3), (29.5, -.8)]:
        put(ev, mix((norm(nburst(.05, 500, 2600, .008)), 0, .8), (thump(210, 120, .12, .025), 0, .6)), s, .035, pan)
    master("ambience_winter", buf + loop_verb(ev, 1.8, .7, 3500), -29, -4)

# ---------- check ----------
def check():
    ref = os.path.join(here, "../ref")
    sib = dict(coin="xp_1", buy="forge", shop_in="quest_start", shop_out="quest_start", fire="dash_1", fire_burst="explosion_1",
        pull="wave_1", shadow="dash_1", time_slow="rare_card", shield_on="heal", shield_off="rare_card", phoenix="level_up",
        sky="explosion_1", eclipse="boss_slam", siren="boss_warn", disco="zap", airmail="wave_1", turbo="scooter",
        thermos="heal", door_open="quest_done", travel="wave_1", robot_death="zombie_death_1", robot_talk="zombie_groan_1",
        music_old="music_run", jump="dash_1", jump_double="dash_1", land="step_1", land_heavy="boss_slam", gust="dash_1", tornado="wave_1", hurricane="sky", tram_bell="boss_warn", tram_pass="wave_1", lantern_on="shield_on", lantern_out="shield_off", freeze="zap", snowstep="step_1", ambience_winter="ambience_night",
        guard_hit="hit_1", guard_break="shield_off", charge_warn="boss_warn", music_cyber="music_run",
        clown_laugh="zombie_groan_1", radio="robot_talk_1", moonstep="step_1", shot="hit_1", ambience_park="ambience_night", ambience_moon="ambience_night")
    r_ref = os.path.join(os.path.expanduser("~/Desktop/1mil dollar game/Assets/Resources/Audio"))
    bad = []
    print(f"{'name':15}{'sec':>7}{'peak':>6}{'tp':>6}{'lufs':>7}{'rms':>7}{'dc':>8}{'first':>6}{'last':>6}{'seam':>6}  sibling lufs/peak/rms")
    names = sorted(f[:-4] for f in os.listdir(synth.OUT) if f.endswith(".wav"))
    for n in names:
        r = measure(os.path.join(synth.OUT, n + ".wav"))
        k = n if n.startswith("music") else re.sub(r"_\d+$", "", n)
        q = measure(os.path.join(r_ref, sib[k] + ".wav"))
        print(f"{n:15}{r['dur']:7.2f}{r['peak']:6.1f}{r['tp']:6.1f}{r['lufs']:7.1f}{r['peak'] - r['crest']:7.1f}{r['dc']:8.4f}"
              f"{r['first']:6.3f}{r['last']:6.3f}{r['seam']:6.2f}  {sib[k]} {q['lufs']:.1f}/{q['peak']:.1f}/{q['peak'] - q['crest']:.1f}")
        if r["tp"] > -1 or r["clip"] or r["dc"] > .002 or r["seam"] > 1 or (not n.startswith(("music", "ambience")) and max(r["first"], r["last"]) > .01):
            bad.append(n)
        synth.spectrogram(n, os.path.join(here, "spec"))
    print(len(names), "files, failing", bad or "none")

import re
{"sfx": make, "wind": make_wind, "old": make_old, "cyber": make_cyber, "air": make_air, "gun": make_gun, "tram": make_tram, "winter": make_winter, "check": check}[sys.argv[-1]]()
print("done", sys.argv[-1])
