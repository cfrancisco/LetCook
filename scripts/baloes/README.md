# Atlas dos balões de fala

`Assets/Art/SpeechBubbles/Sprites/Atlas_Speechbubbles_Aphabet_Numbers0000.png` é gerado por estes
scripts, com formas desenhadas em código e letras na fonte Montserrat (SIL OFL 1.1). Os recortes
(nomes, posições e IDs dos sprites) continuam os do `.meta` do atlas, então prefabs e cenas não mudam.

```
pip install pillow
python3 scripts/baloes/ler_recortes.py "Assets/Art/SpeechBubbles/Sprites/Atlas_Speechbubbles_Aphabet_Numbers0000.png.meta" recortes.json
python3 scripts/baloes/gerar_atlas.py "Assets/Art/SpeechBubbles/Sprites/Atlas_Speechbubbles_Aphabet_Numbers0000.png" Assets/Art/Fonts/Montserrat-SemiBold.ttf recortes.json
```
