# Sila – Nuuk

Platform 2D in pixel art ambientato a **Nuuk, Groenlandia**. Un vecchio pescatore arriva in barca con il suo cane e
trova una città grigia e sporca: bottiglie, lattine, sacchetti, reti da pesca, pneumatici e fusti abbandonati, muri
imbrattati, chiazze di olio, perdite di carburante, scarti di miniera. Camminando dal porto alla costa la ripulisce,
e più pulisce più tornano i colori, la luce e il bel tempo. Lungo la strada, cartelli con fatti reali sulla Groenlandia.
Progetto universitario realizzato con **Unity 6.3 LTS (6000.3.11f1)** e URP 2D.

## La storia

**Cutscene iniziale.** Schermo nero con il titolo, poi la barca di Malik e del suo cane Nanoq attraversa il fiordo
tra rifiuti e chiazze di olio alla deriva, mentre il narratore racconta chi è e perché torna a Nuuk. *Sila*, in
groenlandese, è il tempo, l'aria, il mondo, e anche il giudizio: quando la gente lo perde, il tempo si guasta.
`Invio` o `Spazio` saltano all'attracco.

**Finale.** Quando tutto è pulito i comandi si fermano, il cielo si apre, le ore corrono fino alla notte e sopra Nuuk
compare l'aurora mentre il narratore chiude la storia. Poi il cartello *Fine* con il riepilogo: `Invio` ricomincia dal
porto, `Esc` lascia passeggiare nella città pulita.

I testi sono in `Tools/ArtGenerator/build_assets.py` (`W.story`).

## Un solo mondo, tre luoghi

Non ci sono livelli separati né cambi di scena: si cammina sempre in avanti e si passa da un luogo all'altro.

| Luogo | Cosa si trova |
| --- | --- |
| 1 · Il porto | Il pescatore arriva in barca da fuori schermo e attracca al molo: container, casse, un serbatoio che perde |
| 2 · La città | Le strade di Nuuk tra le case colorate, un rogo di rifiuti, vecchi fusti arrugginiti |
| 3 · La costa | Fuori dall'abitato, tra scogli, essiccatoi e iceberg: reti fantasma, scarti di miniera |

Tra un luogo e l'altro si costeggia un promontorio roccioso: è lì dietro che gli sfondi lontani cambiano, senza stacchi.
Intanto l'ora continua a scorrere: il viaggio attraversa giorno, tramonto e notte.

All'inizio **tutto è grigio**: colori spenti, velo di smog, cielo coperto, pioggia o neve frequenti. È la **pulizia totale**
di tutti e tre i luoghi (la barra in alto a sinistra) a schiarire lo schermo: riporta saturazione e luce, scioglie lo smog
e lo sporco che galleggia nel fiordo, rende sempre più probabile il sereno. Gli abitanti invece reagiscono a quanto è
pulito il *loro* luogo. A mondo pulito il cielo si apre.

## Cosa si fa

| Azione | Come |
| --- | --- |
| Raccogliere i rifiuti | `E`: finiscono nel sacco, che ne tiene 5 |
| Buttarli nel cassonetto | `E` vicino a un cassonetto verde: solo allora contano come tolti di mezzo |
| Pulire muri, WC, chiazze di olio | tenere premuto `E` |
| Chiudere la valvola del serbatoio che perde | tenere premuto `E`: le gocce smettono |
| Spegnere il rogo di rifiuti con la neve | tenere premuto `E`: il fumo smette |
| Bonificare gli scarti di miniera | tenere premuto `E`: al loro posto torna la tundra |
| Tirare a riva le reti fantasma | premere `E` più volte |
| Portare via i fusti arrugginiti | spingerli camminandoci contro fino al cassone giallo |
| Leggere i cartelli blu | avvicinarsi: mostrano un fatto reale |
| Parlare con gli abitanti | avvicinarsi |

## Fatti reali

I cartelli lungo il percorso riportano fatti documentati sull'inquinamento e lo sfruttamento del territorio in Groenlandia:

| Fatto | Fonte |
| --- | --- |
| I rifiuti sulle spiagge della Groenlandia occidentale sono quasi tutti di origine locale | Wageningen University & Research, analisi del 2019 |
| Fuoriuscita di circa 7.000 litri di carburante per aerei al deposito vicino al porto di Nuuk (agosto 2025) | Sermitsiaq, via LEO Network |
| Ikateq: la base americana Bluie East Two abbandonata nel 1947 con migliaia di fusti di carburante, i «fiori americani» | National Geographic, ArcticToday |
| Stop alle nuove licenze per petrolio e gas e divieto di estrarre uranio (2021) | Governo della Groenlandia, Reuters |
| Maarmorilik: la miniera di piombo e zinco «Angelo Nero» (1973-1990) scaricò gli scarti nel fiordo | Aarhus University (DCE) |
| Kangaatsiaq: due sversamenti per circa 27.000 litri stimati (2025) | KNR, via LEO Network |
| Camp Century: gasolio, PCB e rifiuti radioattivi sotto il ghiaccio, che il disgelo potrebbe scoprire | Colgan et al., Geophysical Research Letters, 2016; NASA |

I testi dei cartelli si trovano in `Tools/ArtGenerator/build_assets.py` (funzione `sign_at`).

## Comandi

| Tasto | Azione |
| --- | --- |
| `A` / `D` (o frecce) | muoversi (e spingere i fusti) |
| `Spazio` | saltare (tenendo premuto si salta più in alto) |
| `Shift` | sprint |
| `E` | raccogliere, svuotare il sacco, tirare la rete |
| `E` (tenuto) | pulire, chiudere la valvola, spegnere il rogo, bonificare |
| `W` | guardare in alto da fermi |
| `Invio` / `Spazio` | saltare la cutscene |
| `Invio` / `Esc` | al cartello *Fine*: ricominciare / restare a passeggiare |
| `T` (tenuto) | far scorrere il tempo più in fretta |
| `M` | cambiare meteo (sereno, neve, pioggia) |

## Suoni e musica

Tutto l'audio è sintetizzato da `Tools/ArtGenerator/gen_audio.py` (file in `Assets/Audio`, sostituibili) ed è tenuto
volutamente basso e morbido.

- **Scrittura**: ogni lettera che compare nel racconto e nei fumetti degli abitanti fa un "tock" morbido e profondo,
  con un colpo più basso per la punteggiatura (`TypeSound`).
- **Azioni** (`Sfx`, `PlayerAudio`): passi sul legno di barca e molo e sulla neve, salto e atterraggio, raccolta,
  cassonetto, spazzola mentre si pulisce (più grave per valvola e pala), strattoni alla rete, fusto che rotola e cade
  nel cassone, campanelli a lavoro finito, a luogo finito e nel finale, tintinnio delle scintille.
- **Sottofondi** (`Ambience`): vento, pioggia che segue il meteo, mare al porto e sulla costa, motore della barca
  nella cutscene, crepitio del rogo quando ci si avvicina.
- **Musica** (`MusicDirector`): una frase calma in quattro strati sempre a tempo. All'inizio solo un bordone spoglio e
  ovattato; con la pulizia totale entrano gli accordi, poi l'arpeggio, infine la melodia, e il suono si apre.

I volumi si regolano sull'oggetto **Game** (`Sfx`, `TypeSound`, `Ambience`) e sul figlio **Music** (`MusicDirector`).

## Giorno, notte e meteo

L'ora avanza da sola (un giorno dura 4 minuti, regolabile): cambiano il cielo, la luce, i colori degli sfondi;
di notte si accendono lampioni e finestre e, col cielo sereno, compare l'aurora. Il meteo passa da solo tra
sereno, neve e pioggia, e tende al sereno man mano che il mondo viene pulito.

Pioggia e neve **si fermano su ciò che incontrano**: terreno, molo, casse, container, piattaforme, cassonetti, cabine,
fusti, il pescatore stesso e i tetti delle case. Le gocce fanno uno schizzo, i fiocchi restano posati un attimo e si sciolgono.
Cadono su due piani: quello davanti arriva fino alla strada, quello dietro batte sui tetti.

Tutto si regola dall'oggetto **Game** della scena (`DayNightCycle`, `WeatherSystem`, `WorldMood`, `WorldZones`, `CleanupManager`).

## Stile

Pixel art "hi-bit" (32 pixel per unità, palette estesa) con illuminazione dinamica 2D e normal map sugli sprite.

## Come aprirlo

1. Installa Unity Hub e l'editor **6000.3.11f1** (Unity 6.3 LTS).
2. In Unity Hub: *Add → Add project from disk* e scegli questa cartella.
3. Apri `Assets/Scenes/Nuuk.unity` e premi Play.

Se la scena non esiste ancora, viene creata da sola alla prima apertura del progetto.
Per ricrearla da zero: menu **Sila → Ricostruisci il mondo di Nuuk**.

## Struttura

| Cartella | Contenuto |
| --- | --- |
| `Assets/Art` | Sprite: `Player`, `Dog`, `Npc`, `Trash`, `Props`, `Tiles`, `Backgrounds`, `FX` (`*_n.png` = normal map, `*_emit.png` = parti luminose) |
| `Assets/Scripts` | Vedi sotto |
| `Assets/Editor` | `SceneBuilder` (monta la scena e imposta l'importazione pixel art) e `LevelData` (disposizione del mondo, generato) |
| `Assets/Scenes` | `Nuuk`: l'intero mondo in una scena |
| `Assets/Settings` | Impostazioni URP 2D |
| `Assets/Audio` | Suoni, sottofondi e i quattro strati della musica |
| `Tools/ArtGenerator` | Script Python (Pillow, NumPy, SciPy) che generano tutti gli sprite, `LevelData.cs` e l'audio |

### Script

| Script | A cosa serve |
| --- | --- |
| `PlayerController2D`, `PlayerAnimator2D` | movimento, salto, sprint e animazioni del pescatore |
| `PlayerInteractor` | azioni con `E`: sceglie l'oggetto più vicino, gestisce il sacco, mostra il suggerimento |
| `Interactable` | base comune di `TrashItem` (rifiuto), `TrashBin` (cassonetto), `Cleanable` (cose da pulire, chiudere, spegnere, bonificare, tirare) e `PushableWaste` (fusto da spingere) |
| `ScrapSkip`, `InfoSign` | cassone di raccolta dei fusti; cartello con un fatto reale |
| `WorldZones` | i tre luoghi: accende gli sfondi giusti, mostra il titolo quando si entra |
| `CleanupManager` | conta rifiuti e lavori, in totale e per luogo; interfaccia |
| `WorldMood` | da grigio a colorato: saturazione, esposizione, smog e tendenza del meteo seguono la pulizia totale |
| `DayNightCycle`, `WeatherSystem` | ciclo giorno/notte, meteo, particelle che urtano terreno, tetti e oggetti |
| `NpcWalker` | abitanti che passeggiano e parlano |
| `TypeSound`, `Sfx`, `PlayerAudio`, `Ambience`, `MusicDirector` | suono delle lettere, suoni delle azioni, passi, sottofondi, musica a strati |
| `Narrator` | ritmo con cui le frasi si scrivono lettera per lettera |
| `OpeningCutscene`, `EndingCutscene`, `Cinema` | cutscene iniziale (viaggio in barca), finale (notte e aurora), bande nere e testo del narratore |
| `DogCompanion` | il cane che segue le orme del padrone |
| `CameraFollow2D`, `ParallaxLayer`, `LightFlicker2D`, `BlobShadow`, `SparkleFx`, `ControlsHint`, `Hud` | camera, sfondi, luci, ombre, scintille, testi |

## Regolare il gioco

- **Movimento**: oggetto **Player** → `PlayerController2D` (velocità, altezza e durata del salto, "coyote time").
- **Sacco**: oggetto **Player** → `PlayerInteractor` → `capacity`.
- **Quanto è grigio l'inizio**: oggetto **Game** → `WorldMood` (saturazione, esposizione, smog).
- **Disposizione del mondo** (rifiuti, cassonetti, lavori, cartelli, abitanti, frasi): `Tools/ArtGenerator/build_assets.py`,
  poi rigenerare e ricostruire la scena dal menu **Sila**.

## Rigenerare gli sprite

```
cd Tools/ArtGenerator
pip install pillow numpy scipy
python build_assets.py ../..
python gen_audio.py ../.. all
```
