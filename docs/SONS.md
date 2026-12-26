# Sons do jogo

Em 26/12/2026 o usuário pediu sons fiéis a jogos, sem áudio gerado por IA, ouviu a página de comparação e aprovou. Sem letras marcadas, entrou a opção A de cada som, a mesma que a "Luta de teste" tocava.

- **Arquivos:** `UnityProject/Assets/_Game/Resources/Audio/nome_1.wav`, `nome_2.wav`… (até 4 variações). Trocar um som é substituir os arquivos com o mesmo nome.
- **Tocador:** `GameAudio.cs`, ligado aos eventos reais da luta. O volume é o de Configurações.
- **Receita:** `UnityProject/Tools/Sons/sons.py` tem as 26 opções (A, B e C). Precisa da [sfx-skill](https://github.com/owoevan-dev/sfx-skill) (MIT) e da biblioteca de gravações dela, que não são versionadas.
- **Celular:** as pancadas têm menos subgrave e mais harmônicos, porque alto-falante pequeno quase não toca abaixo de 150 Hz.
- **Falta:** som próprio de vitória, derrota, subida de nível e ataque inimigo, e ouvir num aparelho Android.

## Música

Em 26/12/2026 o usuário pediu a música, recebeu 8 faixas para comparar e deixou a escolha com o desenvolvimento. O critério foi: composta para o momento, feita para repetir sem corte e de autor humano. As duas entraram sem o usuário ter confirmado de ouvido no jogo.

| Arquivo | Faixa | Autor | Licença | Página do autor | Baixada de |
|---|---|---|---|---|---|
| `musica_mina.ogg` | Tha'el Mines (JRPG Pack 1) | Juhani Junkala | CC0-1.0 | https://opengameart.org/content/jrpg-pack-1-exploration | https://archive.org/details/JuhaniJunkala-JRPGpack1-Exploration |
| `musica_guardiao.ogg` | Epic Boss Battle | Juhani Junkala | CC0-1.0 | https://opengameart.org/content/boss-battle-music | https://archive.org/details/JuhaniJunkala-EpicBossBattleSeamlesslyLooping |

- **Preparo:** só o volume mudou (-7,5 dB e -13,2 dB, as duas em -20 LUFS) e a gravação em OGG. O comprimento é idêntico ao original, para a repetição não abrir falha.
- **Troca:** a do guardião toca enquanto ele está vivo nas fases 10, 20, 30… e volta à da mina na vitória ou na derrota. O minichefe da fase 5 não troca, porque cai em segundos.
- **Volume:** Configurações tem **MÚSICA**, separado do geral (`dw.musicVolume`). Em menus ela baixa para 60%.
- **Para trocar:** substitua o arquivo com o mesmo nome, em -20 LUFS.

## Origem das gravações
Todas CC0 1.0 (domínio público, uso comercial livre, crédito opcional), do conjunto FSD50K (Freesound).

| Som | Gravação | Autor | Licença | Página |
|---|---|---|---|---|
| chefe | Wood_Metal_Chain_Smash_Hall.aif | RutgerMuller | CC0-1.0 | https://freesound.org/s/104003/ |
| dano | Metal Boom | Johnnyfarmer | CC0-1.0 | https://freesound.org/s/209772/ |
| botao | click.wav | Reitanna | CC0-1.0 | https://freesound.org/s/242866/ |
| chefe, especial | BOOMING PUNCHY EXPLOSION - close, big SCHOEPS MK41.wav | misosound | CC0-1.0 | https://freesound.org/s/251759/ |
| chefe | low mid afar explosion 1.wav | Veiler | CC0-1.0 | https://freesound.org/s/264031/ |
| impacto | shell crunch - wide 01.wav | Anthousai | CC0-1.0 | https://freesound.org/s/336619/ |
| moeda | Coin on coins_04.wav | Adam_N | CC0-1.0 | https://freesound.org/s/349274/ |
| moeda | Coin on coins_03.wav | Adam_N | CC0-1.0 | https://freesound.org/s/349275/ |
| moeda | Coin on coins_06.wav | Adam_N | CC0-1.0 | https://freesound.org/s/349280/ |
| moeda | Coin on coins_05.wav | Adam_N | CC0-1.0 | https://freesound.org/s/349281/ |
| bau | 15. Coins.wav | 13GPanska_Jirova_Tereza | CC0-1.0 | https://freesound.org/s/378270/ |
| critico | Anvil - Lokomo 125 kg - Hammer on 3mm steel 1 time | ldezem | CC0-1.0 | https://freesound.org/s/386111/ |
| melhoria | Anvil - Lokomo 125 kg - Hammer on 3mm steel 1 time short v2 | ldezem | CC0-1.0 | https://freesound.org/s/386114/ |
| melhoria | Ratchet - Vlc - Tighten 1 short | ldezem | CC0-1.0 | https://freesound.org/s/386204/ |
| especial | Pneumatic drill - Pluto hb 25r - Start 1 aggressive | ldezem | CC0-1.0 | https://freesound.org/s/386280/ |
| tiro | Pneumatic hammer - Atlas Copco r4n - Start 1 | ldezem | CC0-1.0 | https://freesound.org/s/386306/ |
| motor | Mower_Close_Startup_Idle_Shutoff | KieranKeegan | CC0-1.0 | https://freesound.org/s/431478/ |
| derrotado | crunch.wav | ramstush | CC0-1.0 | https://freesound.org/s/232955/ |
| critico | Break something (ice/glass/...) | Aurelon | CC0-1.0 | https://freesound.org/s/422633/ |
| bau | Cabinet Door Open | jacklmurr27 | CC0-1.0 | https://freesound.org/s/433586/ |
