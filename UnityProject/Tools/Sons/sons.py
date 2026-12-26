"""Sons do Dig & Wonder: duas ou três opções para cada um dos 12 momentos. Gravações CC0 (FSD50K) + peso sintetizado."""
import sys
sys.path.insert(0, sys.argv[1]); out = sys.argv[2]
from sfxkit import *
D, E = 'fsd50k-dev', 'fsd50k-eval'
V = {'pitch_cents': 45, 'gain_db': 1.0}
def lt(*a): return [take(f, o, gain=g) for f, o, g in a]
S = []
# Alto-falante de celular quase não toca abaixo de 150 Hz: menos subgrave e mais harmônicos nas pancadas.
PESADOS = {'tiro_b':-4,'tiro_c':-5,'impacto_a':-6,'impacto_b':-6,'critico_a':-6,'critico_b':-6,'especial_a':-5,'especial_b':-6,
           'derrotado_a':-5,'derrotado_b':-3,'chefe_a':-7,'chefe_b':-7,'dano_a':-6,'dano_b':-8,'bau_b':-5}
def s(i, cat, nota, layers, **k):
    if i in PESADOS:
        for l in layers:
            if l['source'].get('wave') == 'sine' or l['source'].get('color') == 'brown':
                l['gain_db'] = l.get('gain_db', 0) + PESADOS[i]
        k['chain'] = {**k.get('chain', {}), 'eq': {'low_shelf': {'hz': 130, 'gain_db': -4}}, 'saturation': {'drive': .4, 'mix': .5}}
    k.setdefault('vary', V); S.append(sound(i, cat, nota, layers, **k))

s('tiro_a', 'impact', 'Martelo pneumático, uma batida', [
    rec(D, lt(('386306',.072,0),('386306',.111,0),('386306',.159,1),('386306',.211,1)), 0, .10, filt=lp(6500), env=decay(.10,.001)),
    thump(0,170,65,.09,gain=-5)], variants=4, trim_db=-7)
s('tiro_b', 'impact', 'Chave de impacto, rajada curta', [
    rec(D, lt(('386321',.12,0),('386321',.24,0),('386321',.36,0),('386321',.46,0)), 0, .13, cents=-200, filt=lp(6000), env=decay(.13,.002)),
    thump(0,140,60,.10,gain=-6)], variants=4, trim_db=-7)
s('tiro_c', 'impact', 'Disparo seco e grave', [
    rec(D, '164646', 0, .24, offset=.079, cents=-250, filt=lp(5000), env=decay(.24,.001)),
    thump(0,160,55,.14,gain=-5)], variants=4, trim_db=-6)

s('impacto_a', 'impact', 'Pedra e casca quebrando', [
    rec(D, lt(('336619',.028,0),('336619',.265,1)), 0, .16, cents=-500, gain=2, env=decay(.16,.001)),
    thump(0,150,58,.12,gain=-3), crack(0,gain=-10)], variants=4, trim_db=-6)
s('impacto_b', 'impact', 'Metal batendo em metal, curto', [
    rec(E, lt(('244985',.017,0),('244985',.351,3),('244985',.682,1),('244985',1.008,3)), 0, .18, cents=-300, filt=lp(7000), env=decay(.18,.001)),
    thump(0,140,60,.11,gain=-5)], variants=4, trim_db=-6)

s('critico_a', 'impact', 'Martelo na bigorna com estilhaços', [
    rec(D, '386111', 0, .55, offset=.0, cents=-250, env=decay(.55,.001)),
    rec(E, '422633', .02, .34, offset=.281, cents=-300, gain=-9), thump(0,150,45,.24,gain=-1)],
    chain={'room': {'size':.8,'decay':.5,'mix':.10}}, variants=3, trim_db=-1)
s('critico_b', 'impact', 'Marretada enorme e pedra', [
    rec(D, '146257', 0, .7, offset=.003, cents=-350, env=decay(.7,.001)),
    rec(D, '336619', .03, .35, offset=.265, cents=-900, gain=-3), thump(.03,130,40,.30,gain=-1)],
    chain={'room': {'size':.8,'decay':.5,'mix':.10}}, variants=3, trim_db=-1)

s('especial_a', 'impact', 'A broca acelera e explode', [
    rec(D, '386280', 0, .75, offset=.083, gain=-3, env=[[0,0,'cos'],[.05,.6],[.55,1,'cos'],[.75,0]]),
    rec(D, '251759', .50, 1.3, offset=.095, env=decay(1.3,.001), gain=1), thump(.5,120,36,.45,gain=0), rumble(.5,140,.9,gain=-6)],
    chain={'room': {'size':1.3,'decay':.9,'mix':.12}}, variants=3, peak_at=.5)
s('especial_b', 'impact', 'Broca pesada e rajada de explosões', [
    rec(D, '386279', 0, .7, offset=3.05, cents=-300, gain=-3, env=[[0,0,'cos'],[.04,.7],[.5,1,'cos'],[.7,0]]),
    *[rec(D, '94185', t, .6, offset=0, cents=c, gain=g, env=decay(.6,.002)) for t,c,g in ((.40,300,-5),(.52,0,-3),(.66,-400,0))],
    thump(.66,130,38,.4,gain=0)], chain={'room': {'size':1.2,'decay':.8,'mix':.12}}, variants=3)

s('derrotado_a', 'impact', 'Esmagado: estalo curto e grave', [
    rec(E, lt(('232955',.774,0),('232955',1.222,0)), 0, .34, cents=-250, env=decay(.34,.001)),
    thump(0,170,50,.2,gain=-2)], variants=4, trim_db=-4)
s('derrotado_b', 'impact', 'Pequena explosão com metal', [
    rec(D, '94185', 0, .5, offset=0, cents=250, env=decay(.5,.001)),
    rec(D, lt(('164579',.197,0),('164573',.196,0)), 0, .3, cents=-300, gain=-8, env=decay(.3,.001)), thump(0,150,50,.18,gain=-3)], variants=4, trim_db=-4)

s('chefe_a', 'impact', 'Explosão longa com correntes caindo', [
    rec(D, '251759', 0, 1.6, offset=.095), rec(D, '264031', .05, 3.0, offset=0, gain=-1, env=clip(3.0,.004,2.0)),
    rec(D, '104003', .35, 1.2, offset=.25, gain=-7, cents=-300), thump(0,110,32,.7,gain=1), rumble(0,120,2.2,gain=-4)],
    chain={'room': {'size':1.8,'decay':1.4,'mix':.14}}, variants=2, trim_db=2)
s('chefe_b', 'impact', 'Máquina desabando em três golpes', [
    *[rec(D, '340495', t, .5, offset=o, cents=c, gain=g, env=decay(.5,.002)) for t,o,c,g in ((0,.163,-600,-4),(.28,.79,-800,-3),(.60,1.453,-1000,-1))],
    *[rec(D, '94185', t, .7, cents=c, gain=g, env=decay(.7,.002)) for t,c,g in ((0,200,-5),(.28,-100,-4))],
    rec(D, '251759', .60, 1.9, offset=.095, gain=2), thump(.6,110,32,.7,gain=1), rumble(.6,120,2.0,gain=-4)],
    chain={'room': {'size':1.8,'decay':1.4,'mix':.14}}, variants=2, trim_db=2)

s('dano_a', 'impact', 'Pancada na lataria', [
    rec(D, '209772', 0, .55, offset=.255, env=decay(.55,.001), filt=lp(4500)), thump(0,120,45,.2,gain=-3)], variants=3, trim_db=-3)
s('dano_b', 'impact', 'Chapa de aço amassando', [
    rec(D, lt(('340495',.163,1),('340495',.79,0),('340495',1.453,0)), 0, .32, cents=-250, env=decay(.32,.001), filt=lp(6500)),
    thump(0,130,50,.16,gain=-4)], variants=3, trim_db=-3)

M = lt(('349280',.111,0),('349281',.143,0),('349274',.069,0),('349275',.205,0))
s('moeda_a', 'foley', 'Moeda de verdade', [rec(D, M, 0, .30, cents=-900, env=decay(.30,.001), filt=lp(7000))], variants=4, trim_db=-9)
s('moeda_b', 'foley', 'Moeda com brilho de jogo', [rec(D, M, 0, .2, cents=-700, env=decay(.2,.001), filt=lp(8000)),
    modal(0,.35,1568,95,modes=3,hardness=.6,gain=-9), modal(.06,.4,2093,95,modes=3,hardness=.6,gain=-8)], variants=4, vary={'pitch_cents':20,'gain_db':1}, trim_db=-9)

s('melhoria_a', 'foley', 'Catraca, encaixe e brilho', [
    rec(D, '386204', 0, .15, gain=-2), rec(D, '386114', .16, .3, offset=.07, gain=-1, env=decay(.3,.001)), thump(.16,140,60,.12,gain=-6),
    modal(.18,.5,1047,110,modes=3,hardness=.5,gain=-10), modal(.26,.6,1568,110,modes=3,hardness=.5,gain=-10)], variants=3, vary={'pitch_cents':15}, trim_db=-5, crackle=True)
s('melhoria_b', 'foley', 'Aperto mecânico e moedas', [
    rec(E, '193058', 0, .22, offset=.08, gain=0), rec(D, '364775', .20, .15, offset=.63, gain=-2, cents=-400), thump(.20,140,58,.12,gain=-4),
    rec(D, '378270', .22, .5, offset=.698, gain=-5, env=decay(.5,.001))], variants=3, vary={'pitch_cents':15}, trim_db=-5, crackle=True)

s('botao_a', 'ui', 'Clique de interruptor', [rec(D, '242866', 0, .06, offset=.131, env=decay(.06,.0005))], variants=2, vary={'pitch_cents':20}, trim_db=-10)
s('botao_b', 'ui', 'Tecla mecânica pesada', [rec(E, '433597', 0, .08, offset=.0, cents=-200, env=decay(.08,.0005)), thump(.004,220,110,.04,gain=-12)], variants=2, vary={'pitch_cents':20}, trim_db=-10)
s('botao_c', 'ui', 'Toque leve', [rec(D, '414763', 0, .05, offset=.155, env=decay(.05,.0005))], variants=2, vary={'pitch_cents':20}, trim_db=-11)

s('bau_a', 'foley', 'Trinco, tampa e moedas', [
    rec(E, '433586', 0, .5, offset=.61), thump(.0,130,55,.14,gain=-6), rec(D, '378270', .42, .7, offset=.50, gain=-1, env=decay(.7,.002)),
    *[modal(.5+.09*i,.8,h,120,modes=3,hardness=.5,gain=-11) for i,h in enumerate((1047,1319,1568,2093))]], variants=2, vary={'pitch_cents':10}, trim_db=-3)
s('bau_b', 'foley', 'Tampa pesada e sino', [
    rec(D, '319635', 0, .75, offset=.09, cents=-300), thump(.2,120,48,.2,gain=-4), rec(D, '349280', .6, .2, offset=.111, gain=-5),
    rec(E, '333629', .62, 1.0, offset=.034, gain=-1, env=decay(1.0,.001))], variants=2, vary={'pitch_cents':10}, trim_db=-3)

s('motor_a', 'ambience', 'Motor em marcha lenta', looped(D, '431478', 3.0, .4, (4.3, 6.7), cents=-300, filt=lp(1800)), use='loop', loop={'seconds':3.0}, variants=1, vary={}, trim_db=-16)
s('motor_b', 'ambience', 'Broca girando, abafada', looped(D, '26344', 2.4, .3, (.15, .55), cents=-1200, filt=lp(1500)), use='loop', loop={'seconds':2.4}, variants=1, vary={}, trim_db=-16)
save(out, 'Dig and Wonder', S)
