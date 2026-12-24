(() => {
  const SEASONS = [
    { id: 0, label: "Primavera" },
    { id: 1, label: "Verão" },
    { id: 2, label: "Outono" },
    { id: 3, label: "Inverno" },
    { id: 4, label: "Vulcânica" },
    { id: 5, label: "Radioativa" },
    { id: 6, label: "Subaquática" },
    { id: 7, label: "Temporal" }
  ];

  const MODS = [
    // Jogador
    { id: "infiniteStamina", cat: "player", section: "Jogador", name: "Estamina Ilimitada", type: "toggle", hotkeyKey: "infiniteStamina", info: "Mantém a estamina no máximo e bloqueia o gasto em ações." },
    { id: "infiniteOxygen", cat: "player", section: "Jogador", name: "Oxigênio Ilimitado", type: "toggle", hotkeyKey: "infiniteOxygen", info: "Impede afogamento e perda de oxigênio em áreas submersas." },
    { id: "neverTired", cat: "player", section: "Jogador", name: "Nunca Ficar Cansado", type: "toggle", hotkeyKey: "neverTired", info: "Desativa o cansaço forçado e evita desmaios por exaustão." },
    { id: "infiniteFever", cat: "player", section: "Jogador", name: "Fever Time Infinito", type: "toggle", hotkeyKey: "infiniteFever", info: "Mantém o Modo Febre ativo sem tempo de recarga." },
    { id: "speedMultiplier", cat: "player", section: "Jogador", name: "Velocidade de Movimento", type: "stepper", min: 1.0, max: 5.0, step: 0.5, unit: "x", hotkeyUp: "speedMultiplier_up", hotkeyDown: "speedMultiplier_down", info: "Aumenta a velocidade do personagem usando o multiplicador interno do jogo." },
    { id: "gameSpeed", cat: "player", section: "Jogador", name: "Velocidade do Jogo", type: "stepper", min: 0.5, max: 5.0, step: 0.5, unit: "x", hotkeyUp: "gameSpeed_up", hotkeyDown: "gameSpeed_down", info: "Acelera ou desacelera o ritmo geral da simulação (Time.timeScale)." },
    { id: "inGameToast", cat: "player", section: "Jogador", name: "Avisos Visuais Dentro do Jogo", type: "toggle", info: "Mostra uma notificação discreta no canto da tela do jogo ao usar atalhos." },
    { id: "modSound", cat: "player", section: "Jogador", name: "Som ao Ligar o Mod", type: "toggle", info: "Toca um som curto quando um mod liga ou desliga. Vale também com o jogo em tela cheia." },

    // Economia & Recursos
    { id: "coinMultiplier", cat: "economy", section: "Economia & Recursos", name: "Multiplicador de Moedas Ganhas", type: "stepper", min: 1.0, max: 10.0, step: 1.0, unit: "x", hotkeyUp: "coinMultiplier_up", hotkeyDown: "coinMultiplier_down", info: "Multiplica automaticamente as moedas coletadas na fazenda." },
    { id: "addCoins1k", cat: "economy", section: "Economia & Recursos", name: "Adicionar +1.000 Moedas", type: "action", actionKey: "addCoins", intVal: 1000, btnLabel: "+1.000", hotkeyKey: "addCoins", info: "Adiciona 1.000 moedas direto no saldo atual." },
    { id: "addCoins10k", cat: "economy", section: "Economia & Recursos", name: "Adicionar +10.000 Moedas", type: "action", actionKey: "addCoins", intVal: 10000, btnLabel: "+10.000", info: "Adiciona 10.000 moedas instantaneamente." },
    { id: "setCoinsExact", cat: "economy", section: "Economia & Recursos", name: "Definir Moedas Exatas", type: "inputAction", actionKey: "setCoins", defaultVal: 50000, btnLabel: "Definir", info: "Define o valor exato de moedas no seu saldo." },
    { id: "addWood100", cat: "economy", section: "Economia & Recursos", name: "Adicionar +100 Madeira", type: "action", actionKey: "addWood", intVal: 100, btnLabel: "+100", info: "Adiciona 100 unidades de madeira ao estoque." },
    { id: "setWoodExact", cat: "economy", section: "Economia & Recursos", name: "Definir Madeira Exata", type: "inputAction", actionKey: "setWood", defaultVal: 999, btnLabel: "Definir", info: "Define o estoque exato de madeira." },
    { id: "restoreStamina", cat: "economy", section: "Economia & Recursos", name: "Restaurar Estamina Agora", type: "action", actionKey: "restoreStamina", btnLabel: "Encher", info: "Preenche a barra de estamina imediatamente." },

    // Poderes & Superferramentas
    { id: "superWater", cat: "powers", section: "Poderes & Superferramentas", name: "Super Água", type: "toggle", info: "Ativa rega turbinada de área ampla." },
    { id: "superPlow", cat: "powers", section: "Poderes & Superferramentas", name: "Super Arado", type: "toggle", info: "Ara o solo em área expandida." },
    { id: "linePlow", cat: "powers", section: "Poderes & Superferramentas", name: "Arado em Linha", type: "toggle", info: "Ara fileiras inteiras de uma só vez." },
    { id: "superAxe", cat: "powers", section: "Poderes & Superferramentas", name: "Super Machado", type: "toggle", info: "Aumenta força e alcance do corte de árvores." },
    { id: "megaHammer", cat: "powers", section: "Poderes & Superferramentas", name: "Mega Martelo", type: "toggle", info: "Quebra obstáculos e pedras com impacto ampliado." },
    { id: "crossHarvest", cat: "powers", section: "Poderes & Superferramentas", name: "Colheita em Cruz", type: "toggle", info: "Colhe em padrão de cruz ao redor do alvo." },
    { id: "laserHarvest", cat: "powers", section: "Poderes & Superferramentas", name: "Colheita a Laser", type: "toggle", info: "Dispara feixe laser para colher à distância." },
    { id: "sickleBoomerang", cat: "powers", section: "Poderes & Superferramentas", name: "Foice Bumerangue", type: "toggle", info: "Arremessa foice que volta colhendo no caminho." },
    { id: "cropKick", cat: "powers", section: "Poderes & Superferramentas", name: "Chute de Colheita", type: "toggle", info: "Permite chutar plantas e criaturas de semente." },
    { id: "ghoulPoofer", cat: "powers", section: "Poderes & Superferramentas", name: "Espanta-Fantasmas", type: "toggle", info: "Afasta ameaças sobrenaturais noturnas." },
    { id: "bugMask", cat: "powers", section: "Poderes & Superferramentas", name: "Máscara Anti-Insetos", type: "toggle", info: "Proteção contra pragas e enxames." },

    // Fazenda, Tempo & Clima
    { id: "freezeTime", cat: "world", section: "Fazenda, Tempo & Clima", name: "Congelar Relógio do Dia", type: "toggle", hotkeyKey: "freezeTime", info: "Pausa a passagem do tempo do dia sem pausar o personagem." },
    { id: "autoGrowCrops", cat: "world", section: "Fazenda, Tempo & Clima", name: "Auto-Crescer Plantas (Contínuo)", type: "toggle", hotkeyKey: "autoGrowCrops", info: "Faz todas as plantas amadurecerem automaticamente a cada instante." },
    { id: "growAllCrops", cat: "world", section: "Fazenda, Tempo & Clima", name: "Crescer Todas as Plantas Agora", type: "action", actionKey: "growAllCrops", btnLabel: "Crescer", hotkeyKey: "growAllCrops", info: "Força todas as plantações da fazenda a amadurecer uma vez." },
    { id: "clearClutter", cat: "world", section: "Fazenda, Tempo & Clima", name: "Limpar Entulho da Fazenda", type: "action", actionKey: "clearClutter", btnLabel: "Limpar", info: "Remove coletáveis de entulho e obstáculos soltos." },
    {
      id: "weatherControl", cat: "world", section: "Fazenda, Tempo & Clima", name: "Clima da Fazenda", type: "choices",
      info: "Força imediatamente o clima desejado.",
      options: [
        { label: "☀ Limpo", actionKey: "weatherClear", match: "Limpo" },
        { label: "🌧 Chuva", actionKey: "weatherRain", match: "Chuva" },
        { label: "⛈ Tempestade", actionKey: "weatherStorm", match: "Tempestade" }
      ]
    },
    { id: "seasonSelect", cat: "world", section: "Fazenda, Tempo & Clima", name: "Escolher Estação Direta", type: "season", info: "Desbloqueia e pula direto para a estação escolhida." },
    { id: "skipDay", cat: "world", section: "Fazenda, Tempo & Clima", name: "Avançar para o Próximo Dia", type: "action", actionKey: "skipDay", btnLabel: "Pular Dia", hotkeyKey: "skipDay", info: "Avança um dia inteiro na fazenda." },
    { id: "skipSeason", cat: "world", section: "Fazenda, Tempo & Clima", name: "Avançar Estação", type: "action", actionKey: "skipSeason", btnLabel: "Próx. Estação", info: "Pula para a próxima estação do calendário." },
    { id: "noCropEaters", cat: "world", section: "Fazenda, Tempo & Clima", name: "Bloquear Comedores de Planta", type: "toggle", info: "Desativa o surgimento de pragas que comem plantações." },
    { id: "buyAllHelpers", cat: "world", section: "Fazenda, Tempo & Clima", name: "Desbloquear Todos os Ajudantes", type: "action", actionKey: "buyAllHelpers", btnLabel: "Liberar", info: "Ativa todos os ajudantes disponíveis na fazenda." },
    { id: "maxTools", cat: "world", section: "Fazenda, Tempo & Clima", name: "Ferramentas Nível Máximo", type: "action", actionKey: "maxTools", btnLabel: "Maximizar", info: "Eleva as ferramentas ao nível máximo." },

    // Combate & Chefes
    { id: "removeCropEaters", cat: "combat", section: "Combate & Chefes", name: "Remover Pragas da Fazenda", type: "action", actionKey: "removeCropEaters", btnLabel: "Limpar", hotkeyKey: "removeCropEaters", info: "Remove todas as pragas ativas no mapa." },
    { id: "spawnBoss", cat: "combat", section: "Combate & Chefes", name: "Iniciar Batalha de Chefe Agora", type: "action", actionKey: "spawnBoss", btnLabel: "Invocar", info: "Ativa imediatamente uma luta de chefe." },
    { id: "damageBosses", cat: "combat", section: "Combate & Chefes", name: "Causar Dano nos Chefes", type: "action", actionKey: "damageBosses", btnLabel: "Atacar", info: "Aplica dano direto em chefes ativos." },
    { id: "killBoss", cat: "combat", section: "Combate & Chefes", name: "Derrotar Chefe Lula", type: "action", actionKey: "killBoss", btnLabel: "Derrotar", info: "Finaliza o chefe lula em batalha." }
  ];

  const SECTIONS_ORDER = [
    "Jogador",
    "Economia & Recursos",
    "Poderes & Superferramentas",
    "Fazenda, Tempo & Clima",
    "Combate & Chefes"
  ];

  const FEATURED = [
    { id: "sfb", name: "Super Farming Boy", short: "Super Farming", glyph: "S", blurb: "Fazenda na Steam", note: "Ponte dentro do jogo. Não mexe nos arquivos da Steam." },
    { id: "mare", name: "Maré Perdida", short: "Maré Perdida", glyph: "M", blurb: "Sobrevivência no mar", note: "Abre a cópia local. Os mods valem enquanto o trainer estiver aberto." },
    { id: "spec", name: "Operação Spec Hero", short: "Spec Hero", glyph: "O", blurb: "Treino com bots", note: "Mods só no treino com bots. Em partida online o jogo ignora tudo, para não afetar outras pessoas." },
    { id: "ranch", name: "Battle Ranch: Pigs vs Plants", short: "Battle Ranch", glyph: "B", blurb: "Defesa da fazenda", note: "Use dinheiro da fase com o jogo aberto. Para alterar o perfil salvo, feche o jogo antes." },
    { id: "ct2", name: "Cursed Treasure 2", short: "Cursed Treasure 2", glyph: "C", blurb: "Defesa de torres", note: "Feche o jogo antes de trocar o perfil. Reabra e inicie uma nova missão." },
    { id: "apocalypse", name: "Apocalypse: Party's Over", short: "Apocalypse", glyph: "A", blurb: "Vida, dano e dinheiro", note: "Instale os controles com o jogo fechado e depois entre em uma partida." },
    { id: "blade", name: "Blade Assault", short: "Blade Assault", glyph: "B", blurb: "Vida, dano e gemas", note: "Instale os controles com o jogo fechado. Depois abra o jogo e entre em uma fase." },
    { id: "fnr", name: "Fight'N Rage", short: "Fight'N Rage", glyph: "F", blurb: "Combate de rua", note: "Feche o jogo para alterar vida, força e invencibilidade. Abra pela Steam após aplicar." },
    { id: "sobrenatural", name: "Sobrenatural: Estradas das Trevas", short: "Sobrenatural", glyph: "N", blurb: "Campanha de um jogador", note: "Dá para abrir o jogo daqui. A vida e a carteira ficam escondidas na cena, então ainda não há mods." },
    { id: "wand", name: "Trainers do Wand", short: "Wand", glyph: "W", blurb: "14 trainers do Wand/WeMod", note: "Os 14 trainers baixados no Wand/WeMod, copiados para dentro deste pacote. Instale de volta no Wand e abra o app para usá-los." }
  ];

  const MARE_MODS = [
    { id: "modSound", cat: "vitals", section: "Sobrevivência", name: "Som ao Ligar o Mod", type: "toggle", info: "Toca um som curto quando um mod liga ou desliga." },
    { id: "infiniteHealth", cat: "vitals", section: "Sobrevivência", name: "Vida Infinita", type: "toggle", info: "Mantém a saúde cheia e impede a morte." },
    { id: "infiniteHunger", cat: "vitals", section: "Sobrevivência", name: "Sem Fome", type: "toggle", info: "A fome não desce." },
    { id: "infiniteThirst", cat: "vitals", section: "Sobrevivência", name: "Sem Sede", type: "toggle", info: "A sede não desce." },
    { id: "infiniteStamina", cat: "vitals", section: "Sobrevivência", name: "Estamina Infinita", type: "toggle", info: "Dá para correr sem cansar." },
    { id: "infiniteOxygen", cat: "vitals", section: "Sobrevivência", name: "Oxigênio Infinito", type: "toggle", info: "Não afoga embaixo d'água." },
    { id: "moveSpeed", cat: "vitals", section: "Sobrevivência", name: "Velocidade de Nado", type: "stepper", min: 1, max: 3, step: 0.5, unit: "x", info: "Anda e nada mais rápido." },
    { id: "fillVitals", cat: "vitals", section: "Sobrevivência", name: "Encher Sinais Vitais", type: "action", actionKey: "fillVitals", btnLabel: "Encher", info: "Recupera vida, fome, sede, estamina e oxigênio agora." },
    { id: "freezeDay", cat: "world", section: "Mar e Clima", name: "Parar o Relógio do Dia", type: "toggle", info: "O sol fica onde está." },
    { id: "giveSupplies", cat: "world", section: "Mar e Clima", name: "Kit de Materiais", type: "action", actionKey: "giveSupplies", btnLabel: "Receber", info: "Coloca madeira, plástico, folhas e fibra no inventário." },
    {
      id: "weatherPick", cat: "world", section: "Mar e Clima", name: "Clima", type: "choices", info: "Troca o tempo na hora.",
      options: [
        { label: "☀ Limpo", actionKey: "weatherClear", match: "limpo" },
        { label: "🌫 Neblina", actionKey: "weatherFog", match: "neblina" },
        { label: "🌧 Chuva", actionKey: "weatherRain", match: "chuva" }
      ]
    },
    { id: "setNoon", cat: "world", section: "Mar e Clima", name: "Pular para o Meio-dia", type: "action", actionKey: "setNoon", btnLabel: "Meio-dia", info: "Adianta o relógio para o meio do dia." },
    { id: "setNight", cat: "world", section: "Mar e Clima", name: "Pular para a Noite", type: "action", actionKey: "setNight", btnLabel: "Noite", info: "Adianta o relógio para a noite." },
    { id: "calmShark", cat: "threat", section: "Tubarão", name: "Tubarão Não Morde", type: "toggle", info: "A mordida não tira vida." },
    { id: "repelShark", cat: "threat", section: "Tubarão", name: "Afastar Mandíbula Branca", type: "action", actionKey: "repelShark", btnLabel: "Afastar", info: "Faz o chefe recuar." }
  ];

  const SPEC_MODS = [
    { id: "modSound", cat: "player", section: "Treino com bots", name: "Som ao Ligar o Mod", type: "toggle", info: "Toca um som curto quando um mod liga ou desliga." },
    { id: "infiniteHp", cat: "player", section: "Treino com bots", name: "Vida Cheia", type: "toggle", info: "Recupera a vida no treino local. Não funciona em sala online." },
    { id: "infiniteAmmo", cat: "player", section: "Treino com bots", name: "Munição Cheia", type: "toggle", info: "Recompleta o pente no treino local." },
    { id: "noReload", cat: "player", section: "Treino com bots", name: "Sem Recarga", type: "toggle", info: "A recarga termina na hora, só no treino." },
    { id: "fastSkills", cat: "player", section: "Treino com bots", name: "Habilidades sem Espera", type: "toggle", info: "Zera a espera das habilidades no treino." },
    { id: "fillHp", cat: "player", section: "Treino com bots", name: "Curar Agora", type: "action", actionKey: "fillHp", btnLabel: "Curar", info: "Enche a vida uma vez." },
    { id: "addCredits", cat: "economy", section: "Créditos do treino", name: "Adicionar +500 Créditos", type: "action", actionKey: "addCredits", intVal: 500, btnLabel: "+500", info: "Soma créditos só na partida local contra bots." }
  ];

  const RANCH_MODS = [
    { id: "modSound", cat: "profile", section: "Perfil e Save", name: "Som ao Ligar o Mod", type: "toggle", info: "Toca um som curto quando um mod liga ou desliga." },
    { id: "liveAddMoney", cat: "profile", section: "Durante a fase", name: "+1.000 Dinheiro da Fase (F1)", type: "action", actionKey: "liveAddMoney", btnLabel: "+1.000", info: "Durante a fase, aperte F1 com o jogo em foco." },
    { id: "liveAddMore", cat: "profile", section: "Durante a fase", name: "+10.000 Dinheiro da Fase (F2)", type: "action", actionKey: "liveAddMore", btnLabel: "+10.000", info: "Durante a fase, aperte F2 com o jogo em foco." },
    { id: "liveMaxMoney", cat: "profile", section: "Durante a fase", name: "Dinheiro no Máximo (F3)", type: "action", actionKey: "liveMaxMoney", btnLabel: "Máximo", info: "Enche o dinheiro da fase uma vez. Atalho F3." },
    { id: "ranchAutoMoney", cat: "profile", section: "Durante a fase", name: "Dinheiro Sempre Cheio (F4)", type: "toggle", info: "Mantém o dinheiro da fase no máximo. Aperte F4 para ligar ou desligar." },
    { id: "liveScore1000", cat: "profile", section: "Durante a fase", name: "+1.000 Score (F5)", type: "action", actionKey: "liveScore1000", btnLabel: "+1.000", info: "Adiciona 1.000 pontos ao score da fase. Atalho F5." },
    { id: "liveScore10000", cat: "profile", section: "Durante a fase", name: "+10.000 Score (F6)", type: "action", actionKey: "liveScore10000", btnLabel: "+10.000", info: "Adiciona 10.000 pontos ao score da fase. Atalho F6." },
    { id: "liveGrowPlants", cat: "profile", section: "Durante a fase", name: "Crescer Plantas Regadas (F7)", type: "action", actionKey: "liveGrowPlants", btnLabel: "Crescer", info: "Acelera as plantas que já foram regadas na fase de batalha. Aperte F7 com o jogo em foco." },
    { id: "ranchAutoWater", cat: "profile", section: "Durante a fase", name: "Rega Automática (F8)", type: "toggle", info: "Rega plantas automaticamente na fase de batalha. Aperte F8 para ligar ou desligar." },
    { id: "ranchFast", cat: "profile", section: "Durante a fase", name: "Velocidade Aproximada 2× (F9)", type: "toggle", info: "Acelera a fase aproximadamente 2×. Aperte F9 para voltar à velocidade normal." },
    { id: "ranchOneHit", cat: "profile", section: "Durante a fase", name: "Inimigos comuns com 1 de vida (F10)", type: "toggle", info: "Experimental: enfraquece inimigos comuns. Chefes podem n?o ser afetados. Ao desligar, a vida j? reduzida n?o volta." },
    { id: "setMoney", cat: "profile", section: "Perfil e Save", name: "Definir Dinheiro (Save)", type: "inputAction", actionKey: "setMoney", defaultVal: 999999, btnLabel: "Definir", info: "Altera o dinheiro no perfil salvo. Funciona melhor com o jogo FECHADO; abra o jogo depois." },
    { id: "addMoney", cat: "profile", section: "Perfil e Save", name: "Adicionar +100.000 Dinheiro", type: "action", actionKey: "addMoney", intVal: 100000, btnLabel: "+100.000", info: "Soma dinheiro no perfil salvo. Feche o jogo antes de aplicar." },
    { id: "unlockAllWeapons", cat: "profile", section: "Perfil e Save", name: "Desbloquear Todas as Armas", type: "action", actionKey: "unlockAllWeapons", btnLabel: "Desbloquear", info: "Marca todas as armas como desbloqueadas no perfil salvo." },
    { id: "unlockAllModes", cat: "profile", section: "Perfil e Save", name: "Liberar Modos e Recursos", type: "action", actionKey: "unlockAllModes", btnLabel: "Liberar", info: "Libera modos, loja, jardim/rancho e funções do perfil salvo." },
    { id: "unlockAllTrophies", cat: "profile", section: "Perfil e Save", name: "Todas as Conquistas (F11)", type: "action", actionKey: "unlockAllTrophies", btnLabel: "Liberar", info: "Libera as 16 conquistas na Steam e marca os troféus no save. Pode usar na fase (F11) ou com o jogo fechado para atualizar também o save." },
    { id: "openProfileFolder", cat: "profile", section: "Perfil e Save", name: "Abrir Pasta do Perfil", type: "action", actionKey: "openProfileFolder", btnLabel: "Abrir", info: "Abre a pasta onde o Battle Ranch guarda o perfil/saves." }
  ];

  const APOCALYPSE_MODS = [
    { id: "apoInstall", cat: "profile", section: "Preparação", name: "Instalar controles", type: "action", actionKey: "install", btnLabel: "Instalar", info: "Feche o jogo primeiro; o arquivo original é preservado." },
    { id: "apoHealth", cat: "profile", section: "Na partida", name: "Vida infinita (F1)", type: "action", actionKey: "health", btnLabel: "Ligar / desligar", info: "Protege o personagem local contra redução de vida." },
    { id: "apoDamage", cat: "profile", section: "Na partida", name: "Dano alto (F2)", type: "action", actionKey: "damage", btnLabel: "Ligar / desligar", info: "Aumenta o dano adicional do personagem local." },
    { id: "apoMoney", cat: "profile", section: "Na partida", name: "+1.000 dinheiro (F3)", type: "action", actionKey: "money", btnLabel: "+1.000", info: "Adiciona dinheiro ao personagem local." },
    { id: "apoSpecial", cat: "profile", section: "Na partida", name: "Especial sempre cheio (F4)", type: "action", actionKey: "special", btnLabel: "Ligar / desligar", info: "Mantém cheia a barra especial do personagem local." },
    { id: "apoLevel", cat: "profile", section: "Na partida", name: "Nível máximo (F5)", type: "action", actionKey: "level", btnLabel: "Subir nível", info: "Concede experiência ao personagem local até o nível máximo e aplica os efeitos de nível." },
    { id: "apoRestore", cat: "profile", section: "Preparação", name: "Restaurar jogo", type: "action", actionKey: "restore", btnLabel: "Restaurar", info: "Feche o jogo antes de restaurar." }
  ];
  const BLADE_MODS = [
    { id: "bladeInstall", cat: "profile", section: "Preparação", name: "Instalar controles", type: "action", actionKey: "install", btnLabel: "Instalar", info: "Feche o jogo antes de instalar. Uma cópia do arquivo original é preservada." },
    { id: "bladeHealth", cat: "profile", section: "Durante a fase", name: "Vida infinita (F1)", type: "action", actionKey: "health", btnLabel: "Ligar / desligar", info: "Alterna a proteção contra dano normal de combate." },
    { id: "bladeDamage", cat: "profile", section: "Durante a fase", name: "Dano alto (F2)", type: "action", actionKey: "damage", btnLabel: "Ligar / desligar", info: "Multiplica por 10 o dano de golpes atribuídos ao personagem." },
    { id: "bladeMoney", cat: "profile", section: "Durante a fase", name: "+1.000 gemas (F3)", type: "action", actionKey: "money", btnLabel: "+1.000", info: "Adiciona gemas à moeda da fase." },
    { id: "bladeRestore", cat: "profile", section: "Preparação", name: "Restaurar jogo", type: "action", actionKey: "restore", btnLabel: "Restaurar", info: "Feche o jogo para restaurar o arquivo anterior." }
  ];

  const FNR_MODS = [
    { id: "fnrConfig", cat: "profile", section: "Vida e força", name: "Configurar personagem", type: "fnr", info: "Vida de 100 a 9999 e força de 1× a 20×, em passos de 0,5. Feche o jogo antes de aplicar." },
    { id: "fnrRestore", cat: "profile", section: "Vida e força", name: "Restaurar executável original", type: "action", actionKey: "restore", btnLabel: "Restaurar", info: "Restaura o backup original reconhecido. Feche o jogo antes." },
    { id: "fnrAchievements", cat: "profile", section: "Conquistas", name: "Todas as Conquistas (F12)", type: "action", actionKey: "fnrAchievements", btnLabel: "Liberar", info: "Libera as 20 conquistas do Fight'N Rage na Steam, inclusive com o jogo aberto (F12 em foco)." }
  ];

  const CT2_MODS = [
    { id: "ct2Moderado", cat: "profile", section: "Perfis V5", name: "Moderado: dano 3× e alcance 2×", type: "action", actionKey: "MODERADO", btnLabel: "Aplicar", info: "Fecha o jogo antes de aplicar. Mantém as melhorias de ouro, mana e caveirinhas da V4." },
    { id: "ct2Forte", cat: "profile", section: "Perfis V5", name: "Forte: dano 5× e alcance 3×", type: "action", actionKey: "FORTE", btnLabel: "Aplicar", info: "Fecha o jogo antes de aplicar. Inicie uma nova missão depois." },
    { id: "ct2Extremo", cat: "profile", section: "Perfis V5", name: "Extremo: dano 10× e alcance 4×", type: "action", actionKey: "EXTREMO", btnLabel: "Aplicar", info: "Fecha o jogo antes de aplicar. Inicie uma nova missão depois." },
    { id: "ct2Restore", cat: "profile", section: "Perfis V5", name: "Restaurar versão anterior à V5", type: "action", actionKey: "restore", btnLabel: "Restaurar", info: "Restaura o backup da V5; se não existir, aplica os arquivos da V4. Feche o jogo antes." }
  ];

  const WAND_MODS = [
    { id: "wandInstall", cat: "profile", section: "Trainers do Wand", name: "Copiar todos os trainers para o Wand", type: "action", actionKey: "install", btnLabel: "Copiar", info: "Copia os trainers deste pacote para o cache do Wand/WeMod. Não sobrescreve os que já existem." },
    { id: "wandOpen", cat: "profile", section: "Trainers do Wand", name: "Abrir o Wand", type: "action", actionKey: "open", btnLabel: "Abrir", info: "Abre o aplicativo Wand/WeMod para escolher o jogo e ativar os mods." },
    { id: "wandInstallOpen", cat: "profile", section: "Trainers do Wand", name: "Copiar e abrir o Wand", type: "action", actionKey: "installAndOpen", btnLabel: "Copiar + Abrir", info: "Faz as duas coisas de uma vez." },
    { id: "wandFiles", cat: "files", section: "Arquivos inclusos", name: "Trainers incluídos neste pacote", type: "wandList", info: "Cada arquivo .dll é um trainer baixado pelo Wand/WeMod. Use 'Copiar' para restaurar apenas aquele no cache do Wand." }
  ];

  const state = {
    screen: "home",
    gameId: "sfb",
    gameRunning: false,
    bridgeConnected: false,
    injectError: "",
    bridge: { inGameToast: true },
    catalog: [],
    catSig: "",
    desiredByGame: { mare: { moveSpeed: 1 }, spec: {} },
    extrasFor: "",
    config: { saveMods: true, modSound: true, pinned: ["infiniteStamina", "infiniteOxygen", "speedMultiplier", "freezeTime"], hotkeys: {} },
    activeCat: "all",
    search: "",
    activeView: "mods",
    collapsed: {},
    editingHotkeyKey: null,
    inputDrafts: {}
  };

  const $ = (id) => document.getElementById(id);

  function featuredById(id) {
    return FEATURED.find((g) => g.id === id) || null;
  }

  function catalogById(id) {
    return (state.catalog || []).find((g) => g.id === id) || null;
  }

  function isSfb() {
    return state.gameId === "sfb";
  }

  function activeMods() {
    if (state.gameId === "mare") return MARE_MODS;
    if (state.gameId === "spec") return SPEC_MODS;
    if (state.gameId === "ranch") return RANCH_MODS;
    if (state.gameId === "ct2") return CT2_MODS;
    if (state.gameId === "fnr") return FNR_MODS;
    if (state.gameId === "blade") return BLADE_MODS;
    if (state.gameId === "apocalypse") return APOCALYPSE_MODS;
    if (state.gameId === "wand") return WAND_MODS;
    if (state.gameId === "sfb") return MODS;
    return [];
  }

  function desiredBag() {
    if (!state.desiredByGame[state.gameId]) state.desiredByGame[state.gameId] = {};
    return state.desiredByGame[state.gameId];
  }

  function snapshotOf(id) {
    const row = catalogById(id);
    return (row && row.snapshot) || {};
  }

  function gameConnected(id) {
    if (id === "sfb") return state.bridgeConnected;
    const row = catalogById(id);
    return !!(row && row.connected);
  }

  function canUseMods() {
    if (!activeMods().length) return false;
    if (state.gameId === "spec" && snapshotOf("spec").online) return false;
    if (state.gameId === "ranch" || state.gameId === "ct2" || state.gameId === "fnr" || state.gameId === "wand" || state.gameId === "blade" || state.gameId === "apocalypse") return true;
    return gameConnected(state.gameId);
  }

  function needGame() {
    if (canUseMods()) return true;
    const meta = featuredById(state.gameId);
    const name = meta ? meta.name : "este jogo";
    if (!activeMods().length) {
      showToast(name + " abre daqui, sem mods.");
      return false;
    }
    if (state.gameId === "spec" && snapshotOf("spec").online) {
      showToast("Mods pausados: esta partida é online.");
      return false;
    }
    showToast("Abra " + name + " para usar os mods.");
    return false;
  }

  async function sendToggle(key, value) {
    if (isSfb()) return postJson("/api/toggle", { key, value });
    if (state.gameId === "ranch" && key === "ranchAutoMoney") return postJson("/api/ranch/live-money", { kind: "auto", enabled: value });
    if (state.gameId === "ranch" && key === "ranchAutoWater") return postJson("/api/ranch/live-money", { kind: "waterAuto", enabled: value });
    if (state.gameId === "ranch" && key === "ranchFast") return postJson("/api/ranch/live-money", { kind: "fast", enabled: value });
    if (state.gameId === "ranch" && key === "ranchOneHit") return postJson("/api/ranch/live-money", { kind: "oneHit", enabled: value });
    desiredBag()[key] = value;
    return postJson("/api/web/cmd", { game: state.gameId, kind: "toggle", key, boolVal: value });
  }

  async function sendNumber(key, value) {
    if (isSfb()) return postJson("/api/number", { key, value });
    desiredBag()[key] = value;
    return postJson("/api/web/cmd", { game: state.gameId, kind: "number", key, floatVal: value });
  }

  async function sendAction(key, intVal) {
    if (state.gameId === "apocalypse") return postJson("/api/apocalypse/action", { key });
    if (state.gameId === "blade") return postJson("/api/blade/action", { key });
    if (state.gameId === "fnr" && key === "restore") return postJson("/api/fnr/action", { restore: true });
    if (state.gameId === "fnr" && key === "fnrAchievements") return postJson("/api/fnr/action", { achievements: true });
    if (state.gameId === "wand") return postJson("/api/wand/action", { action: key });
    if (state.gameId === "ct2") return postJson("/api/ct2/action", { key });
    if (isSfb()) return postJson("/api/action", { key, intVal: intVal || 0 });
    if (state.gameId === "ranch") {
      if (key === "liveAddMoney" || key === "liveAddMore" || key === "liveMaxMoney") return postJson("/api/ranch/live-money", { kind: key === "liveAddMoney" ? "add1000" : key === "liveAddMore" ? "add10000" : "max" });
      if (key === "liveScore1000" || key === "liveScore10000") return postJson("/api/ranch/live-money", { kind: key === "liveScore1000" ? "score1000" : "score10000" });
      if (key === "liveGrowPlants") return postJson("/api/ranch/live-money", { kind: "grow" });
      const res = await postJson("/api/ranch/action", { key, intVal: intVal || 0 });
      if (res && res.snapshot) {
        const row = catalogById("ranch");
        if (row) row.snapshot = res.snapshot;
      }
      return res;
    }
    return postJson("/api/web/cmd", { game: state.gameId, kind: "action", key, intVal: intVal || 0 });
  }

  function paintShell() {
    document.body.classList.toggle("is-home", state.screen === "home");
    const meta = state.screen === "home" ? null : featuredById(state.gameId);
    const steam = !meta && state.screen === "game" ? catalogById(state.gameId) : null;
    const name = state.screen === "home" ? "Início" : (meta ? meta.name : (steam ? steam.name : "Jogo"));
    $("heroTitle").textContent = name;
    $("miniTitle").textContent = state.screen === "home" ? "Início" : (meta ? meta.short : name);
    $("heroStats").textContent = state.screen === "home"
      ? "Seus jogos e a biblioteca deste PC"
      : (meta ? meta.note : "Abre pela Steam. Sem mods neste título.");
    const cover = state.gameId === "sfb" && state.screen === "game" ? "assets/cover.jpg" : "";
    $("heroCover").style.display = cover ? "" : "none";
    if (cover) $("heroCover").src = cover;
    $("miniCover").style.visibility = state.gameId === "sfb" && state.screen === "game" ? "visible" : "hidden";
    const presetName = state.gameId === "fnr" ? "VIDA E FORÇA" : state.gameId === "ct2" ? "PERFIS V5" : state.gameId === "mare" ? "MAR CALMO" : state.gameId === "spec" ? "TREINO LIVRE" : state.gameId === "ranch" ? "FAZENDA TURBINADA" : state.gameId === "wand" ? "TRAINERS DO WAND" : "FAZENDA LIVRE";
    $("presetLabel").textContent = state.screen === "home" ? "ESTANTE" : (activeMods().length ? presetName : "ABRIR");
    $("promoTitle").textContent = state.screen === "home" ? "Mega Trainer" : name;
    $("promoText").textContent = state.screen === "home"
      ? "Seus jogos com mods. Os outros só abrem daqui."
      : (meta ? meta.blurb : "Atalho para a Steam, sem alterar o jogo.");
    const worldBtn = document.querySelector('.side-item[data-view="world"]');
    if (worldBtn) worldBtn.style.display = isSfb() && state.screen === "game" ? "" : "none";
    $("modSearch").placeholder = "Buscar em " + activeMods().length + " mods";
    renderPills();
    renderPresets();
  }

  function renderPills() {
    const box = $("catPills");
    if (!box) return;
    const cats = [{ id: "all", label: "⊞ Todos" }];
    const seen = {};
    activeMods().forEach((m) => {
      if (seen[m.cat]) return;
      seen[m.cat] = true;
      const labels = { player: "Jogador", economy: "Economia", powers: "Poderes", world: "Mundo", combat: "Combate", vitals: "Sobrevivência", threat: "Tubarão", profile: "Perfil/Save", files: "Arquivos" };
      cats.push({ id: m.cat, label: labels[m.cat] || m.cat });
    });
    if (state.activeCat !== "all" && !cats.some((c) => c.id === state.activeCat)) state.activeCat = "all";
    box.innerHTML = "";
    cats.forEach((c) => {
      const b = document.createElement("button");
      b.className = "cat-pill" + (state.activeCat === c.id ? " active" : "");
      b.textContent = c.label;
      b.onclick = () => {
        state.activeCat = c.id;
        renderPills();
        renderMods();
      };
      box.appendChild(b);
    });
  }

  function renderPresets() {
    const box = $("presetStack");
    if (!box) return;
    const key = state.screen + ":" + state.gameId;
    if (state.extrasFor === key) return;
    state.extrasFor = key;
    let html = "";
    if (state.screen === "home") {
      html = `<button class="preset-btn" data-open="sfb"><div><strong>Continuar na fazenda</strong><span>Super Farming Boy, com os mods que você já usa</span></div><span>▶</span></button>
        <button class="preset-btn" data-open="mare"><div><strong>Entrar no mar</strong><span>Maré Perdida com vida, fome e tubarão</span></div><span>▶</span></button>
        <button class="preset-btn" data-open="spec"><div><strong>Treino tático</strong><span>Spec Hero contra bots, sem valer online</span></div><span>▶</span></button>`;
    } else if (state.gameId === "mare") {
      html = `<button class="preset-btn" data-preset="zen"><div><strong>Mar calmo</strong><span>Vida, fome, sede, estamina, oxigênio e tubarão manso</span></div><span>⚡</span></button>
        <button class="preset-btn" data-act="giveSupplies"><div><strong>Kit de materiais</strong><span>Madeira, plástico, folhas e fibra</span></div><span>+</span></button>`;
    } else if (state.gameId === "spec") {
      html = `<button class="preset-btn" data-preset="zen"><div><strong>Treino livre</strong><span>Vida, munição e recarga só contra bots</span></div><span>⚡</span></button>
        <button class="preset-btn" data-act="addCredits"><div><strong>+500 créditos</strong><span>Só na partida local</span></div><span>+</span></button>`;
    } else if (state.gameId === "ranch") {
      html = `<button class="preset-btn" data-act="addMoney" data-int="100000"><div><strong>+100.000 dinheiro</strong><span>Soma no perfil salvo (feche o jogo antes)</span></div><span>💰</span></button>
        <button class="preset-btn" data-act="unlockAllWeapons"><div><strong>Desbloquear armas</strong><span>Libera armas no perfil salvo</span></div><span>⚡</span></button>
        <button class="preset-btn" data-act="unlockAllModes"><div><strong>Liberar modos/recursos</strong><span>Modos, loja e recursos no perfil</span></div><span>★</span></button>`;
    } else if (state.gameId === "wand") {
      html = `<button class="preset-btn" data-wand="installAndOpen"><div><strong>Copiar trainers e abrir o Wand</strong><span>Restaura os 14 trainers e abre o app</span></div><span>⚡</span></button>
        <button class="preset-btn" data-wand="open"><div><strong>Só abrir o Wand</strong><span>Usa os trainers já instalados</span></div><span>▶</span></button>`;
    } else if (state.gameId === "fnr") {
      html = `<button class="preset-btn" data-act="fnrAchievements"><div><strong>Liberar as 20 conquistas</strong><span>Fight'N Rage na Steam (ou F12 no jogo)</span></div><span>★</span></button>
        <button class="preset-btn" data-play="1"><div><strong>Abrir pela Steam</strong><span>Aplique as alterações com o jogo fechado</span></div><span>▶</span></button>`;
    } else if (state.gameId === "ct2") {
      html = `<button class="preset-btn" data-play="1"><div><strong>Abrir Cursed Treasure 2</strong><span>Escolha o perfil com o jogo fechado</span></div><span>▶</span></button>`;
    } else if (isSfb()) {
      html = `<button class="preset-btn" data-preset="zen"><div><strong>Fazenda Sem Limites</strong><span>Estamina, O₂, sem pragas e relógio parado</span></div><span>⚡</span></button>
        <button class="preset-btn" data-preset="super"><div><strong>Superferramentas</strong><span>Liga os 11 poderes de uma vez</span></div><span>★</span></button>
        <button class="preset-btn" data-preset="rich"><div><strong>Caixa reforçado</strong><span>+10.000 moedas, madeira e ferramentas no máximo</span></div><span>💰</span></button>`;
    } else {
      html = `<button class="preset-btn" data-play="1"><div><strong>Abrir na Steam</strong><span>Este título não tem mods neste trainer</span></div><span>▶</span></button>`;
    }
    box.innerHTML = html;
    box.querySelectorAll("[data-preset]").forEach((btn) => { btn.onclick = () => applyPreset(btn.dataset.preset); });
    box.querySelectorAll("[data-act]").forEach((btn) => {
      btn.onclick = async () => {
        if (!needGame()) return;
        if (state.gameId === "ranch" && btn.dataset.act !== "openProfileFolder" && snapshotOf("ranch").running) { showToast("Feche o Battle Ranch antes de aplicar mod no save."); return; }
        const iv = btn.dataset.int ? parseInt(btn.dataset.int, 10) || 0 : (btn.dataset.act === "addCredits" ? 500 : 0);
        const res = await sendAction(btn.dataset.act, iv);
        if (res && res.ok === false) showToast(res.error || "Não deu certo.");
        else showToast("Ação enviada." + (state.gameId === "ranch" ? " Abra o jogo para ver." : ""));
      };
    });
    box.querySelectorAll("[data-wand]").forEach((btn) => {
      btn.onclick = async () => {
        const res = await postJson("/api/wand/action", { action: btn.dataset.wand });
        if (res && res.ok === false) showToast(res.error || "Não deu certo.");
        else showToast("Wand pronto!" + (res && res.copied ? ` ${res.copied} arquivo(s) copiado(s).` : ""));
      };
    });
    box.querySelectorAll("[data-open]").forEach((btn) => { btn.onclick = () => selectGame(btn.dataset.open); });
    box.querySelectorAll("[data-play]").forEach((btn) => { btn.onclick = () => playCurrent(); });
  }

  function renderGameList() {
    const list = $("gameList");
    if (!list) return;
    list.innerHTML = "";
    $("gamesCount").textContent = String(FEATURED.length);
    FEATURED.forEach((g) => {
      const b = document.createElement("button");
      const on = gameConnected(g.id) || (g.id === "sfb" && state.gameRunning);
      b.className = "game-list-item" + (state.screen === "game" && state.gameId === g.id ? " active" : "");
      b.innerHTML = `<span class="game-glyph glyph-${g.id}">${g.glyph}</span><span>${g.short}</span><i class="live-pip${on ? " on" : ""}"></i>`;
      b.onclick = () => selectGame(g.id);
      list.appendChild(b);
    });
  }

  function esc(s) {
    return String(s == null ? "" : s).replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
  }

  function renderLibrary() {
    const root = $("libraryView");
    if (!root) return;
    const q = state.search.toLowerCase();
    const steam = (state.catalog || []).filter((g) => g.kind === "steam" && (!q || String(g.name).toLowerCase().includes(q)));
    const owned = FEATURED.filter((g) => !q || g.name.toLowerCase().includes(q));
    const card = (g, kind) => {
      const on = kind === "owned" && (gameConnected(g.id) || (g.id === "sfb" && state.gameRunning));
      const label = kind === "owned" ? (on ? "Aberto" : g.blurb) : "Steam";
      return `<article class="lib-card card-${kind === "owned" ? g.id : "steam"}" data-pick="${g.id}">
        <div class="lib-art"><strong>${esc(g.name)}</strong></div>
        <div class="lib-body"><div><b>${on ? "No ar" : "Pronto"}</b><small>${esc(label)}</small></div>
        <button class="lib-open" data-launch="${g.id}" type="button">Abrir</button></div></article>`;
    };
    root.innerHTML = `<div class="lib-head"><h2>Seus jogos</h2><p>O trainer ficou uma estante. Mods nos seus jogos. O resto deste PC só abre, sem mexer na partida.</p></div>
      <div class="lib-grid">${owned.map((g) => card(g, "owned")).join("") || "<p>Nada com esse nome.</p>"}</div>
      <div class="lib-block"><h3>NESTE PC · ${steam.length}</h3><div class="lib-grid">${steam.slice(0, 48).map((g) => card(g, "steam")).join("")}</div></div>`;
    root.querySelectorAll("[data-pick]").forEach((el) => {
      el.onclick = (ev) => {
        if (ev.target && ev.target.closest && ev.target.closest("[data-launch]")) return;
        selectGame(el.dataset.pick);
      };
    });
    root.querySelectorAll("[data-launch]").forEach((btn) => {
      btn.onclick = (ev) => {
        ev.stopPropagation();
        selectGame(btn.dataset.launch);
        playCurrent();
      };
    });
  }

  function selectGame(id) {
    state.screen = "game";
    state.gameId = id;
    state.activeView = "mods";
    state.activeCat = "all";
    state.search = "";
    $("globalSearch").value = "";
    $("modSearch").value = "";
    state.extrasFor = "";
    document.querySelectorAll(".side-item").forEach((s) => s.classList.toggle("active", s.dataset.view === "mods"));
    paintShell();
    renderGameList();
    renderSecondaryView();
    renderMods();
    updateHeaderAndTelemetry();
  }

  function showToast(msg) {
    const t = $("toast");
    t.textContent = msg;
    t.classList.remove("hidden");
    clearTimeout(showToast._timer);
    showToast._timer = setTimeout(() => t.classList.add("hidden"), 2400);
  }

  async function postJson(url, payload) {
    const res = await fetch(url, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload || {})
    });
    return res.json();
  }

  function setTel(values, world, labels) {
    ["telStamina", "telOxygen", "telCoins", "telWood"].forEach((id, i) => {
      $(id).textContent = values[i] == null || values[i] === "" ? "—" : String(values[i]);
    });
    $("telWorld").textContent = world;
    document.querySelectorAll(".tel-lbl").forEach((el, i) => {
      if (labels[i]) el.textContent = labels[i];
    });
  }

  function updateHeaderAndTelemetry() {
    paintShell();
    renderGameList();
    const b = state.bridge || {};
    const connPill = $("connPill");
    const connText = $("connText");
    const liveChip = $("liveChip");
    const bridgeBadge = $("bridgeBadge");
    const btnPlay = $("btnPlayGame");
    const playLabel = $("playLabel");
    const playTri = $("playTri");

    connPill.classList.remove("running", "connected");
    btnPlay.classList.remove("connected");

    if (state.screen === "home") {
      const farmOn = state.bridgeConnected;
      if (farmOn) connPill.classList.add("connected");
      connText.textContent = farmOn ? "Fazenda conectada" : "Estante pronta";
      liveChip.textContent = farmOn ? "AO VIVO" : "INÍCIO";
      liveChip.classList.toggle("on", farmOn);
      bridgeBadge.textContent = "Vários jogos";
      playTri.textContent = "⌂";
      playLabel.textContent = "Início";
      $("statusNote").textContent = "Escolha um jogo na estante ou na lista da esquerda.";
      if (state.bridgeConnected && b.inGame) {
        setTel(
          [`${b.stamina} / ${b.maxStamina}`, `${b.oxygen} / ${b.maxOxygen}`, Number(b.coins || 0).toLocaleString("pt-BR"), Number(b.wood || 0).toLocaleString("pt-BR")],
          `Fazenda no ar · Dia ${b.day} · ${b.season}`,
          ["Estamina", "Oxigênio", "Moedas", "Madeira"]
        );
      } else {
        setTel(["—", "—", "—", "—"], "Escolha um jogo para ver os números.", ["Estamina", "Oxigênio", "Moedas", "Madeira"]);
      }
      $("chkSaveMods").checked = !!state.config.saveMods;
      return;
    }

    if (!isSfb()) {
      const snap = snapshotOf(state.gameId);
      const on = gameConnected(state.gameId);
      const meta = featuredById(state.gameId);
      if (state.gameId === "wand") {
        connText.textContent = snap.wandRunning ? "Wand aberto · trainers prontos" : `${snap.count || 0} trainers inclusos · ${snap.installed || 0} no cache`;
        liveChip.textContent = snap.wandRunning ? "AO VIVO" : "PRONTO";
        liveChip.classList.toggle("on", true);
        playTri.textContent = "▶";
        playLabel.textContent = "Abrir Wand";
        bridgeBadge.textContent = `${snap.installed || 0}/${snap.count || 0} no Wand`;
        $("statusNote").textContent = meta ? meta.note : "Trainers do Wand inclusos no pacote.";
        setTel([snap.count || 0, snap.installed || 0, snap.wandRunning ? "Sim" : "Não", "—"], "Arquivos .dll do Wand/WeMod copiados para o Treiner Mega.", ["Inclusos", "No cache", "Wand aberto", "—"]);
        $("chkSaveMods").checked = !!state.config.saveMods;
        return;
      }
      if (state.gameId === "ct2" || state.gameId === "fnr") {
        connText.textContent = on ? "Jogo aberto · feche para trocar o perfil" : "Jogo fechado · pronto para escolher o perfil";
        liveChip.textContent = on ? "ABERTO" : "FECHADO";
        liveChip.classList.toggle("on", on);
        playTri.textContent = on ? "●" : "▶";
        playLabel.textContent = on ? "Aberto" : "Jogar";
        bridgeBadge.textContent = state.gameId === "ct2" ? "Perfis locais V5" : "Trainer local v0.5";
        $("statusNote").textContent = meta.note;
      } else if (state.gameId === "ranch") {
        if (on) {
          connPill.classList.add("running");
          connText.textContent = "Jogo aberto · feche para editar o save";
          liveChip.textContent = "ABERTO";
          liveChip.classList.add("on");
          btnPlay.classList.add("connected");
          playTri.textContent = "●";
          playLabel.textContent = "Aberto";
        } else {
          connText.textContent = (snap && snap.exists) ? "Perfil encontrado · pronto para mods" : "Perfil ainda não encontrado";
          liveChip.textContent = (snap && snap.exists) ? "SAVE" : "OFFLINE";
          liveChip.classList.toggle("on", !!(snap && snap.exists));
          playTri.textContent = "▶";
          playLabel.textContent = "Jogar";
        }
        bridgeBadge.textContent = (snap && snap.profile) ? `Perfil: ${snap.profile}` : "Save local";
        $("statusNote").textContent = meta ? meta.note : "Mods por save local.";
      } else {
        if (on) {
          connPill.classList.add("connected");
          connText.textContent = snap.online ? "Online · mods pausados" : "Conectado ao jogo";
          liveChip.textContent = snap.online ? "ONLINE" : "AO VIVO";
          liveChip.classList.add("on");
          btnPlay.classList.add("connected");
          playTri.textContent = "●";
          playLabel.textContent = "Aberto";
        } else {
          connText.textContent = meta ? "Aguardando o jogo" : "Pronto para abrir";
          liveChip.textContent = "OFFLINE";
          liveChip.classList.remove("on");
          playTri.textContent = "▶";
          playLabel.textContent = "Jogar";
        }
        bridgeBadge.textContent = on ? "Ponte local" : "Ponte inativa";
        $("statusNote").textContent = meta ? meta.note : "Este jogo abre pela Steam. Sem mods neste título.";
      }
      if (state.gameId === "mare") {
        setTel(
          on && snap.inGame ? [snap.health, snap.hunger, snap.thirst, snap.oxygen] : ["—", "—", "—", "—"],
          on && snap.inGame ? `Dia ${snap.day} · ${snap.time} · ${snap.weather} · tubarão ${snap.sharkHp}` : "Entre na partida para ver os números.",
          ["Vida", "Fome", "Sede", "Oxigênio"]
        );
      } else if (state.gameId === "spec") {
        setTel(
          on && snap.inGame ? [`${snap.hp} / ${snap.maxHp}`, snap.ammo, snap.credits, snap.hero || "—"] : ["—", "—", "—", "—"],
          on && snap.inGame ? (snap.online ? "Partida online: mods desligados." : `Fase ${snap.phase || "—"} · treino local`) : "Entre no treino com bots.",
          ["Vida", "Munição", "Créditos", "Agente"]
        );
      } else if (state.gameId === "ranch") {
        const money = snap && snap.money != null ? Number(snap.money).toLocaleString("pt-BR") : "—";
        const prof = snap && snap.profile ? snap.profile : "—";
        setTel(
          [money, prof, on ? "Sim" : "Não", snap && snap.exists ? "OK" : "—"],
          on ? "Jogo aberto: feche antes de aplicar mods de save." : "Fechado: bom momento para aplicar mods no perfil salvo.",
          ["Dinheiro", "Perfil", "Jogo aberto", "Save"]
        );
      } else {
        setTel(["—", "—", "—", "—"], meta ? meta.blurb : "Sem números ao vivo neste jogo.", ["—", "—", "—", "—"]);
      }
      $("chkSaveMods").checked = !!state.config.saveMods;
      return;
    }

    if (state.bridgeConnected) {
      connPill.classList.add("connected");
      connText.textContent = b.inGame ? "Conectado · Em jogo" : "Conectado · Menu inicial";
      liveChip.textContent = b.inGame ? "AO VIVO" : "MENU";
      liveChip.classList.toggle("on", !!b.inGame);
      bridgeBadge.textContent = b.version ? `Ponte v${b.version}` : "Ponte Mono ativa";
      btnPlay.classList.add("connected");
      playTri.textContent = "●";
      playLabel.textContent = "Em Execução";
      $("statusNote").innerHTML = b.inGame
        ? "Ponte ativa dentro de <strong>SFB.exe</strong>. Todos os toggles, atalhos e avisos em tela estão ativos."
        : "<strong>SFB.exe</strong> conectado! Carregue seu save no jogo para começar a aplicar os mods.";
    } else if (state.gameRunning) {
      connPill.classList.add("running");
      connText.textContent = "SFB.exe aberto · Conectando...";
      liveChip.textContent = "CONECTANDO";
      liveChip.classList.remove("on");
      bridgeBadge.textContent = state.injectError ? "Erro na ponte" : "Injetando ponte...";
      playTri.textContent = "⚡";
      playLabel.textContent = "Conectar";
      $("statusNote").textContent = state.injectError
        ? "Aviso: " + state.injectError + " (clique na seta ▾ ao lado de Conectar para tentar de novo)."
        : "Jogo detectado! Aguardando inicialização do motor Unity para acoplar a ponte.";
    } else {
      connText.textContent = "Aguardando SFB.exe";
      liveChip.textContent = "OFFLINE";
      liveChip.classList.remove("on");
      bridgeBadge.textContent = "Ponte inativa";
      playTri.textContent = "▶";
      playLabel.textContent = "Jogar";
      $("statusNote").innerHTML = "Clique em <strong>▶ Jogar</strong> ou abra o jogo pela Steam. O trainer conecta sozinho em 2 segundos.";
    }

    setTel(
      b.inGame
        ? [`${b.stamina} / ${b.maxStamina}`, `${b.oxygen} / ${b.maxOxygen}`, Number(b.coins || 0).toLocaleString("pt-BR"), Number(b.wood || 0).toLocaleString("pt-BR")]
        : ["—", "—", "—", "—"],
      b.inGame ? `Dia ${b.day} · ${b.season} (${b.timeStage}) · ${b.weather}` : "Dia — · Estação —",
      ["Estamina", "Oxigênio", "Moedas", "Madeira"]
    );

    $("chkSaveMods").checked = !!state.config.saveMods;
  }

  function getModValue(mod) {
    if (mod.id === "modSound") return state.config.modSound !== false;
    if (state.gameId === "ranch" && mod.id === "ranchAutoMoney") return !!snapshotOf("ranch").ranchAutoMoney;
    if (state.gameId === "ranch" && mod.id === "ranchAutoWater") return !!snapshotOf("ranch").ranchAutoWater;
    if (state.gameId === "ranch" && mod.id === "ranchFast") return !!snapshotOf("ranch").ranchFast;
    if (state.gameId === "ranch" && mod.id === "ranchOneHit") return !!snapshotOf("ranch").ranchOneHit;
    if (!isSfb()) {
      const bag = desiredBag();
      const snap = snapshotOf(state.gameId);
      if (mod.type === "toggle") return !!bag[mod.id];
      if (mod.type === "stepper") {
        const v = Number(bag[mod.id]);
        return Number.isFinite(v) && v > 0 ? v : (mod.min || 1);
      }
      if (mod.type === "choices") return snap.weather || "";
      return null;
    }
    const b = state.bridge || {};
    if (mod.type === "toggle") return mod.id === "inGameToast" && b.inGameToast === undefined ? true : !!b[mod.id];
    if (mod.type === "stepper") {
      const v = Number(b[mod.id]);
      return Number.isFinite(v) && v > 0 ? v : 1.0;
    }
    return null;
  }

  function matchesFilter(mod) {
    if (state.activeCat !== "all" && mod.cat !== state.activeCat) return false;
    if (state.search) {
      const q = state.search.toLowerCase();
      if (!mod.name.toLowerCase().includes(q) && !mod.section.toLowerCase().includes(q)) return false;
    }
    return true;
  }

  function buildModRow(mod) {
    const row = document.createElement("div");
    const isPinned = (state.config.pinned || []).includes(mod.id);
    const val = getModValue(mod);
    const isActive = (mod.type === "toggle" && val === true) || (mod.type === "stepper" && Math.abs(val - 1.0) > 0.05);
    row.className = "mod-row" + (isActive ? " is-active" : "");

    const info = document.createElement("div");
    info.className = "mod-info";
    const bolt = document.createElement("span");
    bolt.className = "mod-bolt";
    bolt.textContent = "⚡";
    const name = document.createElement("span");
    name.className = "mod-name";
    name.textContent = mod.name;
    info.appendChild(bolt);
    info.appendChild(name);
    if (mod.info) {
      const dot = document.createElement("span");
      dot.className = "info-dot";
      dot.textContent = "i";
      dot.title = mod.info;
      info.appendChild(dot);
    }

    if (mod.type === "wandList") {
      row.classList.add("wand-files-row");
      const box = document.createElement("div");
      box.className = "wand-files";
      box.textContent = "Carregando trainers...";
      row.appendChild(box);
      fetch("/api/wand/trainers").then((r) => r.json()).then((data) => {
        const files = (data && data.files) || [];
        if (!files.length) { box.textContent = "Nenhum trainer encontrado na pasta trainers-wand."; return; }
        box.innerHTML = "";
        files.forEach((f) => {
          const line = document.createElement("div");
          line.className = "wand-file";
          const label = document.createElement("span");
          label.textContent = f.file.replace(/^Trainer_/, "").replace(/\.dll$/i, "") + (f.installed ? "  ✓" : "");
          label.title = f.file + " · " + Math.round((f.size || 0) / 1024) + " KB";
          const btn = document.createElement("button");
          btn.className = "act-btn";
          btn.textContent = f.installed ? "No Wand" : "Copiar";
          btn.disabled = !!f.installed;
          btn.onclick = async () => {
            const res = await postJson("/api/wand/action", { action: "installFile", file: f.file });
            if (res && res.ok === false) showToast(res.error || "Falha ao copiar.");
            else {
              showToast("Trainer copiado para o Wand.");
              btn.textContent = "No Wand";
              btn.disabled = true;
              label.textContent += "  ✓";
            }
          };
          line.append(label, btn);
          box.appendChild(line);
        });
      }).catch(() => { box.textContent = "Não foi possível carregar a lista de trainers."; });
      return row;
    }

    const ctrl = document.createElement("div");
    if (mod.type === "toggle") {
      const btn = document.createElement("button");
      btn.className = "wand-toggle" + (val ? " on" : "");
      btn.innerHTML = `<span class="wt-off">OFF</span><span class="wt-on">ON</span>`;
      btn.onclick = async () => {
        if (mod.id === "modSound") {
          const next = state.config.modSound === false;
          state.config.modSound = next;
          renderMods();
          await postJson("/api/config", { modSound: next });
          if (next) await postJson("/api/chime", {});
          showToast(next ? "Som de ativação ligado" : "Som de ativação desligado");
          return;
        }
        if (!needGame()) return;
        const next = !getModValue(mod);
        if (state.gameId === "ranch" && (mod.id === "ranchAutoMoney" || mod.id === "ranchAutoWater" || mod.id === "ranchFast" || mod.id === "ranchOneHit")) {
          const res = await sendToggle(mod.id, next);
          if (!res || res.ok === false) { showToast((res && res.error) || "Falha ao aplicar."); return; }
          snapshotOf("ranch")[mod.id] = !!res.enabled;
          renderMods();
          showToast(`${mod.name}: ${res.enabled ? "ON" : "OFF"}`);
          return;
        }
        if (isSfb()) state.bridge[mod.id] = next;
        else desiredBag()[mod.id] = next;
        renderMods();
        await sendToggle(mod.id, next);
        showToast(`${mod.name}: ${next ? "ON" : "OFF"}`);
      };
      ctrl.appendChild(btn);
    } else if (mod.type === "stepper") {
      const wrap = document.createElement("div");
      wrap.className = "stepper";
      const minus = document.createElement("button");
      minus.className = "step-btn";
      minus.textContent = "−";
      const readout = document.createElement("span");
      readout.className = "step-val";
      readout.textContent = `${mod.step >= 1 ? Math.round(val) : val.toFixed(1)}${mod.unit}`;
      const plus = document.createElement("button");
      plus.className = "step-btn";
      plus.textContent = "+";

      const updateNum = async (nextVal) => {
        if (!needGame()) return;
        const clamped = Math.max(mod.min, Math.min(mod.max, Math.round(nextVal * 10) / 10));
        if (isSfb()) state.bridge[mod.id] = clamped;
        else desiredBag()[mod.id] = clamped;
        renderMods();
        await sendNumber(mod.id, clamped);
      };
      minus.onclick = () => updateNum(getModValue(mod) - mod.step);
      plus.onclick = () => updateNum(getModValue(mod) + mod.step);
      wrap.append(minus, readout, plus);
      ctrl.appendChild(wrap);
    } else if (mod.type === "fnr") {
      const wrap = document.createElement("div");
      wrap.className = "input-action";
      const hp = document.createElement("input");
      hp.type = "number"; hp.min = "100"; hp.max = "9999"; hp.step = "1"; hp.value = "999"; hp.className = "num-input"; hp.title = "Vida";
      const power = document.createElement("input");
      power.type = "number"; power.min = "1"; power.max = "20"; power.step = "0.5"; power.value = "5"; power.className = "num-input"; power.title = "Força";
      const label = document.createElement("label"); label.textContent = "Invencível ";
      const god = document.createElement("input"); god.type = "checkbox"; label.appendChild(god);
      const hpLabel = document.createElement("label"); hpLabel.textContent = "Vida "; hpLabel.appendChild(hp);
      const powerLabel = document.createElement("label"); powerLabel.textContent = "Força × "; powerLabel.appendChild(power);
      const btn = document.createElement("button"); btn.className = "act-btn"; btn.textContent = "Aplicar";
      btn.onclick = async () => {
        const health = Number(hp.value), strength = Number(power.value);
        if (!Number.isInteger(health) || health < 100 || health > 9999 || !Number.isFinite(strength) || strength < 1 || strength > 20 || !Number.isInteger(strength * 2)) { showToast("Confira vida e força nos limites indicados."); return; }
        const res = await postJson("/api/fnr/action", { health, power: strength, god: god.checked });
        if (res && res.ok === false) showToast(res.error || "Falha ao aplicar.");
        else showToast("Configuração aplicada. Abra o jogo pela Steam.");
      };
      wrap.append(hpLabel, powerLabel, label, btn); ctrl.appendChild(wrap);
    } else if (mod.type === "action") {
      const btn = document.createElement("button");
      btn.className = "act-btn";
      btn.textContent = mod.btnLabel || "Aplicar";
      btn.onclick = async () => {
        if (!needGame()) return;
        if (state.gameId === "ranch" && !["openProfileFolder", "unlockAllTrophies", "liveAddMoney", "liveAddMore", "liveMaxMoney", "liveScore1000", "liveScore10000", "liveGrowPlants"].includes(mod.actionKey) && snapshotOf("ranch").running) { showToast("Feche o Battle Ranch antes de aplicar mod no save."); return; }
        const res = await sendAction(mod.actionKey, mod.intVal || 0);
        if (res && res.ok === false) showToast(res.error || "Falha ao aplicar.");
        else if (res && res.snapshot && res.snapshot.steamOnly) showToast("As 16 conquistas foram liberadas na Steam! Feche e abra o jogo para ver os troféus no save.");
        else if (state.gameId === "fnr" && res && res.unlocked) showToast(`As ${res.unlocked} conquistas do Fight'N Rage foram liberadas na Steam!`);
        else if (state.gameId === "apocalypse") showToast(res.message === "true" ? "Ligado" : res.message === "false" ? "Desligado" : res.message);
        else if (state.gameId === "blade") showToast(res.message === "true" ? "Ligado" : res.message === "false" ? "Desligado" : res.message === "1000" ? "+1.000 gemas" : res.message);
        else if (state.gameId === "wand") showToast(res && res.launched ? "Wand aberto!" : "Trainers copiados para o Wand!");
        else showToast(`${mod.name} executado!`);
      };
      ctrl.appendChild(btn);
    } else if (mod.type === "inputAction") {
      const wrap = document.createElement("div");
      wrap.className = "input-action";
      const inp = document.createElement("input");
      inp.type = "number";
      inp.min = "0";
      inp.className = "num-input";
      inp.value = state.inputDrafts[mod.id] ?? mod.defaultVal;
      inp.oninput = () => { state.inputDrafts[mod.id] = inp.value; };
      const btn = document.createElement("button");
      btn.className = "act-btn";
      btn.textContent = mod.btnLabel || "Definir";
      btn.onclick = async () => {
        if (!needGame()) return;
        if (state.gameId === "ranch" && snapshotOf("ranch").running) { showToast("Feche o Battle Ranch antes de aplicar mod no save."); return; }
        const v = Math.max(0, parseInt(inp.value, 10) || 0);
        const res = await sendAction(mod.actionKey, v);
        if (res && res.ok === false) showToast(res.error || "Falha ao aplicar.");
        else showToast(`${mod.name}: ${v.toLocaleString("pt-BR")}`);
      };
      wrap.append(inp, btn);
      ctrl.appendChild(wrap);
    } else if (mod.type === "choices") {
      const wrap = document.createElement("div");
      wrap.className = "choice-group";
      const curWeather = isSfb() ? ((state.bridge && state.bridge.weather) || "") : (snapshotOf(state.gameId).weather || "");
      mod.options.forEach((opt) => {
        const b = document.createElement("button");
        b.className = "choice-btn" + (curWeather === opt.match ? " active" : "");
        b.textContent = opt.label;
        b.onclick = async () => {
          if (!needGame()) return;
          await sendAction(opt.actionKey, 0);
          showToast(`Clima alterado para ${opt.match}!`);
        };
        wrap.appendChild(b);
      });
      ctrl.appendChild(wrap);
    } else if (mod.type === "season") {
      const wrap = document.createElement("div");
      wrap.className = "input-action";
      const sel = document.createElement("select");
      sel.className = "season-select";
      const curIdx = state.bridge && typeof state.bridge.seasonIndex === "number" ? state.bridge.seasonIndex : 0;
      SEASONS.forEach((s) => {
        const opt = document.createElement("option");
        opt.value = String(s.id);
        opt.textContent = s.label;
        if (s.id === curIdx) opt.selected = true;
        sel.appendChild(opt);
      });
      const btn = document.createElement("button");
      btn.className = "act-btn";
      btn.textContent = "Ir";
      btn.onclick = async () => {
        if (!needGame()) return;
        const id = parseInt(sel.value, 10) || 0;
        await sendAction("setSeason", id);
        showToast("Estação alterada!");
      };
      wrap.append(sel, btn);
      ctrl.appendChild(wrap);
    }

    const hkWrap = document.createElement("div");
    hkWrap.className = "hotkey-group";
    const hotkeys = state.config.hotkeys || {};
    if (mod.type === "stepper") {
      const upBtn = document.createElement("button");
      upBtn.className = "hotkey-badge";
      upBtn.textContent = `↑ ${hotkeys[mod.hotkeyUp] || "—"}`;
      upBtn.title = "Clique para alterar atalho de aumentar";
      upBtn.onclick = () => openHotkeyEditor(mod.hotkeyUp, `${mod.name} (Aumentar)`);

      const dnBtn = document.createElement("button");
      dnBtn.className = "hotkey-badge";
      dnBtn.textContent = `↓ ${hotkeys[mod.hotkeyDown] || "—"}`;
      dnBtn.title = "Clique para alterar atalho de diminuir";
      dnBtn.onclick = () => openHotkeyEditor(mod.hotkeyDown, `${mod.name} (Diminuir)`);
      hkWrap.append(upBtn, dnBtn);
    } else if (mod.hotkeyKey) {
      const hkBtn = document.createElement("button");
      hkBtn.className = "hotkey-badge";
      hkBtn.textContent = hotkeys[mod.hotkeyKey] || "Definir";
      hkBtn.title = "Clique para definir tecla de atalho";
      hkBtn.onclick = () => openHotkeyEditor(mod.hotkeyKey, mod.name);
      hkWrap.appendChild(hkBtn);
    }

    const pinBtn = document.createElement("button");
    pinBtn.className = "pin-btn" + (isPinned ? " pinned" : "");
    pinBtn.textContent = "📌";
    pinBtn.title = isPinned ? "Desafixar de Fixados" : "Fixar no topo";
    pinBtn.onclick = async () => {
      const pinned = new Set(state.config.pinned || []);
      if (pinned.has(mod.id)) pinned.delete(mod.id);
      else pinned.add(mod.id);
      state.config.pinned = Array.from(pinned);
      renderMods();
      await postJson("/api/config", { pinned: state.config.pinned });
    };

    row.append(info, ctrl, hkWrap, pinBtn);
    return row;
  }

  function buildSection(title, icon, modsList, sectionId) {
    if (!modsList.length) return null;
    const sec = document.createElement("section");
    sec.className = "mod-section";

    const isCollapsed = !!state.collapsed[sectionId];
    const head = document.createElement("div");
    head.className = "sec-header";

    const left = document.createElement("div");
    left.className = "sec-title";
    left.innerHTML = `<span>${icon}</span><span>${title}</span><span class="sec-count">${modsList.length}</span>`;

    const right = document.createElement("div");
    right.className = "sec-head-actions";

    if (sectionId === "Poderes & Superferramentas") {
      const btnOn = document.createElement("button");
      btnOn.className = "sec-mini-btn";
      btnOn.textContent = "Ligar Todas";
      btnOn.onclick = async (e) => {
        e.stopPropagation();
        if (!needGame()) return;
        await sendAction("toggleAllPowers", 1);
        showToast("Todas as superferramentas ligadas!");
        await pollState();
      };
      const btnOff = document.createElement("button");
      btnOff.className = "sec-mini-btn";
      btnOff.textContent = "Desligar Todas";
      btnOff.onclick = async (e) => {
        e.stopPropagation();
        if (!needGame()) return;
        await sendAction("toggleAllPowers", 0);
        showToast("Todas as superferramentas desligadas.");
        await pollState();
      };
      right.append(btnOn, btnOff);
    }

    const chev = document.createElement("span");
    chev.className = "sec-chevron";
    chev.textContent = isCollapsed ? "▾" : "▴";
    right.appendChild(chev);

    head.append(left, right);
    head.onclick = () => {
      state.collapsed[sectionId] = !isCollapsed;
      renderMods();
    };
    sec.appendChild(head);

    if (!isCollapsed) {
      const body = document.createElement("div");
      body.className = "sec-body";
      for (const m of modsList) body.appendChild(buildModRow(m));
      sec.appendChild(body);
    }
    return sec;
  }

  function renderMods() {
    // Avoid re-rendering while user is actively typing in an input inside modsContainer
    const activeEl = document.activeElement;
    if (activeEl && activeEl.classList && (activeEl.classList.contains("num-input") || activeEl.classList.contains("season-select"))) {
      return;
    }

    const container = $("modsContainer");
    container.innerHTML = "";

    const modsNow = activeMods();
    if (!modsNow.length) {
      const meta = featuredById(state.gameId);
      const steam = catalogById(state.gameId);
      container.innerHTML = `<div class="empty-mods"><h3>${esc(meta ? meta.name : (steam ? steam.name : "Jogo"))}</h3><p>${esc(meta ? meta.note : "Este jogo abre pela Steam. O trainer não altera o arquivo dele e não entra em partida contra outras pessoas.")}</p></div>`;
      return;
    }

    const filtered = modsNow.filter(matchesFilter);

    const pinnedIds = state.config.pinned || [];
    const pinnedMods = filtered.filter((m) => pinnedIds.includes(m.id));
    if (pinnedMods.length) {
      const sec = buildSection("Fixados", "📌", pinnedMods, "__pinned");
      if (sec) container.appendChild(sec);
    }

    const icons = {
      "Jogador": "👤",
      "Economia & Recursos": "💰",
      "Poderes & Superferramentas": "⚡",
      "Fazenda, Tempo & Clima": "🌱",
      "Combate & Chefes": "👾",
      "Sobrevivência": "❤",
      "Mar e Clima": "🌊",
      "Tubarão": "🦈",
      "Treino com bots": "🎯",
      "Créditos do treino": "💰"
    };

    const sectionNames = [];
    modsNow.forEach((m) => { if (!sectionNames.includes(m.section)) sectionNames.push(m.section); });
    for (const secName of sectionNames) {
      const list = filtered.filter((m) => m.section === secName);
      const sec = buildSection(secName, icons[secName] || "•", list, secName);
      if (sec) container.appendChild(sec);
    }

    if (!filtered.length) {
      container.innerHTML = `<div class="secondary-view"><p>Nenhum mod encontrado para "${state.search}".</p></div>`;
    }
  }

  function renderSecondaryView() {
    const modsEl = $("modsContainer");
    const filterEl = $("filterBar");
    const secEl = $("secondaryView");

    if (state.activeView === "mods") {
      modsEl.classList.remove("hidden");
      filterEl.classList.remove("hidden");
      secEl.classList.add("hidden");
      return;
    }

    modsEl.classList.add("hidden");
    filterEl.classList.add("hidden");
    secEl.classList.remove("hidden");

    if (state.activeView === "world") {
      secEl.innerHTML = `
        <h3>🗺 Controle Rápido de Mundo &amp; Clima</h3>
        <p style="color:#94a3b8">Altere clima, horário e plantações da fazenda com um clique.</p>
        <div class="secondary-grid">
          <div class="sec-card">
            <h4>Clima da Fazenda</h4>
            <p>Força a condição climática atual imediatamente.</p>
            <div style="display:flex;gap:6px;flex-wrap:wrap">
              <button class="act-btn" data-act="weatherClear">☀ Limpo</button>
              <button class="act-btn" data-act="weatherRain">🌧 Chuva</button>
              <button class="act-btn" data-act="weatherStorm">⛈ Tempestade</button>
            </div>
          </div>
          <div class="sec-card">
            <h4>Período do Dia</h4>
            <p>Avance para a noite, madrugada ou próximo dia.</p>
            <div style="display:flex;gap:6px;flex-wrap:wrap">
              <button class="act-btn" data-act="forceNight">🌙 Noite</button>
              <button class="act-btn" data-act="forceDeadNight">🌑 Madrugada</button>
              <button class="act-btn" data-act="skipDay">⏭ Próx. Dia</button>
            </div>
          </div>
          <div class="sec-card">
            <h4>Colheita &amp; Febre</h4>
            <p>Acelere colheitas ou ative o Fever Time na hora.</p>
            <div style="display:flex;gap:6px;flex-wrap:wrap">
              <button class="act-btn" data-act="growAllCrops">🌱 Crescer Tudo</button>
              <button class="act-btn" data-act="clearClutter">🧹 Limpar Entulho</button>
              <button class="act-btn" data-act="startFever">🔥 Fever Time</button>
            </div>
          </div>
        </div>
      `;
      secEl.querySelectorAll("[data-act]").forEach((btn) => {
        btn.onclick = async () => {
          if (!needGame()) return;
          await sendAction(btn.dataset.act, 0);
          showToast("Ação de mundo aplicada!");
        };
      });
    } else if (state.activeView === "presets") {
      secEl.innerHTML = `
        <h3>⚡ Destaques &amp; Presets</h3>
        <p style="color:#94a3b8">Combinações prontas inspiradas no Wand para ativar tudo em 1 clique.</p>
        <div class="secondary-grid">
          <div class="sec-card">
            <h4>Fazenda Sem Limites</h4>
            <p>Estamina infinita, oxigênio infinito, nunca cansar, relógio congelado e bloqueio de pragas.</p>
            <button class="act-btn" data-preset="zen">Aplicar Preset</button>
          </div>
          <div class="sec-card">
            <h4>Todas as Superferramentas</h4>
            <p>Liga todas as 11 superferramentas e poderes do jogo de uma vez.</p>
            <button class="act-btn" data-preset="super">Aplicar Preset</button>
          </div>
          <div class="sec-card">
            <h4>Velocidade &amp; Caixa</h4>
            <p>Velocidade 2.0x, Multiplicador de Moedas 5x, +10.000 moedas, +500 madeira e ferramentas no máximo.</p>
            <button class="act-btn" data-preset="rich">Aplicar Preset</button>
          </div>
        </div>
      `;
      secEl.querySelectorAll("[data-preset]").forEach((btn) => {
        btn.onclick = () => applyPreset(btn.dataset.preset);
      });
    } else {
      const hotkeys = state.config.hotkeys || {};
      const rows = Object.entries(hotkeys)
        .map(([k, v]) => `<tr><td style="padding:6px 10px;border-bottom:1px solid rgba(255,255,255,0.06)">${k}</td><td style="padding:6px 10px;border-bottom:1px solid rgba(255,255,255,0.06)"><code>${v}</code></td></tr>`)
        .join("");
      secEl.innerHTML = `
        <h3>? Atalhos Globais &amp; Diagnóstico</h3>
        <p style="color:#94a3b8">Atalhos ativos mesmo com o jogo em foco. Clique em qualquer crachá na aba Personalizar para editar.</p>
        <table style="width:100%;border-collapse:collapse;margin-top:10px">${rows}</table>
      `;
    }
  }

  async function applyPreset(name) {
    if (!needGame()) return;
    if (state.gameId === "mare" && name === "zen") {
      for (const k of ["infiniteHealth", "infiniteHunger", "infiniteThirst", "infiniteStamina", "infiniteOxygen", "calmShark"]) {
        desiredBag()[k] = true;
        await sendToggle(k, true);
      }
      showToast("Mar calmo ligado.");
      await pollState();
      return;
    }
    if (state.gameId === "spec" && name === "zen") {
      for (const k of ["infiniteHp", "infiniteAmmo", "noReload"]) {
        desiredBag()[k] = true;
        await sendToggle(k, true);
      }
      showToast("Treino livre ligado. Vale só contra bots.");
      await pollState();
      return;
    }
    if (!isSfb()) return;
    if (name === "zen") {
      for (const k of ["infiniteStamina", "infiniteOxygen", "neverTired", "freezeTime", "noCropEaters"]) {
        await postJson("/api/toggle", { key: k, value: true });
      }
      showToast("Preset Fazenda Sem Limites ativado!");
    } else if (name === "super") {
      await sendAction("toggleAllPowers", 1);
      showToast("Todas as Superferramentas ativadas!");
    } else if (name === "rich") {
      await postJson("/api/number", { key: "speedMultiplier", value: 2.0 });
      await postJson("/api/number", { key: "coinMultiplier", value: 5.0 });
      await sendAction("addCoins", 10000);
      await sendAction("addWood", 500);
      await sendAction("maxTools", 0);
      showToast("5x Moedas, +10.000 Moedas, +500 Madeira e 2.0x!");
    }
    await pollState();
  }

  function openHotkeyEditor(hotkeyKey, label) {
    state.editingHotkeyKey = hotkeyKey;
    $("hotkeyModalLabel").textContent = `Mod: ${label}. Pressione a nova tecla (ex: F1, F8, Shift+F4).`;
    $("hotkeyPreview").textContent = state.config.hotkeys?.[hotkeyKey] || "Nenhuma";
    $("hotkeyModal").classList.remove("hidden");
  }

  function closeHotkeyEditor() {
    state.editingHotkeyKey = null;
    $("hotkeyModal").classList.add("hidden");
  }

  window.addEventListener("keydown", async (e) => {
    if (!state.editingHotkeyKey) return;
    e.preventDefault();
    e.stopPropagation();
    if (e.key === "Escape") {
      closeHotkeyEditor();
      return;
    }
    if (["Shift", "Control", "Alt", "Meta"].includes(e.key)) return;

    const parts = [];
    if (e.ctrlKey) parts.push("Ctrl");
    if (e.altKey) parts.push("Alt");
    if (e.shiftKey) parts.push("Shift");
    let mainKey = e.key.length === 1 ? e.key.toUpperCase() : e.key;
    if (/^f\d+$/i.test(mainKey)) mainKey = mainKey.toUpperCase();
    parts.push(mainKey);
    const combo = parts.join("+");

    $("hotkeyPreview").textContent = combo;
    const keyName = state.editingHotkeyKey;
    state.config.hotkeys = state.config.hotkeys || {};
    state.config.hotkeys[keyName] = combo;
    await postJson("/api/config", { hotkeys: { [keyName]: combo } });
    closeHotkeyEditor();
    renderMods();
    showToast(`Atalho atualizado para ${combo}`);
  });

  async function pollState() {
    try {
      const res = await fetch("/api/state");
      const data = await res.json();
      state.gameRunning = !!data.gameRunning;
      state.bridgeConnected = !!data.bridgeConnected;
      state.injectError = data.injectError || "";
      state.bridge = data.bridge || {};
      if (data.config) state.config = data.config;
      try {
        const catRes = await fetch("/api/catalog");
        const cat = await catRes.json();
        state.catalog = cat.games || [];
        state.catalog.forEach((g) => {
          if (g.desired && (g.id === "mare" || g.id === "spec")) {
            state.desiredByGame[g.id] = Object.assign(g.id === "mare" ? { moveSpeed: 1 } : {}, g.desired);
          }
        });
      } catch { /* catálogo antigo */ }

      updateHeaderAndTelemetry();
      if (state.screen === "home") {
        const sig = (state.catalog || []).map((g) => g.id + (g.connected ? "1" : "0") + (g.running ? "1" : "0")).join("|") + state.search;
        if (sig !== state.catSig) {
          state.catSig = sig;
          renderLibrary();
        }
      } else if (state.activeView === "mods") renderMods();
    } catch {
      // ignore transient poll errors
    }
  }

  async function playCurrent() {
    const id = state.screen === "home" ? "sfb" : state.gameId;
    const meta = featuredById(id) || catalogById(id);
    const name = meta ? meta.name : "o jogo";
    if (id === "sfb" && state.bridgeConnected) return showToast("A fazenda já está conectada.");
    if (id === "sfb" && state.gameRunning) {
      await postJson("/api/inject");
      showToast("Conectando à fazenda...");
      setTimeout(pollState, 500);
      return;
    }
    await postJson("/api/launch", { id });
    showToast("Abrindo " + name + "...");
  }

  $("btnPlayGame").onclick = () => playCurrent();
  $("btnSidebarPlay").onclick = () => $("btnPlayGame").click();
  $("btnForceInject").onclick = async () => {
    await postJson("/api/inject");
    showToast("Reconectando ponte Mono...");
    setTimeout(pollState, 500);
  };
  $("btnSidebarInject").onclick = () => $("btnForceInject").click();

  $("btnResetAll").onclick = async () => {
    await postJson("/api/reset");
    showToast("Todos os mods foram resetados.");
    await pollState();
  };
  $("btnPromoReset").onclick = () => $("btnResetAll").click();
  $("btnPresetHero").onclick = () => {
    if (state.screen === "home") {
      selectGame(state.gameId && activeMods().length ? state.gameId : "sfb");
      return;
    }
    applyPreset("zen");
  };

  $("chkSaveMods").onchange = async (e) => {
    state.config.saveMods = !!e.target.checked;
    await postJson("/api/config", { saveMods: state.config.saveMods });
    showToast(state.config.saveMods ? "Salvamento automático ativado." : "Salvamento automático desativado.");
  };

  document.querySelectorAll(".cat-pill").forEach((pill) => {
    pill.onclick = () => {
      document.querySelectorAll(".cat-pill").forEach((p) => p.classList.remove("active"));
      pill.classList.add("active");
      state.activeCat = pill.dataset.cat;
      renderMods();
    };
  });

  function syncSearch(val) {
    state.search = val.trim();
    $("globalSearch").value = val;
    $("modSearch").value = val;
    if (state.screen === "home") {
      state.catSig = "";
      renderLibrary();
      return;
    }
    if (state.activeView !== "mods") {
      state.activeView = "mods";
      document.querySelectorAll(".side-item").forEach((s) => s.classList.toggle("active", s.dataset.view === "mods"));
      renderSecondaryView();
    }
    renderMods();
  }
  $("globalSearch").addEventListener("input", (e) => syncSearch(e.target.value));
  $("modSearch").addEventListener("input", (e) => syncSearch(e.target.value));

  document.querySelectorAll(".side-item").forEach((item) => {
    item.onclick = () => {
      document.querySelectorAll(".side-item").forEach((s) => s.classList.remove("active"));
      item.classList.add("active");
      state.activeView = item.dataset.view;
      renderSecondaryView();
    };
  });

  $("btnHome").onclick = () => {
    state.screen = "home";
    state.search = "";
    $("globalSearch").value = "";
    state.extrasFor = "";
    state.catSig = "";
    document.querySelectorAll(".side-item").forEach((s) => s.classList.remove("active"));
    paintShell();
    renderGameList();
    renderLibrary();
    updateHeaderAndTelemetry();
  };

  document.querySelectorAll("#presetStack .preset-btn").forEach((btn) => {
    if (btn.dataset.preset) btn.onclick = () => applyPreset(btn.dataset.preset);
  });

  $("btnOpenHelp").onclick = () => $("helpModal").classList.remove("hidden");
  $("btnCloseHelp").onclick = () => $("helpModal").classList.add("hidden");
  $("btnCancelHotkey").onclick = closeHotkeyEditor;
  $("btnClearHotkey").onclick = async () => {
    if (!state.editingHotkeyKey) return;
    const k = state.editingHotkeyKey;
    state.config.hotkeys[k] = "";
    await postJson("/api/config", { hotkeys: { [k]: "" } });
    closeHotkeyEditor();
    renderMods();
    showToast("Atalho removido.");
  };

  paintShell();
  renderGameList();
  renderLibrary();
  updateHeaderAndTelemetry();
  pollState();
  setInterval(pollState, 600);
})();
