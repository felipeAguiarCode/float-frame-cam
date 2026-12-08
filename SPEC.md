# Float Frame Cam | Product & Engineering Specification

| Field | Value |
|---|---|
| Version | 1.1 |
| Status | Ready for implementation; Windows hardware validation required |
| Platform | Windows 11 x64 |
| Product | Floating webcam player |
| Implementation | C# / .NET 10 LTS / WPF |
| Language | Specification in pt-BR; source code in English; UI in pt-BR |
| Reference | https://github.com/maykbrito/mini-video-me |
| Project name | Float Frame Cam |
| Code identifier / executable | FloatFrameCam / FloatFrameCam.exe |
| Release output | `dist/` at repository root |
| Date | 2026-12-05 |

> Revisão 1.1: nome oficial Float Frame Cam; arquitetura organizada por responsabilidade; publicação obrigatória em `dist/` na raiz. Os requisitos funcionais e visuais da versão anterior permanecem.

> Documento normativo para implementação por Codex. Os termos MUST (obrigatório), SHOULD (recomendado) e MAY (opcional) definem a prioridade. Em caso de conflito, os requisitos MUST e os critérios de aceite prevalecem. Não tratar exemplos de classes como obrigação de reproduzir exatamente a API quando uma implementação menor cumprir o contrato.

## 1. Product Context

### 1.1 Vision

Construir uma aplicação desktop nativa, compacta e offline que exibe a própria webcam em uma janela flutuante, sem decoração do sistema, para uso durante aulas, apresentações, gravação de tela, programação ao vivo e reuniões. O usuário deve poder mover a câmera livremente e alterar a aparência sem sair de sua atividade principal.

O projeto Mini Video Me serve de inspiração de produto, não de base de código. O README consultado descreve webcam para gravações, formatos, temas, zoom e atalhos. A implementação proposta é original e restrita a Windows. A referência visual enviada pelo solicitante mostra uma câmera em recorte vertical com cantos arredondados e halo verde ao redor, sem controles sobre a imagem. Reproduzir o princípio visual, não a fotografia, nem a identidade visual de terceiros.

### 1.2 Goals

- Mostrar vídeo local ao vivo de uma webcam física ou virtual compatível.
- Ter apenas o vídeo e seus efeitos visuais na superfície principal.
- Arrastar com o botão esquerdo; abrir menu contextual com o direito.
- Permitir retângulo arredondado, círculo e quadrado, além de sombra e borda configuráveis com neon.
- Priorizar operação estável, baixa latência, consumo moderado e configuração persistente.
- Funcionar sem login, internet, serviço remoto ou permissão de administrador para uso normal.

### 1.3 Non-goals (v1)

Não implementar gravador de vídeo/áudio, captura de tela, streaming, câmera virtual de saída, remoção de fundo, reconhecimento facial, filtros de IA, overlays de texto, plugins, sincronização em nuvem, perfis múltiplos, auto-update, hotkeys globais, inicialização automática, macOS/Linux, suporte ARM64 ou loja online. Compatibilidade com webcam virtual de entrada é best effort, conforme a API e o driver. Não tentar contornar DRM, telas protegidas ou permissões do Windows.

### 1.4 Personas and User Stories

| ID | Story |
|---|---|
| US-01 | Como criador, quero ver minha webcam acima do editor e do navegador durante gravações. |
| US-02 | Como apresentador, quero arrastar a janela para qualquer monitor sem controles visíveis. |
| US-03 | Como usuário, quero abrir configurações pelo botão direito, sem poluir o vídeo. |
| US-04 | Como criador, quero escolher formato, cor, sombra, borda e neon para combinar com a apresentação. |
| US-05 | Como usuário com várias câmeras, quero selecionar uma delas e espelhar ou reenquadrar a imagem. |
| US-06 | Como usuário recorrente, quero restaurar a aparência e posição anteriores ao abrir o aplicativo. |
| US-07 | Como usuário, quero ocultar ou pausar a câmera com certeza de que o aplicativo liberou a captura. |
| US-08 | Como usuário, quero recuperar a janela pelo ícone da bandeja quando ela estiver oculta. |

## 2. Product Scope and Functional Requirements

| ID | Requirement | Priority |
|---|---|---|
| FR-01 | Exibir ao vivo uma única fonte de vídeo em janela WPF transparente, sem barra de título, chrome ou barra de controles. | MUST |
| FR-02 | Manter player sempre no topo por padrão; permitir desligar essa opção. Não prometer sobreposição a fullscreen exclusivo, UAC ou desktop seguro. | MUST |
| FR-03 | Mover o player pressionando e arrastando o botão esquerdo em sua superfície visível; clique simples não abre configurações. | MUST |
| FR-04 | Clique direito sobre a imagem abre menu contextual flutuante próximo ao cursor. | MUST |
| FR-05 | Menu contém Configurações, Pausar/Retomar câmera, Sempre no topo, Ocultar player e Sair, com estados coerentes. | MUST |
| FR-06 | Configurações em janela separada, com atualização imediata do player. Uma instância apenas, sem interromper a captura para alterações de aparência. | MUST |
| FR-07 | Suportar RoundedRectangle, Circle e Square com recorte real, sem distorção de vídeo ou fundo retangular visível. | MUST |
| FR-08 | Configurar sombra independentemente da borda: ligada/desligada, cor, intensidade, desfoque e posição horizontal e vertical. | MUST |
| FR-09 | Configurar borda: ligada/desligada, cor RGB e espessura. | MUST |
| FR-10 | Configurar neon: ligado/desligado, cor derivada da borda, intensidade e raio de halo. Neon efetivo somente quando a borda está ativa. | MUST |
| FR-11 | Configurar tamanho da área de câmera, proporção retangular, raio dos cantos, espelhamento e zoom digital. | MUST |
| FR-12 | Enumerar e escolher fontes de câmera de cor; mostrar erro acionável se ausente, indisponível, desconectada ou bloqueada. | MUST |
| FR-13 | Persistir configurações e posição localmente; recuperar preferências após reinício. | MUST |
| FR-14 | Restaurar defaults mediante confirmação; não mudar estado de privacidade (pausado/oculto) nem reativar câmera durante reset. | MUST |
| FR-15 | Ícone na bandeja do sistema com Mostrar/Ocultar, Pausar/Retomar, Configurações e Sair. | MUST |
| FR-16 | Janela de player ausente da taskbar; configurações podem aparecer nela. Encerrar configurações não encerra o player. | MUST |
| FR-17 | Ocultar, pausar e sair encerram a sessão de captura; mostrar novamente retoma apenas se a pausa manual não estiver ativa. | MUST |
| FR-18 | Tratar perda de dispositivo, troca de câmera, bloqueio da sessão e encerramento sem travar a interface ou acumular recursos. | MUST |
| FR-19 | Garantir instância única por sessão do Windows; tentativa de abrir novamente mostra o player existente sem remover pausa manual. | MUST |
| FR-20 | Manter posição utilizável em múltiplos monitores, inclusive DPI misto, coordenadas negativas e desconexão de tela. | MUST |
| FR-21 | Permitir reenquadramento horizontal/vertical com controles quando zoom/corte possibilitarem movimento. | SHOULD |
| FR-22 | Atalhos locais configuráveis para ações do player e cenas. Shift+F10, tecla de menu e Escape são fixos. Ctrl+roda redimensiona o player por padrão. | MUST |
| FR-23 | Exibir resolução negociada e estado da câmera, apenas nas configurações. | SHOULD |
| FR-24 | Salvar e aplicar cenas com fonte, resolução, enquadramento, aparência e janela. Disponibilizar a ação de salvar em todas as abas. Aplicar uma cena preserva a pausa e a visibilidade atuais. | MUST |
| FR-25 | Alternar entre tela inteira e modo flutuante com duplo clique esquerdo no player. Animar a expansão e a redução da mesma imagem ao vivo, mantendo a sessão de captura. Em tela inteira, ocupar o monitor e exibir o quadro completo da fonte na proporção e resolução negociadas, respeitando Espelhar imagem e os ajustes da aba Câmera, com faixas pretas quando necessário. Suspender zoom, pan, forma, efeitos da borda e sombra, perspectiva 3D, LUTs e filtros até voltar ao modo flutuante. | MUST |
| FR-26 | Permitir editar o raio de todos os cantos, de um lado ou de um canto individualmente no retângulo e no quadrado. | MUST |
| FR-27 | Oferecer perspectiva 3D opcional no player flutuante, com inclinação, rotação e profundidade persistentes por cena. | MUST |
| FR-28 | Oferecer seleção de forma em uma lista suspensa. O Retângulo customizado permite ajustar altura e largura de forma independente. | MUST |
| FR-29 | Exportar as configurações em JSON e importar um arquivo válido mediante confirmação. Incluir aparência, câmera com os quinze ajustes de imagem, configurações do avatar, janela, cenas, atalhos e LUTs importados. Cenas guardam seus próprios valores dos ajustes de câmera. Preservar a pausa da máquina que recebe o arquivo. | MUST |
| FR-30 | Aplicar LUTs ao vivo no player flutuante, com presets, importação local de .cube 3D e intensidade independente em uma aba LUTs. Preservar LUTs importados no perfil e nas cenas que os referenciam. | MUST |
| FR-31 | Oferecer uma aba Filtros com galeria de prévias, Fisheye, Golden Hour, Noir P&B e opção Original. Aplicar a intensidade ao vivo, inclusive em combinação com um LUT, sem reiniciar a captura. | MUST |
| FR-32 | Oferecer uma borda personalizada e predefinições com brilho. Todas as predefinições fazem o gradiente e o brilho girarem no contorno por padrão. A opção Animar borda pausa ou retoma o giro. Preservar a cor e o neon personalizados ao alternar estilos e salvar o estilo e a opção de animação no perfil e nas cenas. | MUST |
| FR-33 | Oferecer quinze controles de imagem na aba Câmera. Aplicar os ajustes ao preview flutuante, durante a transição e em tela inteira sem reiniciar a captura. Combiná-los com LUTs e filtros no modo flutuante e persistir seus valores no perfil e nas cenas. Duplo clique restaura um controle e Redefinir todos restaura os quinze. | MUST |
| FR-34 | Oferecer Avatar como fonte alternativa à webcam. Aceitar foto fixa ou coleção de PNG, JPEG e GIF animado, do computador ou de uma URL HTTP(S) direta. Guardar as imagens localmente. Em coleção, sortear cada imagem sem repetição imediata quando houver outra disponível, com intervalo fixo ou sorteado entre dois limites. | MUST |

## 3. UX and Interaction Design

### 3.1 Screens

| Surface | Purpose | Rules |
|---|---|---|
| OverlayWindow | Vídeo e efeitos | Sem chrome; transparente fora do recorte e efeitos; sem texto ou ícones durante captura normal. |
| ContextMenu | Ações rápidas | Menu compacto; ancorado no cursor; fecha ao selecionar, clicar fora ou pressionar Esc. |
| SettingsWindow | Configuração | Janela independente, escura e rolável, com barra de título própria. Ajustes aplicados na hora. |
| Tray | Recuperação e encerramento | Ícone residente enquanto o processo estiver ativo, inclusive com player oculto. |

### 3.2 Player

- Primeira abertura: canto inferior direito da área útil do monitor primário, com margem visual de 24 DIP; player retangular vertical, 256 x 320 DIP, sombra suave verde, sem borda.
- A área ativa do vídeo não inclui a margem de efeitos. Não iniciar arraste quando um menu está aberto ou em cliques com botão direito.
- Pressionar e mover além do limiar de drag do sistema; preservar deslocamento inicial do cursor. Implementar com DragMove ou comportamento de arraste que respeite captura de mouse/DPI. Liberar captura no término/cancelamento. Não reposicionar a janela ao clicar com o direito.
- Duplo clique esquerdo na superfície do player alterna entre a janela flutuante e a tela inteira. Esc no player também devolve a janela ao modo flutuante.
- Depois de soltar, limitar o corpo visível do player à área útil do monitor selecionado. Ao arrastar, permitir cruzar monitores sem saltos. Efeitos podem ocupar a margem externa sem alterar o centro do vídeo.
- Tamanho configurado por slider (lado maior) e, se FR-22 completo, Ctrl+roda em incrementos de 16 DIP. Sem alças permanentes de resize; não confundir resize com arraste.
- Janela de configurações deve abrir em área útil do monitor do player, em posição adjacente quando possível. Evitar ficar atrás do player (usar propriedade de owner/Z-order compatível, sem bloquear captura). Trazer configurações já abertas para frente.
- Em pausa ou erro, substituir o vídeo por fundo escuro dentro do formato, ícone simples, rótulo e opção de retomar/tentar novamente quando cabível. Não manter um frame antigo congelado sugerindo vídeo ao vivo.

### 3.3 Context menu

```text
+----------------------------+
| Configuracoes              |
| Pausar camera              |  (ou Retomar camera)
| Sempre no topo          ✓  |
| Ocultar player             |
|----------------------------|
| Sair                       |
+----------------------------+
```

Rótulos finais devem usar acentuação em pt-BR. A opção Sempre no topo usa checkmark. Sair encerra o processo e libera a câmera; não apenas oculta. Pausa e visibilidade são conceitos separados. No tray, Ocultar alterna para Mostrar quando necessário. Menu acessível por teclado quando player estiver focado e via bandeja quando oculto.

### 3.4 Settings layout

Janela inicialmente com 520 × 710 DIP, adaptada à área útil, com rolagem quando necessário. A página inicial tem três grupos com espaçamento entre eles. O primeiro reúne Câmera, Avatar e Formato. O segundo reúne Efeitos, 3D, LUTs e Filtros. O terceiro reúne Janela, Cenas, Atalhos e Importar e exportar. Cada página tem navegação de volta para a lista. O rodapé oferece Adicionar à cena.

Importar e exportar usa os seletores de arquivos do Windows. A importação valida o JSON antes de pedir a substituição dos ajustes. A configuração só é aplicada após gravar o perfil local. Quando uma câmera indicada no arquivo estiver ausente, a importação usa a preferência local para essa câmera. A janela reaproveita a área útil local se o monitor registrado no arquivo estiver ausente.

A barra superior substitui a moldura do sistema e oferece controles de minimizar, maximizar, restaurar e fechar. A janela pode ser movida pela barra e redimensionada pelas bordas.

Câmera reúne fonte, resolução e ajustes de imagem. Luz inclui exposição, luminosidade, altas luzes, sombras, contraste, brilho e ponto preto. Cor inclui saturação, brilho da cor, calidez e tonalidade. Detalhe e vinheta inclui nitidez, definição, redução de ruídos e vinheta. Duplo clique sobre um slider volta o valor para zero. Redefinir todos afeta somente os ajustes de imagem desta seção.

Avatar oferece Webcam, Foto fixa ou Coleção aleatória. A lista permite selecionar e remover uma imagem. A importação do PC permite selecionar vários arquivos. O botão Baixar e adicionar baixa somente a URL fornecida pelo usuário. A reprodução usa a cópia local, inclusive para GIFs. O modo Avatar libera a webcam e tem pausa própria durante a execução. Voltar para Webcam respeita a pausa já registrada da câmera. Ocultar, bloquear ou suspender o Windows interrompe a reprodução do avatar.

Formato reúne a lista de formas, as dimensões, os cantos, o enquadramento e a tela inteira. O Retângulo customizado libera os sliders de altura e largura.

LUTs reúne os presets, a intensidade e a biblioteca local de arquivos `.cube` 3D. Filtros oferece uma galeria com miniaturas sobre a mesma imagem de referência e um slider de intensidade. Os ajustes atuam sobre o mesmo vídeo ao vivo na janela flutuante e desaparecem durante a expansão para tela inteira.

Proporção e raio ficam desabilitados conforme a forma escolhida. Controles de sombra ficam desabilitados com sombra OFF. Em Efeitos, a seção Borda e neon oferece Personalizada e quatorze predefinições. Ao desmarcar Animar borda, o gradiente e o brilho param no ângulo atual. A espessura é compartilhada entre os estilos. A cor e os controles de neon aparecem em Personalizada. Borda OFF desabilita seus controles e o neon, preservando valores. Neon OFF desabilita apenas os parâmetros de halo da borda personalizada. A prévia usa a captura do player ao vivo. Quando o player está oculto, os ajustes visuais ficam armazenados sem iniciar captura. Alterações válidas aplicam imediatamente, persistem com debounce e são mantidas ao fechar a janela. Restaurar padrões exige confirmação.

### 3.5 Design tokens

| Token | Value |
|---|---|
| Surface | #0D0D10 |
| SurfaceElevated | #202024 |
| TextPrimary | #F4F5F6 |
| TextSecondary | #BFC0CB |
| Accent (settings only) | #79BDFF |
| Divider | #37373D |
| FocusOutline | #7DE3C4 |
| Error | #FF8585 |
| Typography | Segoe UI / sistema |
| Body size | 13–15 DIP |
| Title | 32 DIP semibold |
| Space scale | 4 / 8 / 12 / 16 / 24 DIP |
| Settings control radius | 8 DIP |
| Settings card radius | 13 DIP |

Estados de foco, hover, pressed, disabled e checked explícitos; contraste WCAG 2.1 AA como meta para textos e controles normais; teclado e automação de acessibilidade (AutomationProperties.Name). Não usar somente cor para comunicar estado. Preferir tema WPF simples com ResourceDictionary, sem dependência de biblioteca visual. A rotação das predefinições exige que Animar borda e as animações do Windows estejam ligadas e que o player flutuante esteja visível.

### 3.6 Shapes and visual effects

| Shape | Geometry | Constraints |
|---|---|---|
| RoundedRectangle | Caminho com raio por canto | Aspecto escolhido. O raio efetivo tem como limite metade do menor lado. |
| CustomRectangle | Caminho com raio por canto | Altura e largura de 120 a 640 DIP, ajustadas à área útil do monitor. |
| Circle | EllipseGeometry | Largura igual à altura e raio igual à metade do diâmetro. |
| Square | Caminho com raio por canto | Largura igual à altura, com cantos retos por padrão. |
| Oval | EllipseGeometry | Aspecto escolhido. |
| Capsule | Retângulo arredondado | Aspecto escolhido e raio igual à metade do menor lado. |
| Hexagon / Diamond | Caminho poligonal | Aspecto escolhido. |

No modo flutuante, o vídeo preenche a área da forma preservando a proporção e usa recorte por geometria. Espelho, zoom digital e pan são aplicados ao vídeo dentro da região válida. Quando forma ou tamanho mudam, preservar o centro do conteúdo quando possível e ajustar ao monitor. Alterações de aparência dispensam novo início da captura.

Em tela inteira, a janela cobre o monitor. O vídeo usa a resolução da fonte negociada pelo Windows, com escala uniforme para exibir o quadro inteiro e faixas pretas quando as proporções diferem. Espelhar imagem e os ajustes de imagem da aba Câmera se aplicam aos dois modos. A vinheta acompanha a área visível da imagem. A tela inteira suspende zoom, pan, recorte por forma, borda, sombra, neon e perspectiva 3D. Ao sair, os ajustes da janela flutuante voltam.

A transição anima durante 280 ms a posição, a escala do quadro e o recorte da mesma superfície de vídeo. Os efeitos e a perspectiva acompanham a transição. A câmera segue entregando frames pelo mesmo reader nativo. A qualidade nativa permanece durante a transição e a resolução flutuante volta ao concluir a redução. O app aplica a resolução durante a cópia do frame e segue a preferência de animações do Windows.

Ordem visual, de trás para frente:

```text
Transparent window root (reserved effect margin)
  Shadow silhouette (optional, adjustable position)
  Neon halo silhouette / stroke (optional)
  Clipped video surface or placeholder
  Crisp border stroke (optional, entirely inside shape)
```

Sombra é uma silhueta colorida atrás da forma, com desfoque e deslocamento configuráveis. A posição padrão é centralizada. Neon acompanha a borda, com núcleo nítido e halo difuso. Renderizar efeitos em elementos independentes do bitmap de vídeo para evitar aplicar blur à imagem a cada frame. O traço interno acompanha a geometria sem alterar o tamanho externo. Nas predefinições, o gradiente angular gira no traço e no halo, enquanto o contorno acompanha o formato selecionado.

Reservar margem transparente para o maior efeito habilitado, incluindo o deslocamento da sombra. Ajustar `Left/Top` para manter o corpo no lugar quando a margem muda. Pixels totalmente transparentes fora da forma não devem capturar cliques quando possível; pixels semitransparentes do halo podem interceptar input dependendo da composição WPF/Win32. Não prometer click-through integral entre processos; verificar manualmente e não adicionar click-through global que impossibilite menu/drag. Efeitos desligados precisam sumir de verdade.

## 4. Settings Contract

Dimensões em DIP (device-independent pixels), cores sRGB em `#RRGGBB`, números de intensidade em intervalo normalizado, zoom como fator. Usar enum serializado como string em camelCase e propriedades JSON camelCase. Valores são propostas normativas para v1.

| Key | Type | Default | Range / rules |
|---|---|---|---|
| schemaVersion | int | 1 | Versão do arquivo |
| appearance.shape | enum | roundedRectangle | roundedRectangle / circle / square / oval / capsule / hexagon / diamond / customRectangle |
| appearance.size | double | 320 | 120–640 DIP, lado maior |
| appearance.customWidth / customHeight | double | 320 / 240 | Dimensões independentes de 120 a 640 DIP no Retângulo customizado. |
| appearance.rectangleAspect | enum | portrait4x5 | portrait4x5 / portrait3x4 / landscape4x3 / landscape16x9 / portrait9x16 / landscape16x10 / landscape21x9 |
| appearance.cornerRadius | double | 16 | 0–64 DIP; efetivo até metade do menor lado |
| appearance.rectangleCorners / squareCorners | object | raio legado / zero | Raios por canto, independentes por forma. |
| appearance.perspective | object | disabled | Inclinação horizontal e vertical, rotação e profundidade. |
| appearance.shadow.enabled | bool | true | — |
| appearance.shadow.color | string | #52C6A2 | RGB válido |
| appearance.shadow.opacity | double | 0.65 | 0–1 |
| appearance.shadow.blurRadius | double | 24 | 0–48 DIP |
| appearance.shadow.offsetX / offsetY | double | 0 / 0 | −64 a 64 DIP. Valores positivos movem a sombra para a direita ou para baixo. |
| appearance.border.enabled | bool | false | — |
| appearance.border.preset | enum | custom | custom / instagramStories / aurora / sunset / closeFriends / brilliantWhite / cyberpunk / gold / ice / ruby / ocean / amethyst / flame / rainbow / copper |
| appearance.border.animatePreset | bool | true | Controla o giro do gradiente das predefinições. |
| appearance.border.color | string | #00CAFD | RGB válido |
| appearance.border.thickness | double | 3 | 1–12 DIP quando enabled |
| appearance.border.neon.enabled | bool | false | efetivo somente com border.enabled |
| appearance.border.neon.opacity | double | 0.75 | 0–1 |
| appearance.border.neon.blurRadius | double | 16 | 0–48 DIP |
| camera.deviceKey | string/null | null | Identificador da fonte; não usar índice |
| camera.mirror | bool | true | Apenas preview |
| camera.zoom | double | 1 | 1–3, passo 0.05 |
| camera.panX / panY | double | 0 | -1–1 normalizado (SHOULD); limitar conforme crop |
| camera.previewResolutions | object | {} | Mapa de resoluções solicitadas por fonte. Chave ausente usa a resolução negociada. |
| camera.looks | object | LUT e filtro desativados, intensidades 1 | `lut`, `importedLutId`, `lutIntensity`, `filter` e `filterIntensity`. As intensidades vão de 0 a 1. |
| camera.adjustments | object | valores em zero | `exposure`, `luminosity`, `highlights`, `shadows`, `contrast`, `brightness`, `blackPoint`, `saturation`, `vibrance`, `warmth` e `tint` vão de −100 a 100. `sharpness`, `definition`, `noiseReduction` e `vignette` vão de 0 a 100. |
| avatar | object | webcam, lista vazia, 10 s fixos, 5 a 20 s aleatórios | `mode`, `timing`, `fixedSeconds`, `minimumRandomSeconds`, `maximumRandomSeconds`, `selectedImageId` e `images`. Aceita até 40 imagens por coleção, arquivos de até 32 MiB e intervalos de 1 a 3600 segundos. |
| window.alwaysOnTop | bool | true | — |
| window.position | object/null | null | monitorKey + x/y normalizados, ver seção 7 |
| window.fullscreenSquare | bool | false | Chave histórica do modo tela inteira com o quadro completo da fonte. |
| privacy.manuallyPaused | bool | false | Preservar após reinício, se pausa foi acionada pelo usuário |
| shortcuts | object | bindings vazio, resize ctrl | Combinações locais por ação. Valor null desativa uma ação configurável. |
| scenes | array | [] | Cada cena contém id, nome, atalho opcional e um snapshot de aparência, câmera e janela. |
| importedLuts | array | [] | Até 12 tabelas 3D com 2–65 pontos por eixo. Entradas contêm id, nome, dimensão, domínio RGB e amostras RGB codificadas em Base64. |

Exemplo completo de `settings.json`:

```json
{
  "schemaVersion": 1,
  "appearance": {
    "shape": "roundedRectangle",
    "size": 320,
    "customWidth": 320,
    "customHeight": 240,
    "rectangleAspect": "portrait4x5",
    "cornerRadius": 16,
    "shadow": {
      "enabled": true,
      "color": "#52C6A2",
      "opacity": 0.65,
      "blurRadius": 24,
      "offsetX": 0,
      "offsetY": 0
    },
    "border": {
      "enabled": false,
      "preset": "custom",
      "animatePreset": true,
      "color": "#00CAFD",
      "thickness": 3,
      "neon": {
        "enabled": false,
        "opacity": 0.75,
        "blurRadius": 16
      }
    }
  },
  "camera": {
    "deviceKey": null,
    "mirror": true,
    "zoom": 1.0,
    "panX": 0.0,
    "panY": 0.0,
    "previewResolutions": {},
    "adjustments": {},
    "looks": {
      "lut": "none",
      "importedLutId": null,
      "lutIntensity": 1,
      "filter": "none",
      "filterIntensity": 1
    }
  },
  "avatar": {
    "mode": "camera",
    "timing": "fixed",
    "fixedSeconds": 10,
    "minimumRandomSeconds": 5,
    "maximumRandomSeconds": 20,
    "selectedImageId": null,
    "images": []
  },
  "window": {
    "alwaysOnTop": true,
    "position": null,
    "fullscreenSquare": false
  },
  "privacy": {
    "manuallyPaused": false
  },
  "shortcuts": {
    "bindings": {},
    "resize": "ctrl"
  },
  "scenes": [],
  "importedLuts": []
}
```

### Validation and persistence

- Preferências em `%LOCALAPPDATA%\FloatFrameCam\settings.json`. Logs em `logs/` quando necessários. Imagens do avatar em `avatars/`. O JSON exporta a coleção por referência. Imagens ausentes exibem um aviso ou são ignoradas na coleção, mantendo a fonte como Avatar.
- Validar cada campo, rejeitar NaN/infinito, aplicar defaults para ausentes/inválidos e limitar valores numéricos ao range. Hex inválido não deve alterar valor válido durante edição; comunicar erro. Picker e entrada hex devem refletir o mesmo valor.
- Carregar antes de mostrar janela; se arquivo inexistente, usar defaults. Se corrompido, mover/copy para `settings.corrupt-<timestamp>.json` quando possível, carregar defaults seguros com câmera inicialmente pausada, informar em configurações e recriar somente quando possível. Versão futura desconhecida: preservar arquivo, não sobrescrever, entrar em defaults seguros com pausa e apresentar erro/aviso; só substituir mediante ação explícita de reset.
- Persistir mudanças válidas com debounce de 300 ms, salvando em arquivo temporário no mesmo volume e substituindo por `File.Replace` se destino existente ou rename se novo. Serializar gravações e capturar IO errors; manter último estado em memória e informar falha sem crash. Finalizar gravação pendente em saída normal, com timeout documentado.
- Salvar posição ao fim do arraste ou após mudança de monitor/tamanho; nunca escrever a cada frame. Pausa manual deve persistir imediatamente (não esperar debounce) e ser tratada como estado sensível: se salvar falhar, avisar que a pausa pode não sobreviver a reinício. Na inicialização, app visível por padrão; estado oculto temporário não persiste. Reset da aparência não reativa captura, não altera fonte selecionada, nem pausa, nem posição; reset deve ser rotulado para indicar alcance (restaura aparência, tamanho, zoom/mirror/pan e alwaysOnTop; preserva fonte/posição/pausa). Ajustar posição se o novo tamanho exigir.

## 5. Technical Stack and Architecture

### 5.1 Stack decisions

| Component | Decision |
|---|---|
| Runtime | .NET 10 LTS, último patch estável compatível disponível no ambiente; fixar SDK 10.0.x real em global.json e usar versões explícitas. |
| GUI | WPF, C#, XAML, `UseWPF=true`, WinExe, `net10.0-windows10.0.22621.0`. |
| OS | Windows 11 x64 em versões com suporte Microsoft. Windows 10 LTSC pode ser avaliado depois; não é meta de suporte. |
| Camera | WinRT `Windows.Media.Capture.MediaCapture`, `MediaFrameSourceGroup`, `MediaFrameReader` via TFM Windows. Sem OpenCV/Electron/WebView2 por padrão. |
| Render | WPF `WriteableBitmap`, `Image`, geometria e transforms; primeiro validar throughput real. |
| MVVM | `CommunityToolkit.Mvvm` (ObservableObject, RelayCommand, AsyncRelayCommand); sem DI container obrigatório. |
| Tray | `System.Windows.Forms.NotifyIcon` (`UseWindowsForms=true` apenas para interop), ou implementação Win32 equivalente se necessária. |
| Persistence | `System.Text.Json`, `System.IO`. |
| Tests | xUnit, Microsoft.NET.Test.Sdk, coverlet se disponível. |
| Packaging | Publish self-contained win-x64 diretamente em `dist/` na raiz; script Inno Setup com saída também em `dist/` quando compilado. |

Usar `SupportedOSPlatformVersion` coerente com alvo Windows 11 (mínimo de API escolhido no projeto, sem prometer versões de OS fora de suporte), PerMonitorV2 no manifesto, nullable enable e warnings de projeto tratados. Dependências devem ser estáveis, com versões fixas e lock file de restore; não usar pacotes de câmera nativos de terceiros sem ADR justificando falha comprovada da abordagem WinRT.

### 5.2 Architecture principles

Arquitetura minimalista organizada por responsabilidade, com apenas dois projetos de produção e um projeto de testes. Não criar projetos separados de Application, Domain, Infrastructure ou Presentation. Não introduzir CQRS, event bus, banco de dados, servidor web, containers de DI obrigatórios, repositórios genéricos, factories especulativas ou singleton global mutável.

- `FloatFrameCam.Core`: biblioteca `net10.0` independente de WPF, WinRT e Win32. Contém regras, contratos pequenos, modelos, estado, validação, persistência JSON independente da plataforma e cálculos puros. O caminho de configuração é fornecido pelo App.
- `FloatFrameCam.App`: único projeto executável, WPF/Windows. Contém as janelas, ViewModels, captura de câmera, apresentação dos frames, efeitos e integração com o Windows. Definir `<AssemblyName>FloatFrameCam</AssemblyName>`, `<RootNamespace>FloatFrameCam.App</RootNamespace>`, `<Product>Float Frame Cam</Product>` e `<Title>Float Frame Cam</Title>` no csproj; o executável publicado MUST ser `FloatFrameCam.exe`.
- `FloatFrameCam.Tests`: xUnit, referencia Core; testes de persistência usam diretórios temporários reais. A captura Windows e a UI são verificadas por testes de integração/manual documentados; não adicionar outros projetos sem necessidade demonstrada.

```text
FloatFrameCam.App ────────> FloatFrameCam.Core
FloatFrameCam.Tests ──────> FloatFrameCam.Core
```

Composition root em `App.xaml.cs`, com injeção por construtor sem framework adicional. Agrupar arquivos por responsabilidade, não por tipo técnico: contratos e implementação ficam próximos da funcionalidade correspondente. Interfaces apenas para fronteiras que precisem de isolamento ou testes. Code-behind pode conter input, drag, DPI e detalhes de janela; regras de estado e validação ficam no Core. ViewModels coordenam interações e não implementam captura ou acesso direto a disco. Não manter uma camada extra de wrappers que só repassa chamadas. Evitar pastas `Common`, `Helpers`, `Utils`, `Managers` ou `Infrastructure` genéricas; nomear arquivos pela responsabilidade concreta.

### 5.3 Repository layout

```text
float-frame-cam/
  AGENTS.md
  SPEC.md
  README.md
  FloatFrameCam.slnx
  global.json
  Directory.Build.props
  .editorconfig
  .gitignore
  src/
    FloatFrameCam.Core/
      FloatFrameCam.Core.csproj
      Camera/
        CameraDevice.cs
        CameraState.cs
        CameraFrame.cs
        ICameraCapture.cs
        CameraCoordinator.cs
      Settings/
        AppSettings.cs
        ISettingsStore.cs
        JsonSettingsStore.cs
        SettingsValidator.cs
      Geometry/
        WindowPlacement.cs
        ShapeLayout.cs
        VideoCrop.cs
        PlacementMath.cs
    FloatFrameCam.App/
      FloatFrameCam.App.csproj
      App.xaml
      App.xaml.cs
      app.manifest
      Camera/
        WinRtCameraCapture.cs
        WpfFramePresenter.cs
      Overlay/
        OverlayWindow.xaml
        OverlayWindow.xaml.cs
        OverlayViewModel.cs
        CameraSurface.xaml
        OverlayWindowController.cs
        WindowDragBehavior.cs
      Settings/
        SettingsWindow.xaml
        SettingsWindow.xaml.cs
        SettingsViewModel.cs
        ColorInput.xaml
      Windows/
        MonitorService.cs
        SingleInstanceService.cs
        TrayService.cs
      Resources/
        Tokens.xaml
        Controls.xaml
        app.ico
  tests/
    FloatFrameCam.Tests/
      FloatFrameCam.Tests.csproj
      CameraCoordinatorTests.cs
      SettingsValidatorTests.cs
      JsonSettingsStoreTests.cs
      ShapeLayoutTests.cs
      VideoCropTests.cs
      PlacementMathTests.cs
      Fakes/
  scripts/
    publish.ps1
  installer/
    FloatFrameCam.iss
  docs/
    adr/
      0001-wpf-winrt.md
    verification.md
  .github/workflows/windows-ci.yml
  dist/                            # gerado; nao versionado
    FloatFrameCam.exe              # obrigatorio apos publish bem-sucedido
    FloatFrameCam-Setup.exe        # se Inno Setup disponivel e compilado
    FloatFrameCam-win-x64.zip       # pacote portatil completo
    ...                            # DLLs e demais arquivos publicados
```

A árvore indica a estrutura inicial e responsabilidades, não uma obrigação de criar arquivos vazios. `FloatFrameCam.sln` pode substituir `.slnx` se ferramentas exigirem. Evitar subdividir pastas pequenas. Novas dependências ou projetos exigem justificativa concreta em ADR; preservar a simplicidade. `dist/` fica obrigatoriamente na raiz do repositório, nunca dentro de `src/`, `scripts/` ou `artifacts/`. Os diretórios intermediários `bin/` e `obj/` gerados pelo SDK são permitidos, mas não são destinos de distribuição. Incluir `/dist/`, `**/bin/` e `**/obj/` no `.gitignore`.

### 5.4 Suggested contracts

```csharp
public enum CameraState
{
    Stopped, Starting, Running, Stopping, Paused,
    NoDevice, PermissionDenied, Busy, Disconnected, Error
}

public enum CameraShape { RoundedRectangle, Circle, Square }

public sealed record CameraDevice(string Key, string DisplayName);

public interface ICameraCapture : IAsyncDisposable
{
    Task<IReadOnlyList<CameraDevice>> GetDevicesAsync(CancellationToken ct);
    Task StartAsync(string deviceKey, CancellationToken ct);
    Task StopAsync(CancellationToken ct);
    event EventHandler<CameraFrameEventArgs>? FrameArrived;
    event EventHandler<CameraFaultEventArgs>? Faulted;
}

public interface ISettingsStore
{
    Task<SettingsLoadResult> LoadAsync(CancellationToken ct);
    Task SaveAsync(AppSettings settings, CancellationToken ct);
}
```

`CameraFrameEventArgs`, `CameraFaultEventArgs` e `SettingsLoadResult` são tipos próprios a implementar, não APIs do Windows. Definir explicitamente a posse dos buffers: um único consumidor do frame assume propriedade e libera em `finally`; frames descartados e eventos tardios também liberam. Se não houver consumidor, produtor descarta. Alternativamente usar mailbox/canal de capacidade 1 com descarte e disposal explícitos. Evitar expor objetos WinRT à ViewModel. `CameraCoordinator` aplica política de estado e serializa operações; `OverlayWindowController` controla visibilidade/posicionamento; presenter é único consumidor visual de frames. Seguir nomenclatura C# idiomática (PascalCase métodos/tipos/propriedades; camelCase variáveis; sufixo Async; campos privados `_camelCase`), tipos explícitos quando agregarem clareza, records imutáveis para configuração, funções curtas. Não introduzir mocks na execução de produção.

## 6. Camera Pipeline

### 6.1 Mandatory feasibility spike

Antes do refinamento de UI, construir uma prova funcional mínima WPF em Windows 11 x64: enumerar duas fontes se disponíveis, inicializar câmera com `SharedReadOnly`, receber frames, converter e pintar `WriteableBitmap` numa janela transparente com clip circular. Testar coexistência com OBS/Teams/câmera do Windows quando suportada, troca de câmera e liberação. Anotar versões do SDK, dispositivos, latência percebida, FPS e falhas. Não confundir exemplo WinUI/UWP de `SoftwareBitmapSource` com WPF: a ponte WPF deve ser implementada.

Se a prova falhar por limitação reproduzível de driver/API, primeiro diagnosticar permissões, fonte, formato e sharing mode; não migrar silenciosamente para outro framework. Registrar ADR com evidência e alternativa (por exemplo Media Foundation direto); avaliar impacto sobre dependências e critérios de aceite antes de substituir. Ausência de hardware Windows na execução do Codex deve ser registrada como bloqueio de validação, não como sucesso de câmera real.

### 6.2 Capture strategy

1. Enumerar `MediaFrameSourceGroup.FindAllAsync()` e selecionar `SourceInfos` de `SourceKind.Color`. Preferir `MediaStreamType.VideoPreview`; fallback para `VideoRecord` com cor quando preview indisponível. Deduplicar fontes relacionadas à mesma câmera quando identificáveis; guardar chave composta estável de grupo/fonte (e ID de dispositivo quando disponível), nunca índice da lista. Nomes iguais devem receber distinção legível. Não prometer persistência do ID se driver reinstalado.
2. Para primeira execução com chave nula e sem pausa, escolher a primeira fonte compatível em ordenação determinística. Se chave explícita previamente salva não existir, manter preferência, apresentar erro e pedir nova escolha; não ligar outra câmera sem escolha do usuário. Após seleção explícita, persistir chave e iniciar apenas se player visível e não pausado.
3. Inicializar `MediaCapture` com `SourceGroup`, `MemoryPreference=Cpu`, `StreamingCaptureMode=Video`, `SharingMode=SharedReadOnly`; iniciar primeira inicialização na thread STA/UI conforme requisitos WinRT, usar `await` sem bloquear Dispatcher. SharedReadOnly é preferência para coexistência, não garantia; não chamar `SetFormatAsync` nesse modo. Não pedir microfone. Se a sessão não puder compartilhar, informar indisponibilidade; não tomar controle exclusivo silenciosamente.
4. Obter fonte real em `MediaCapture.FrameSources` pelo ID escolhido. Criar `MediaFrameReader`, preferir saída compatível BGRA8 quando disponível; usar `Realtime` acquisition mode. Verificar retorno `StartAsync()`; somente marcar `Running` após primeiro frame válido. Tempo inicial de espera: 5 s após início bem-sucedido como alvo de watchdog, com erro acionável se não chegar frame. Inicializações WinRT demoradas precisam ter cancelamento lógico/geração, limpeza posterior e UI responsiva; não assumir que cancelar Task interrompe a operação nativa instantaneamente.
5. No `FrameArrived`, obter `TryAcquireLatestFrame()`, descartar null, converter `SoftwareBitmap` para BGRA8 quando preciso e copiar os canais B, G e R com o stride real. O leitor mantém um buffer reutilizável com o tamanho exato da saída atual e o libera ao parar. Liberar `MediaFrameReference`, `SoftwareBitmap` e temporários conforme propriedade real documentada. Testar stride e mudança de dimensão.
6. Transferir apenas o frame mais recente ao presenter, usando slot único thread-safe. Substituir libera o anterior; agendar no máximo uma operação de pintura pendente no Dispatcher; frame obsoleto nunca bloqueia produtor. Throttle de apresentação até 30 FPS usando relógio monotônico, descartando excedentes; não acumular fila. Se for necessário copiar/converter para descarte, otimizar o ponto de drop antes da conversão desde que preserve lifecycle seguro.
7. Usar `WriteableBitmap` no Dispatcher com `PixelFormats.Bgr24` para a imagem opaca da câmera. Validar a compatibilidade do buffer, do stride e do tamanho. Recriar o bitmap quando as dimensões mudarem e usar `WritePixels` para atualizar a mesma superfície. [Formato Bgr24 no WPF](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.pixelformats.bgr24?view=windowsdesktop-10.0)
8. `MediaCapture.Failed`, falhas do reader, desconexão (watcher quando apropriado) ou ausência prolongada de novos frames (watchdog de 5 s enquanto ativo) devem limpar a UI, interromper captura e sinalizar estado recuperável. Evitar retry infinito; botão Tentar novamente e reenumerar ao abrir configurações. Não ligar dispositivo alternativo silenciosamente.
9. Trocar de câmera: invalidar geração, parar sessão antiga, liberar recursos, abrir a nova; caso falhe, exibir erro da fonte escolhida, sem retomar antiga automaticamente. Mudança visual não passa por esse fluxo.
10. Parar: impedir novos frames e callbacks antigos, remover handlers, aguardar/parar reader, descartar slot/presenter, descartar reader e MediaCapture; limpar imagem. `StopAsync` idempotente, serializado. Não executar `Dispose` concorrentemente com inicialização que ainda use o objeto; coordenar ownership e conclusão tardia.

### 6.3 Performance principles

- Preferir a resolução negociada disponível, sem forçar configuração do driver em modo compartilhado. Meta visual em 720p/30 FPS, não garantia para dispositivos/formatos que não entregam esses valores. Limitar taxa de renderização, não alegar que isso limita taxa física de captura.
- Se entrada 1080p/4K elevar uso de CPU, medir e otimizar cópia/escala de preview ou negociar saída do reader quando suportado sem reconfigurar driver; manter proporção. Não adicionar pipeline GPU complexo antes de evidência.
- Não fazer I/O de disco, logging por frame, conversão de imagem desnecessária ou render de efeitos dinâmicos no handler.
- A UI pode mostrar estado e dimensões atuais; não exibir overlays de diagnóstico no vídeo normal.

### 6.4 State and privacy policy

| Event | Result |
|---|---|
| Start application | Carregar settings; mostrar overlay; iniciar fonte se permitido e não pausado. |
| Pause | Marcar manuallyPaused=true; invalidar frames, limpar bitmap, liberar câmera. |
| Resume | Marcar manuallyPaused=false; se visível, iniciar fonte. Se oculto, não capturar até Mostrar. |
| Hide | Marcar visible=false; limpar e liberar câmera, preservar manuallyPaused. Tray continua. |
| Show | Marcar visible=true; iniciar apenas se !manuallyPaused e sessão Windows desbloqueada. |
| Change device | Persistir escolha; reiniciar apenas se política autorizar captura. |
| Windows lock / suspend | Parar e limpar; não capturar enquanto bloqueado/suspenso. |
| Unlock / resume | Reavaliar política; reenumerar dispositivo e tentar retomar apenas se visível, sem pausa e previamente autorizado. |
| Exit | Cancelar operações, liberar câmera, persistir estado, remover tray e shutdown. |

Modelo derivado: `captureRequested = isVisible && !manuallyPaused && !isSessionLocked && !isSuspended && !isShuttingDown`. `CameraState` reflete execução e falhas, não substitui flags de intenção. Após erro, manter estado de erro até retry explícito ou evento de recuperação definido (unlock/show/troca), sem loop. Usar semáforo/coordenador assíncrono e token de geração para que ação mais recente vença callbacks atrasados. Proteger contra alternância rápida, fechamento durante início e frame de dispositivo anterior. Se UI estiver pausada, `FrameArrived` jamais volta a exibir vídeo por corrida.

## 7. Windowing, Monitors and System Integration

### 7.1 WPF configuration

`WindowStyle=None`, `AllowsTransparency=true`, `Background=Transparent`, `ShowInTaskbar=false`, `Topmost` ligado ao settings, `ResizeMode=NoResize`, `SizeToContent=Manual` e dimensões programáticas do corpo+efeitos. Usar `ShutdownMode=OnExplicitShutdown` para que ocultar/fechar configurações não mate app. Evitar tomar foco de outras aplicações durante mudanças de settings/frames; mostrar sem ativar quando possível e preservar acesso por teclado/menu. Não registrar hooks globais de input.

### 7.2 Position and DPI

- Declarar PerMonitorV2 no manifesto. `MonitorFromWindow`/`MonitorFromPoint`, `GetMonitorInfo` e transformações DPI por monitor; usar `WM_DPICHANGED` ou eventos WPF correspondentes sem aplicar correção duas vezes. Retângulos Win32 são pixels físicos; layout WPF usa DIP. Nunca misturar coordenadas sem conversão explícita.
- Monitor alvo: monitor que contém o centro do corpo (fallback maior interseção, depois monitor primário se fora de todos). Posicionar no work area (exclui taskbar). Permitir coordenadas negativas e cruzamento de bordas.
- Persistir `position = { "monitorKey": "...", "x": 0.75, "y": 0.80 }`, x/y normalizados na área de movimento disponível do **corpo** do player no monitor (não da HWND com glow). Definir travel = max(0, workExtent - bodyExtent); bodyOrigin = workOrigin + fraction × travel. Se travel zero, fraction zero. Converter para coordenadas físicas no monitor alvo usando DPI atual. Recalcular ao alterar tamanho/forma e manter centro quando couber. Se monitor muito pequeno, reduzir tamanho efetivo para caber, sem sobrescrever preferência.
- Se monitor salvo não existe, fallback primário canto inferior direito. Se mudança de resolução ou taskbar torna posição inválida, clamp para área útil. Eventos de display settings e DPI devem disparar reposicionamento sem perder câmera.
- Testar 100%, 125%, 150%, 200%, monitores com posições negativas, remoção durante drag e retorno do monitor. Ajustar margens e menu para não sair da tela.

### 7.3 Tray and single instance

`NotifyIcon` com ícone original e tooltip `Float Frame Cam`, manter referência e descartar na saída. Double-click (ou ação equivalente) mostra player. O estado do menu deve atualizar a cada abertura. Se falhar criação da bandeja, não permitir ocultar janela sem mecanismo de recuperação; sinalizar erro. Inicialização single-instance por mutex nomeado local à sessão e IPC local (por exemplo evento nomeado) para pedir que processo existente mostre player. Não usar portas de rede. Aplicar escopo do usuário/sessão ao IPC. Não usar espera bloqueante na UI; limpar handles na saída. Segunda instância encerra sem abrir câmera própria.

### 7.4 Windows privacy

Mostrar erro amigável se acesso negado. Oferecer botão `Abrir configurações de privacidade` por `ms-settings:privacy-webcam` acionado pelo usuário; fallback para instrução Configurações > Privacidade e segurança > Câmera > permitir acesso para aplicativos desktop. Não tentar mudar configurações por registro, não pedir elevação, não captar áudio. Desconexão da sessão do Windows deve liberar o recurso. Indicador do sistema/LED de hardware pode refletir outras aplicações usando a câmera e não é controlado pelo Float Frame Cam.

## 8. Failure Handling

| Condition | User-visible behavior | Recovery |
|---|---|---|
| No camera | Nenhuma câmera compatível encontrada | Reenumerar / Conectar câmera |
| Permission denied | Acesso à câmera bloqueado pelo Windows | Abrir configurações de privacidade; Tentar novamente |
| Busy / sharing refused | Não foi possível acessar a câmera selecionada. Ela pode estar em uso. | Tentar novamente / escolher outra fonte |
| Driver error | Não foi possível iniciar a câmera | Retry / selecionar outra fonte; log técnico sem frames |
| Lost device / stalled stream | Câmera desconectada ou sem sinal | Limpar vídeo, liberar sessão, reenumerar / retry |
| Invalid settings | Alguns ajustes foram restaurados ou arquivo incompatível | Usar defaults válidos; preservar cópia quando possível; reset explícito se schema futuro |
| Save failure | Não foi possível salvar configurações | Manter estado em memória; tentar salvar novamente |
| Monitor removed | Sem alerta modal | Reposicionar para área útil disponível |
| Second instance | Janela existente volta a aparecer | Encerrar segunda instância |

Não atribuir todo erro a dispositivo ocupado; mapear exceções/status conhecidos e usar fallback genérico. Logs devem conter data, nível, evento, código de erro, versão e informações de diagnóstico estritamente necessárias; evitar IDs de câmera completos, nomes sensíveis e caminhos quando desnecessários. Rotação simples (p.ex. 3 arquivos de até 1 MB). Não armazenar frames, fotos, áudio, segredos ou transmitir logs. Não engolir exceções silenciosamente; errors esperados tratados no limite da infraestrutura. Em exceção fatal, liberar recurso e oferecer informação de reinício quando viável.

## 9. Non-functional Requirements

| ID | Target | Verification |
|---|---|---|
| NFR-01 | Offline; nenhum HTTP, telemetria, conta ou servidor em runtime. | Revisão + teste sem rede. |
| NFR-02 | Vídeo 720p ~30 FPS quando fonte entrega e máquina suporta; meta >= 24 FPS renderizados em fluxo estável de 30 FPS. | Medir por contador de frames e relógio monotônico, por 60 s. |
| NFR-03 | Latência de preview alvo <= 200 ms, não contratual para todos os drivers. | Estimar por filmagem externa com relógio/LED ou método documentado. |
| NFR-04 | CPU média alvo <= 8% da capacidade total em máquina Windows 11 x64 de referência (4+ núcleos lógicos), 720p/30, janela padrão, durante 60 s. | Documentar CPU, GPU, driver, DPI, fonte, ferramenta e carga concorrente. |
| NFR-05 | Working set alvo <= 180 MB após aquecimento, sem crescimento contínuo; diferença após 30 min <= 30 MB comparado a baseline após 2 min, mesmas condições. | Medir processo com Performance Monitor/Task Manager ou script. |
| NFR-06 | Primeiro frame alvo <= 3 s em câmera funcional; UI não bloqueia durante inicialização e erro é acionável. | Cronometrar 5 aberturas após app instalado. |
| NFR-07 | Mudanças visuais imediatas (alvo <= 100 ms após input) sem reabrir câmera. | Teste manual + contador de sessões em diagnóstico/teste. |
| NFR-08 | 50 ciclos de pausa/retoma e 20 trocas de fonte sem recurso abandonado, imagem obsoleta ou crash. | Teste manual/integração com hardware. |
| NFR-09 | Nenhum frame/áudio persistido, sem captura enquanto pausado, oculto ou bloqueado. | Inspeção do processo + teste de lifecycle/driver. |
| NFR-10 | Acessibilidade: navegação teclado, foco visível, nomes acessíveis, 100–200% DPI. | Teste manual e Accessibility Insights se disponível. |

Metas de desempenho são critérios de engenharia a medir em hardware de referência, não resultados já comprovados. Se falharem, reportar números, investigar causa e registrar trade-off; não reduzir escopo silenciosamente. Funcionalidades MUST e privacidade continuam obrigatórias.

## 10. Testing Strategy

### 10.1 Automated unit tests

Usar xUnit, padrão Arrange-Act-Assert, nomes `Method_WhenCondition_ShouldExpectedOutcome`. Testar comportamento observável, não detalhes do mock. Sem webcam real nos testes de unidade; usar fakes determinísticos, relógio injetado quando necessário, e evitar sleeps frágeis. Não considerar teste vazio, skip não justificado ou stub de produção como validação.

| Suite | Coverage |
|---|---|
| SettingsValidator | Defaults, ranges, hex, enums inválidos, NaN, versão futura, reset preservando câmera/pausa/posição. |
| ShapeLayout | 4:5 / 3:4 / 4:3 / 16:9, círculo/quadrado, raio clamp, margem de efeito, centro preservado, border/neon on/off. |
| VideoCrop | Cover sem distorção, zoom e pan clamp, mirror independente da geometria, aspect ratios extremos. |
| PlacementMath | Fração normalizada, travel zero, monitor pequeno, negativos, clamp, monitor ausente e tamanhos diferentes. |
| CameraCoordinator | Start/stop, pausa/retoma, hide/show, pausa manual preservada, lock/unlock, device switch, geração obsoleta, falhas, saída durante start, eventos tardios, single-flight. |
| Frame mailbox (if factored) | Capacidade 1, newest wins, disposal de frames descartados, stop concorrente, sem trabalho UI acumulado. |
| Settings store | Round-trip real, valores ausentes, corrupt/future version, arquivo temporário, falha de gravação, flush e serialização de updates (testes de integração com temp dir). |

Meta de cobertura >=80% de linhas em FloatFrameCam.Core; ramos relevantes de lifecycle e validação devem ter casos explícitos. Medir com coverlet ou equivalente. Não excluir regras relevantes para inflar número. UI e WinRT precisam de integração/manual além dos unit tests.

### 10.2 Acceptance criteria (Given / When / Then)

| ID | Given / When / Then | Related |
|---|---|---|
| AC-01 | Com webcam disponível, ao abrir app pela primeira vez, vídeo real aparece em overlay sem chrome, canto inferior direito, defaults corretos. | FR-01/02 |
| AC-02 | Com player visível, ao arrastar com botão esquerdo, ele segue cursor sem saltos; ao soltar mantém posição acessível. | FR-03/20 |
| AC-03 | Ao clicar com botão direito, menu aparece junto ao cursor com ações corretas; Esc/click fora fecha; não move a janela. | FR-04/05/22 |
| AC-04 | Ao abrir configurações repetidamente, há uma única janela; mudança em slider reflete imediatamente no player, sem reiniciar câmera. | FR-06 |
| AC-05 | Ao alternar entre os três shapes, câmera é recortada corretamente; círculo/quadrado têm proporção 1:1; não há moldura preta. | FR-07 |
| AC-06 | Ao ligar/desligar sombra e alterar cor, opacidade e blur, o halo muda de fato, sem alterar vídeo ou recortar efeito. | FR-08 |
| AC-07 | Ao ligar/desligar borda e mudar cor/espessura, stroke acompanha forma; espessura e cor visivelmente mudam. | FR-09 |
| AC-08 | Com borda ativa, ligar neon cria halo da mesma cor; desligar remove só o halo; desligar borda remove ambos, preserva parâmetros. | FR-10 |
| AC-09 | Ao alterar tamanho, aspecto, raio, mirror ou zoom, resultado obedece limites e não deforma imagem. | FR-11 |
| AC-10 | Com duas fontes disponíveis, ao selecionar segunda, primeira sessão é liberada e nova fonte exibida; ao falhar, mensagem sem fallback oculto. | FR-12 |
| AC-11 | Após fechar e reabrir, preferências e posição reaparecem; pausa manual permanece. Arquivo corrompido não causa crash nem captura inesperada. | FR-13 |
| AC-12 | Após confirmação de reset, defaults visuais retornam, fonte/pausa são preservadas. | FR-14 |
| AC-13 | Ao ocultar player, tray permite mostrar de novo; configurações fecham sem encerrar app; taskbar não mostra player. | FR-15/16 |
| AC-14 | Ao pausar ou ocultar, vídeo some e sessão Float Frame Cam é liberada; mostrar não desfaz pausa manual. Ao sair, processo e tray encerram. | FR-17 |
| AC-15 | Ao desconectar câmera durante preview ou negar permissão, UI responde com erro recuperável e sem último frame congelado. | FR-18 |
| AC-16 | Ao executar uma segunda instância, apenas primeira permanece e player é mostrado, respeitando pausa. | FR-19 |
| AC-17 | Com monitores em DPIs diferentes e coordenadas negativas, arraste, menu e shapes continuam corretos; remover monitor reposiciona player. | FR-20 |
| AC-18 | Ao bloquear/suspender Windows, câmera é liberada; ao desbloquear retoma apenas quando política permite. | FR-18 |
| AC-19 | Ao desativar always-on-top, outras janelas comuns podem cobrir player; ativar novamente restaura comportamento. | FR-02 |
| AC-20 | Com outro app usando câmera compatível em modo compartilhado, Float Frame Cam tenta preview sem tomar controle exclusivo; se driver recusar, exibe erro. | FR-12 |
| AC-21 | Em settings, desligar efeito desabilita apenas campos dependentes; reativar recupera valores anteriores; edição de hex inválido não quebra UI. | FR-08/09/10 |
| AC-22 | Em pausa/oculto, alterar settings ou trocar câmera não inicia captura; retomar explicitamente respeita visibilidade e lock. | FR-17/18 |
| AC-23 | Ao abrir menu por Shift+F10, ações podem ser selecionadas por teclado; Escape fecha. | FR-22 |
| AC-24 | Após publicação bem-sucedida, `dist/FloatFrameCam.exe` e `dist/FloatFrameCam-win-x64.zip` existem na raiz de distribuição; ZIP contém EXE e todas as dependências, sem arquivos de build antigos ou pacotes recursivos. | Section 11 |
| AC-25 | A aplicação publicada, o título e os atalhos usam Float Frame Cam; o instalador, quando compilado, está em `dist/FloatFrameCam-Setup.exe`; configurações continuam fora de `dist/`. | Sections 5/11 |
| AC-26 | O duplo clique esquerdo alterna entre tela inteira e janela flutuante com transição contínua e uma única sessão de captura. Esc também restaura a janela. Espelhar imagem alterna a orientação horizontal em tela inteira, preservando o quadro completo. | FR-25 |
| AC-27 | A lista de formas oferece Retângulo customizado. Mudar apenas largura ou altura altera a dimensão selecionada, e ambas persistem ao reabrir as configurações. | FR-28 |
| AC-28 | Exportar um perfil com os quinze sliders da câmera preenchidos, uma cena com ajustes diferentes e atalhos. Importar o JSON após confirmação e conferir os valores na interface, a aplicação da cena, a pausa preservada e a persistência. Um JSON inválido deve preservar o perfil atual e o arquivo selecionado. | FR-29 |
| AC-29 | Selecionar um LUT nativo ou carregar um .cube 3D válido e variar sua intensidade. Conferir a mudança de cor, a recuperação do LUT por cena e a restauração via JSON sem o arquivo .cube. Rejeitar um .cube inválido sem alterar a seleção. | FR-29/30 |
| AC-30 | Selecionar Fisheye, Golden Hour e Noir P&B na galeria e variar a intensidade. Confirmar que Original desativa o filtro e que o perfil, a pausa e a sessão de captura são preservados. Conferir a suspensão do LUT e do filtro em tela inteira e o retorno dos dois efeitos na janela flutuante. | FR-25/31 |
| AC-31 | Ativar a borda e conferir a rotação do gradiente e do halo das predefinições. Desmarcar Animar borda mantém o efeito no ângulo atual e marcar retoma a rotação. Conferir os ajustes personalizados e a persistência do estilo e da preferência de animação no perfil e em cenas. Desligar a borda ou entrar em tela inteira remove traço e halo. | FR-09/10/32 |
| AC-32 | Mudar cada um dos quinze sliders em Câmera e conferir o efeito sobre o preview flutuante e em tela inteira. Usar duplo clique em cada slider e Redefinir todos após alterar vários. Conferir a continuidade dos ajustes na transição, a vinheta na área da imagem com faixas pretas, a integração com LUT e filtro no modo flutuante e a persistência no perfil e em cenas. | FR-25/29/33 |
| AC-33 | Adicionar PNG, JPEG e GIF do computador e baixar uma imagem por URL. Conferir a foto fixa, repetição dos quadros do GIF e uso da cópia quando a URL fica indisponível. Verificar sorteio da coleção com intervalo fixo e aleatório, pausa, persistência e liberação da webcam ao ativar Avatar. | FR-13/17/24/34 |

### 10.3 Windows manual validation matrix

Executar no Windows real ou VM com passthrough de câmera, anotando versão do SO e hardware:

- Webcam integrada e USB; fonte virtual opcional; duas fontes simultaneamente conectadas para troca.
- Permissões bloqueadas, sem câmera, desconexão/reconexão, câmera ocupada, sleep/wake e lock/unlock.
- Captura por OBS de tela/display e janela quando compatível: conferir vídeo, alpha, halo e borda. Métodos de captura, composição e DRM variam; não prometer que a janela apareça em todos os capturadores. Documentar o modo que funcionou (Display Capture é candidato) e limitações reais. Não incluir modo de ocultação do capturador.
- Todos os shapes com sombra ON/OFF, borda ON/OFF, neon ON/OFF, cores extremas e tamanhos mínimos/máximos. Conferir clipping, halo, hit-test e ausência de fundo retangular.
- Monitores 100/125/150/200%, negativos e mudança de topologia; barra de tarefas em diferentes posições; menu perto dos quatro cantos.
- 30 min de preview e ciclos de lifecycle; registrar FPS, CPU e memória. Testar offline, reinício, arquivo inválido, outro app usando webcam e saída limpa.
- Instalador/publicação portátil em máquina Windows limpa, sem SDK, usuário padrão; verificar tray, permissões, restauração de settings e desinstalação.

Resultados em `docs/verification.md`: requisito/AC, ambiente, passos, observado, PASS/FAIL/BLOCKED, evidências ou logs sanitizados. Não marcar PASS para hardware ou testes não executados. Capturas para evidência devem usar cena de teste não sensível, com autorização; não gravar vídeo automaticamente.

## 11. Build, Delivery and CI

### 11.1 Developer workflow (PowerShell, Windows)

Executar na raiz (ajustar nome da solution apenas se .sln utilizado):

```powershell
dotnet --info
dotnet restore .\FloatFrameCam.slnx
dotnet build .\FloatFrameCam.slnx -c Release --no-restore
dotnet test .\FloatFrameCam.slnx -c Release --no-build
dotnet run --project .\src\FloatFrameCam.App\FloatFrameCam.App.csproj
dotnet publish .\src\FloatFrameCam.App\FloatFrameCam.App.csproj -c Release -r win-x64 --self-contained true -p:PublishTrimmed=false -p:PublishSingleFile=false -o .\dist
```

Gerar lock files incluindo runtime de publicação e usar restore `--locked-mode` no CI depois da primeira resolução. `publish` pode precisar restore específico de RID; CI deve usar comandos coerentes com lock file. Runtime self-contained dispensa instalação prévia do .NET no usuário, mas não dispensa atualização de segurança da aplicação. Sem trimming para evitar problemas de WPF/interop. O comando `dotnet publish` acima gera apenas a publicação portátil; o script oficial a seguir também gera o pacote ZIP e, quando disponível, o instalador.

### 11.2 Distribution contract (MUST)

O ponto de entrada oficial para distribuição é `scripts/publish.ps1`. Ele deve funcionar mesmo quando chamado de outro diretório, derivando a raiz do repositório a partir de `$PSScriptRoot`, e não do diretório corrente. A saída obrigatória da versão portátil e de todo executável distribuível é a pasta `dist/` na raiz, sem subpastas de configuração ou arquitetura para o executável principal.

| Output | Path (relative to repository root) | Requirement |
|---|---|---|
| Portable app | `dist/FloatFrameCam.exe` | MUST; executável principal com nome exato. |
| Runtime / dependencies | `dist/` | MUST; preservar todos os arquivos/subdiretórios requeridos pelo publish. |
| Portable package | `dist/FloatFrameCam-win-x64.zip` | MUST; conter apenas os arquivos da publicação portátil e instruções, com o EXE na raiz do ZIP. |
| Installer | `dist/FloatFrameCam-Setup.exe` | MUST quando Inno Setup estiver disponível; caso contrário registrar BLOCKED para o instalador, sem invalidar a publicação portátil já concluída. |

A publicação é self-contained em diretório (`PublishSingleFile=false`); não prometer que o EXE possa ser copiado isoladamente. O usuário deve manter o conteúdo portátil completo ou extrair o ZIP. Não usar `dist/` para settings, logs ou arquivos de usuário; manter dados em `%LOCALAPPDATA%\FloatFrameCam`. `dist/` é descartável e deve ser ignorado no Git.

### 11.3 Publish script

1. Resolver raiz, validar o caminho absoluto de `dist/` e checar SDK e ferramentas. Nunca apagar arquivos fora dos diretórios gerados autorizados.
2. Executar restore, build Release e testes; interromper imediatamente e retornar exit code diferente de zero em caso de falha. Não apresentar outputs de builds anteriores como resultado da execução atual.
3. Preparar publicação limpa. Limpar somente os outputs gerados em `dist/` após validar que é exatamente a pasta `dist` do repositório, sem seguir junction/symlink para outro local; não usar remoção recursiva sem essa proteção. Publicar self-contained win-x64, sem trimming, diretamente em `dist/`.
4. Verificar que `dist/FloatFrameCam.exe` e os arquivos necessários foram gerados. Não copiar apenas o EXE de `bin/`.
5. Registrar a lista de arquivos da publicação portátil antes de criar o ZIP ou instalador. Gerar `dist/FloatFrameCam-win-x64.zip` contendo somente esse conjunto de arquivos e instruções; não incluir o próprio ZIP, o instalador ou outputs antigos. Se precisar de staging, usar diretório temporário de build, não um segundo destino de distribuição permanente.
6. Quando Inno Setup estiver disponível, compilar `installer/FloatFrameCam.iss` com `OutputDir` apontando para `dist/` na raiz e `OutputBaseFilename=FloatFrameCam-Setup`; usar como entrada somente os arquivos portáteis do passo 5. Excluir o ZIP e o próprio instalador. Não gerar instalador fictício se o compilador faltar; documentar o status. Falha de etapa solicitada deve gerar exit code não zero.
7. Informar os caminhos absolutos e status dos outputs reais. Validar lançamento da publicação portátil em Windows; se não for possível, registrar BLOCKED no relatório.
8. Para um release no GitHub, usar `scripts/publish.ps1 -ReleaseAssets`. O ZIP e, quando compilado, o instalador recebem cópias com o nome `FloatFrameCam-<versão>-windows-x64` em `dist/`, com as extensões `.zip` e `.exe`.

### 11.4 Packaging

- Instalador Inno Setup (`installer/FloatFrameCam.iss`), por usuário sem elevação quando possível, pasta `%LOCALAPPDATA%\Programs\FloatFrameCam`, atalhos Menu Iniciar e opção desktop com nome **Float Frame Cam**, uninstall padrão. Não instalar serviço, driver ou modificar políticas. Manter settings por padrão ao desinstalar. Build do instalador requer Inno Setup instalado; reportar ausência, não inventar instalador.
- Ícone `.ico` original em múltiplas resoluções. Product name e title: `Float Frame Cam`; assembly/executável: `FloatFrameCam`; version 0.1.0 para primeira build, publisher provisório, sem usar certificado falso. Assinatura de código fora do escopo; avisar que builds não assinadas podem mostrar SmartScreen. Não instruir a desativar proteções.
- README: visão geral, requisitos, build/run, `scripts/publish.ps1`, `dist/` e execução portátil, configuração/controles, privacidade, caminhos locais, troubleshooting, limitações de compartilhamento e captura de tela, licença/atribuições de dependências. Não declarar licença do projeto sem escolha do proprietário; registrar licença pendente e não copiar código da referência. Documentar licenças de dependências incluídas.

### 11.5 CI

Workflow `windows-latest`: checkout, setup-dotnet 10.0.x (respeitar global.json), restore locked, build Release, test com cobertura, executar publicação equivalente ao script oficial em `dist/`, upload do ZIP portátil e, se disponível, instalador de `dist/`. Hardware tests ficam em execução manual ou runner Windows com webcam; CI hospedado não prova vídeo real. Não condicionar sucesso de unit tests à existência de webcam. Sem secrets, deploy remoto ou publicação automática para releases nesta versão.

## 12. Implementation Roadmap for Codex

| Phase | Deliverable | Gate |
|---|---|---|
| 0 - Bootstrap / spike | solution, projects, SDK/TFM, WPF window, captura WinRT real, clip circular experimental | Build + prova Windows/hardware ou BLOCKED explícito com passos. |
| 1 - Core | models, defaults, geometry, crop, placement, coordinator, tests | Unit tests verdes; state transitions revisadas. |
| 2 - Capture | seleção, presenter latest-frame, lifecycle, recuperação de erros | Preview real quando hardware disponível; troca/stop; sem fila ilimitada. |
| 3 - Overlay | drag, topmost, transparência, shapes, sombra/borda/neon, tamanho e zoom | AC-01/02/05–09/19, inspeção visual real Windows. |
| 4 - Settings | menu/contexto, settings, validação e persistência | AC-03/04/11/12/21/23; mudanças reais, sem placeholders. |
| 5 - System | tray, single instance, DPI, monitor changes, privacy/lock | AC-13–20/22; lifecycle e recuperação verificados. |
| 6 - Release | README, CI, publish script, installer script, verification report | Build/test/publish executados onde possível; outputs em `dist/`, AC-24/25, métricas e blockers reportados. |

Cada fase: ler SPEC/AGENTS, implementar vertical slice pequena, executar testes existentes e novos, revisar diff e atualizar `docs/verification.md`. Se ambiente não Windows, pode implementar e testar Core; cross-build WPF com `EnableWindowsTargeting=true` pode verificar compilação se SDK/referências disponíveis, mas não comprova execução. Não adiar todos os testes para final. Não fazer commits/push ou instalar SDK globalmente sem autorização quando ambiente exigir alterações externas.

## 13. Definition of Done

- [ ] Todos FR MUST implementados e vinculados a AC; SHOULD não implementados explicitamente listados.
- [ ] Câmera real em Windows validada, não apenas fake ou imagem estática.
- [ ] Todos shapes, sombras, borda/neon e ajustes funcionam em tempo real; on/off real.
- [ ] UI sem chrome; menus, teclado, drag, bandeja, topmost e multi-monitor validados.
- [ ] Captura liberada em pause/hide/exit/lock; sem microfone, rede, gravação de frames ou telemetria.
- [ ] Configurações persistem; recuperação de corrupção e erros verificada.
- [ ] Build Release e unit tests passam; cobertura Core medida; hardware tests registrados.
- [ ] Publish self-contained e ZIP em `dist/` na raiz; `FloatFrameCam.exe` e dependências verificadas; script de instalador entregue e `FloatFrameCam-Setup.exe` compilado em `dist/` quando ferramenta disponível; AC-24/25 verificados; sem alegar assinatura inexistente.
- [ ] README, ADR, comandos e relatório de verificação atualizados; sem TODOs que escondam requisitos MUST.

Se ambiente não permitir cumprir item, marcar BLOCKED e explicar como reproduzir/validar. Produto não deve ser declarado pronto para distribuição até verificação Windows com hardware e critérios MUST. Não inventar resultados, versões, benchmarks ou capturas.

## 14. Risks and Architectural Decisions

| Risk | Mitigation |
|---|---|
| Transparência WPF e composição podem aumentar CPU / afetar captura de tela | Spike cedo; efeitos em geometria estática; preview limitado; testar OBS e drivers reais. |
| WinRT em WPF requer ponte de bitmap, threading e disposal corretos | Testar STA inicialização, stride, formatos, geração/cancelamento e latest-frame slot; sem UI WinUI misturada. |
| Compartilhamento de câmera depende de driver/Windows | SharedReadOnly, sem controle exclusivo automático; mensagem clara; teste coexistência. |
| Sombra/neon podem ser cortados ou alterar hit-test | Margem calculada; geometria independente; testes visuais; documentar pixels semitransparentes que interceptam input. |
| Multi-monitor com DPI misto | PerMonitorV2, conversão explícita DIP/px, posição normalizada e clamp. |
| Drivers reportam nomes/IDs diferentes, podem perder conexão | Chave estável quando possível; reenumerar; não mudar fonte silenciosamente. |
| Windows SDK/installer/câmera ausentes no ambiente Codex | Automatizar Core; compilar em Windows quando disponível; reportar bloqueios sem simular PASS. |
| App não assinado gera alertas do Windows | Entregar unsigned declarado; assinatura futura com certificado legítimo. |

**ADR-0001 — WPF + Windows MediaCapture:** escolhido por foco Windows, integração nativa, transparência/clip flexíveis, APIs de captura do SO e menor complexidade de distribuição que manter runtime web próprio. WinUI 3 e Avalonia não são necessários para v1; OpenCV só seria alternativa se houver evidência de limitação do caminho escolhido. Desvantagens: WPF transparente pode ter custo de composição, interop de frames é manual e compatibilidade depende de driver. Mitigar com spike e medição antes de otimização. Não afirmar que WPF é sempre mais leve sem benchmark.

## 15. References

Consultadas em 2026-12-05:

- Mini Video Me (README; inspiração de produto, não fonte de implementação): https://github.com/maykbrito/mini-video-me
- Microsoft Learn, WPF Window transparency: https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.allowstransparency?view=windowsdesktop-10.0
- Microsoft Learn, WPF windows overview: https://learn.microsoft.com/en-us/dotnet/desktop/wpf/windows/
- Microsoft Learn, process media frames with MediaFrameReader (SharedReadOnly, CPU, Video, source groups): https://learn.microsoft.com/en-us/windows/apps/develop/camera/process-media-frames-with-mediaframereader
- Microsoft Learn, call Windows Runtime APIs in desktop apps (TFM): https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/desktop-to-uwp-enhance
- Microsoft Learn, process DPI awareness: https://learn.microsoft.com/en-us/windows/win32/hidpi/setting-the-default-dpi-awareness-for-a-process
- Microsoft Learn, .NET releases and support: https://learn.microsoft.com/en-us/dotnet/core/releases-and-support
- Microsoft Learn, supported Windows versions: https://learn.microsoft.com/en-us/dotnet/core/install/windows

As escolhas de arquitetura, defaults, escopo, testes, visual e metas são propostas desta especificação, não recursos comprovados do projeto de referência. A implementação e os benchmarks não foram executados nesta elaboração.
