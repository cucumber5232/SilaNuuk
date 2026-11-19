# Sila – Nuuk

Platform 2D in pixel art ambientato a **Nuuk, Groenlandia**, durante la notte polare: case di legno colorate, neve, il fiordo e l'aurora boreale.
Progetto universitario realizzato con **Unity 6.3 LTS (6000.3.11f1)** e URP 2D.

## Comandi

| Tasto | Azione |
| --- | --- |
| `A` / `D` (o frecce) | muoversi |
| `Spazio` | saltare (tenendo premuto si salta più in alto) |
| `Shift` | sprint |
| `W` / `S` | guardare in alto / in basso da fermi |

## Stile

Pixel art "hi-bit" (32 pixel per unità, palette estesa) con illuminazione dinamica 2D:
luci calde di lampioni e finestre contro l'ambiente freddo, normal map sugli sprite, bloom leggero, neve che cade.

## Come aprirlo

1. Installa Unity Hub e l'editor **6000.3.11f1** (Unity 6.3 LTS).
2. In Unity Hub: *Add → Add project from disk* e scegli questa cartella.
3. Apri `Assets/Scenes/Nuuk.unity` e premi Play.

Se la scena `Nuuk` non esiste ancora, viene creata da sola alla prima apertura del progetto.
Per ricrearla da zero: menu **Sila → Ricostruisci la scena di Nuuk**.

## Struttura

| Cartella | Contenuto |
| --- | --- |
| `Assets/Art` | Sprite: `Player`, `Props`, `Tiles`, `Backgrounds`, `FX` (`*_n.png` = normal map, `*_emit.png` = parti luminose) |
| `Assets/Scripts` | `PlayerController2D` (movimento, salto, sprint), `PlayerAnimator2D`, `CameraFollow2D`, `ParallaxLayer`, `LightFlicker2D`, `BlobShadow`, `ControlsHint` |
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
