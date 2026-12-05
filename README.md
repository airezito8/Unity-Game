# Operation Blackout

FPS tático em primeira pessoa feito em Unity (conteúdo original, com o ritmo de um shooter militar
moderno): arena urbana, ondas infinitas de inimigos, cinco arquétipos (incluindo carregadores
explosivos e o chefe SENTINELA a cada cinco ondas), três armas, recarga, mira (ADS), recuo, headshots,
coletáveis de vida e munição, recorde salvo, HUD completo, áudio gerado por código e efeitos de tiro
— tudo sem assets externos. Os soldados têm modelos articulados detalhados (joelhos, capacete com
óculos e auscultadores, colete com placa e carteiras, mochila e rádio) e a rua ganhou texturas
geradas em runtime, detritos, grafitis, tubos, cabos aéreos e barris em chamas.

## Como jogar

1. Abra a pasta do projeto no Unity Hub (Unity **6 / 2022.3 LTS ou mais novo**, pipeline Built-in).
2. Abra `Assets/Scenes/Main.unity` e aperte **Play**.
3. Se a cena não existir, use o menu `Operation Blackout > Configurar projeto` e depois `Jogar`.

O jogo também se autoinicializa: apertar Play em qualquer cena vazia monta tudo automaticamente.

## Controles

| Ação | Tecla |
| --- | --- |
| Mover | WASD |
| Correr | Shift |
| Inclinar (lean) | Q / E |
| Agachar | Ctrl / C |
| Saltar | Espaço |
| Atirar | Botão esquerdo |
| Mirar (ADS) | Botão direito |
| Granada | G |
| Recarregar | R |
| Trocar de arma | 1 / 2 / 3 / 4 ou scroll |
| Pausar | Esc |
| Reiniciar / Sair (na pausa e no fim) | R / Q |
| Opções na pausa | Botão OPÇÕES (rato) |
| Menu: navegar / alterar / selecionar / voltar | W S · A D · Enter · Esc |

## Menu principal e definições

O menu de arranque segue o estilo dos shooters táticos: uma coluna de **CATEGORIAS** à esquerda
(**JOGAR**, **OPERADOR**, **DEFINIÇÕES**, **CRÉDITOS**, **SAIR**) e um painel de conteúdo à direita. Enquanto o menu
está aberto, a câmara enquadra um soldado de assalto em exibição sobre a praça central.

**JOGAR** mostra o briefing e um seletor de **mapa** (`A`/`D` ou setas): PRAÇA CENTRAL, ESTALEIRO · DOCA 9 e
PÁTIO INDUSTRIAL — cada um com paleta, luz, nevoeiro e props próprios. **OPERADOR** escolhe o avatar entre
quatro operadores (VULTURE, RANGER, SABLE, NOMAD); muda as luvas e antebraços do viewmodel, o soldado em
exibição no menu e mantém-se entre partidas.

**DEFINIÇÕES** está dividido em cinco abas:

| Aba | Opções |
| --- | --- |
| Gráficos | Campo de visão (60–110°), qualidade de sombras, VSync, ecrã inteiro |
| Áudio | Volume geral, volume de efeitos |
| Controlos | Sensibilidade do rato, inverter eixo vertical |
| Jogabilidade | Dificuldade (fácil / normal / difícil) |
| Interface | Escala do HUD (80–120%), cor da mira (branco/verde/âmbar/azul), mostrar FPS |

Tudo é guardado em `PlayerPrefs` (`GameSettings.cs`) e aplicado de imediato: FOV e sensibilidade na
câmara, volumes no `AudioListener`, sombras no sol e no `QualitySettings`, dificuldade na vida/dano
dos inimigos. Também funciona com o rato: cada linha tem setas `<` e `>`.

## Conteúdo do jogo

- **Três mapas** gerados por código, com iluminação e paleta próprias: PRAÇA CENTRAL (memorial, esplanada,
  quiosque e paragem), ESTALEIRO (cais sobre o rio, navio atracado, armazém, gruas e contentores) e PÁTIO
  INDUSTRIAL (linha férrea, catwalk, ponte de tubagens, silos e tapete rolante).
- **Mapa urbano** gerado por código: praça elevada com escadas, prédios com janelas iluminadas,
  contêineres, caixas, sacos de areia, carro destruído e postes de luz. As superfícies usam texturas
de ruído tileáveis geradas em runtime, e a rua tem marcas de travão, tampas de esgoto, cartazes,
grafitis, tubos, dezenas de detritos, cabos entre postes e barris em chamas com luz intermitente.
- **Soldados detalhados**: pernas com coxa/joelho/canela/bota, cinto com bolsas, colete com placa
  frontal, alças e faixa refletiva, ombros blindados, mochila com antena, gaiter, capacete com
  auscultadores, óculos e microfone. A animação dobra os joelhos, balança o corpo, faz a cabeça
  seguir o alvo e recua os braços a cada rajada. Os viewmodels do jogador têm mãos enluvadas.
- **Quatro armas** com cadência, dano, recuo, dispersão, pente e reserva próprios:
  M4 Carbine (assalto), MP-9 (SMG), Desert .50 (pistola) e **M-870 Breacher** (espingarda de 9 projéteis).
- **Granadas de fragmentação** (2, tecla `G`): física real, bips nos últimos segundos e explosão com
  queda de dano em 6 m; recarregam ao limpar a onda e as caixas de munição dão mais uma.
- **Inimigos** com IA de perseguição, linha de visão, rajadas, desvio de obstáculos e
  dificuldade crescente por onda: batedor, assalto, pesado, **carregador** (corre até você,
  apita e detona a carga em área), **atirador de elite** (mantém distância, mira laser e
  dispara forte) e o **SENTINELA**, chefe blindado a cada quinta onda.
- **Chefe em duas fases**: abaixo de 40% de vida o SENTINELA entra em **fúria** — fica mais rápido,
  dispara mais depressa, bate mais forte e passa a brilhar em vermelho (barra do HUD também muda).
- **Anomalias de onda**: a partir da onda 2 algumas ondas ganham uma variante (CAÇADA, PRECISÃO,
  BLINDAGEM ou FRENESI) que altera os inimigos e paga +20% de bónus ao limpar a onda.
- **Coletáveis**: inimigos podem largar kit de saúde, caixa de munição, placa de **escudo** (absorve 60%
  do dano enquanto tiver carga) ou dose de **adrenalina** (+30% de dano durante 12 s). O kit e a placa só
  são apanhados se não estiverem cheios; o chefe larga saúde, munição e escudo.
- **Ondas infinitas** com bônus de pontos, reabastecimento ao limpar a onda, HUD de ondas (com o nome
  do mapa), barra de vida do chefe e **recorde pessoal e recorde por mapa** salvos entre partidas.
- **Atmosfera por mapa**: chuva fina no Estaleiro e brasas a flutuar com luz quente no Pátio Industrial.
- **Feedback**: tracers, clarão do cano, fumaça, faíscas, decais, hitmarker, headshot com dano extra,
  tremor de câmera, vinheta de dano e regeneração de vida após 5 s sem levar dano.

## Estrutura

```
Assets/
  Scenes/Main.unity          cena jogável
  Scripts/Core/              bootstrap, input, áudio procedural, efeitos, definições, gerente de partida
  Scripts/Player/            controle FPS, armas, vida do jogador
  Scripts/Enemy/             IA inimiga e hitboxes
  Scripts/World/             construção do mapa e coletáveis
  Scripts/UI/                HUD, menu principal com categorias, câmara do menu, pausa e game over
  Editor/BuildTools.cs       configuração do projeto e build Windows
```

## Build

Menu `Operation Blackout > Build Windows` gera `Build/OperationBlackout.exe`.
