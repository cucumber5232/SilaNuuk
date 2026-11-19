# Sila – Nuuk

Platform 2D in pixel art ambientato a **Nuuk, Groenlandia**. Un vecchio pescatore e il suo cane percorrono la città
e la ripuliscono dai rifiuti: bottiglie, lattine, sacchetti, reti da pesca, pneumatici e fusti abbandonati.
Progetto universitario realizzato con **Unity 6.3 LTS (6000.3.11f1)** e URP 2D.

## Obiettivo

Raccogliere tutti i rifiuti del livello: basta passarci sopra. Il contatore in alto a sinistra mostra il progresso;
man mano che si pulisce sparisce anche lo sporco che galleggia nel fiordo.

## Comandi

| Tasto | Azione |
| --- | --- |
| `A` / `D` (o frecce) | muoversi |
| `Spazio` | saltare (tenendo premuto si salta più in alto) |
| `Shift` | sprint |
| `W` | guardare in alto da fermi |
| `T` (tenuto) | far scorrere il tempo più in fretta |
| `M` | cambiare meteo (sereno, neve, pioggia) |

## Giorno, notte e meteo

L'ora avanza da sola (un giorno dura 4 minuti, regolabile): cambiano il cielo, la luce, i colori degli sfondi;
di notte si accendono lampioni e finestre e, col cielo sereno, compare l'aurora. Il meteo passa da solo tra
sereno, neve e pioggia. Tutto si regola dall'oggetto **Game** nella scena (`DayNightCycle`, `WeatherSystem`).

## Stile

Pixel art "hi-bit" (32 pixel per unità, palette estesa) con illuminazione dinamica 2D e normal map sugli sprite.

## Come aprirlo

1. Installa Unity Hub e l'editor **6000.3.11f1** (Unity 6.3 LTS).
2. In Unity Hub: *Add → Add project from disk* e scegli questa cartella.
3. Apri `Assets/Scenes/Nuuk.unity` e premi Play.

Se la scena `Nuuk` non esiste ancora, viene creata da sola alla prima apertura del progetto.
Per ricrearla da zero: menu **Sila → Ricostruisci la scena di Nuuk**.

## Struttura

| Cartella | Contenuto |
| --- | --- |
| `Assets/Art` | Sprite: `Player`, `Dog`, `Trash`, `Props`, `Tiles`, `Backgrounds`, `FX` (`*_n.png` = normal map, `*_emit.png` = parti luminose) |
| `Assets/Scripts` | `PlayerController2D` (movimento, salto, sprint), `PlayerAnimator2D`, `DogCompanion`, `TrashItem`, `CleanupManager`, `DayNightCycle`, `WeatherSystem`, `CameraFollow2D`, `ParallaxLayer`, `LightFlicker2D`, `BlobShadow`, `ControlsHint` |
| `Assets/Editor` | `SceneBuilder` (monta la scena e imposta l'importazione pixel art) e `LevelData` (disposizione del livello, generato) |
| `Assets/Settings` | Impostazioni URP 2D |
| `Tools/ArtGenerator` | Script Python (Pillow, NumPy, SciPy) che generano tutti gli sprite e `LevelData.cs` |

## Regolare il movimento

Seleziona l'oggetto **Player** nella scena: velocità di corsa e sprint, altezza e durata del salto,
"coyote time" e buffer del salto sono campi dell'Inspector di `PlayerController2D`.

## Rigenerare gli sprite

```
cd Tools/ArtGenerator
pip install pillow numpy scipy
python build_assets.py ../..
```
