# Verificação do Float Frame Cam

## Ambiente

Windows 11 Pro x64, build 26300. SDK .NET 10.0.303 e runtime publicado .NET 10.0.11. Intel Core 7 150U, 12 processadores lógicos. Intel Graphics com saída ativa de 1920 × 1200 e NVIDIA GeForce MX570 A. Câmeras enumeradas nos ensaios: Integrated Webcam e USB Video. Inno Setup 6.7.4 em modo portátil, obtido da publicação oficial após verificar a assinatura Authenticode de Pyrsys B.V.

## Release 0.3.0

`scripts/publish.ps1 -ReleaseAssets -CollectCoverage -InnoCompiler <caminho do ISCC.exe>` executou o restore bloqueado, compilou sem avisos e executou os 142 testes xUnit com sucesso.

| Verificação | Observado | Status |
|---|---|---|
| AC-24, pacote portátil | Os 485 arquivos do ZIP corresponderam por SHA-256 aos arquivos publicados. Conferidos `FloatFrameCam.exe` x64 na raiz e os nomes versionados em `dist/`. | PASS |
| AC-25, identificação do instalador | O Inno Setup compilou o instalador com o número `0.3.0` do projeto. Os arquivos versionados reproduzem os SHA-256 do instalador e do ZIP locais. O instalador não é assinado. | PASS para os artefatos |
| Execução da publicação | `dist/FloatFrameCam.exe` exibiu o primeiro quadro da câmera integrada em 1920 × 1080. O teste confirmou liberação da câmera, saída com código 0 e SHA-256 idêntico das preferências antes e depois. | PASS |
| Instalação em Windows limpo | A compilação do instalador e os metadados foram verificados neste computador. | BLOCKED para o ensaio em Windows limpo |

## Resultados executados

| Verificação | Observado | Status |
|---|---|---|
| Spike WPF/WinRT | O reader apresentou 140 frames de 1920 × 1080 em um recorte circular transparente. Primeiro frame em 1,275 s e encerramento do reader bem-sucedido. | PASS |
| Restore e build | Restore bloqueado pelos lock files, build Release sem avisos nem erros. O publish usou restore win-x64 self-contained em modo bloqueado. | PASS |
| Testes do Core | 110 testes passaram em xUnit. Cobertura de 95,72% das linhas e 85,56% dos ramos. Os testes incluem importação de LUT 3D, domínio RGB, validação de entradas e leitura do JSON com cenas que usam cada preset de fábrica. | PASS |
| Configurações, ensaio anterior | Windows UI Automation navegou pelas sete páginas da lista de ajustes em um perfil isolado, selecionou Quadrado e Hexágono, alterou os raios, restaurou 320 DIP pelo botão e pelo duplo clique e ligou, ajustou e desligou a perspectiva 3D. | PASS |
| Grupos de Configurações | O WPF confirmou a ordem dos grupos de 3, 4 e 4 opções, a separação de 18 DIP e o fluxo de abrir e voltar em todas as 11 seções. Em 350 × 330 DIP, a rolagem vertical permitiu chegar ao último grupo. | PASS |
| Importar e exportar | Um ensaio WPF com perfil isolado confirmou a última opção dos Ajustes e usou os seletores nativos para salvar e abrir o JSON. Conferiu confirmação, cancelamento, aplicação e gravação, pausa preservada, rejeição de JSON inválido, arquivo protegido e falha de escrita sem alterar o perfil ativo. | PASS |
| Barra de Configurações e contraste | Em perfil isolado, a janela respondeu ao teste de área de título do Windows. A automação acionou minimizar, maximizar, restaurar e fechar. O conteúdo maximizado respeitou a barra de tarefas no monitor a 150%. Foram conferidas as cores de 139 textos visíveis entre a página inicial e as sete seções, além dos campos de texto e do nome de uma cena quando selecionada. | PASS |
| Formato e Efeitos | Um ensaio WPF com perfil isolado abriu a lista de formas com o mouse, selecionou Retângulo customizado e alterou largura e altura independentemente. Confirmou o reset do tamanho por duplo clique, o ajuste do slider por seta, o espelhamento editável em tela inteira e os dois sliders de posição da sombra. | PASS |
| Cenas e atalhos | Criadas cenas pelo botão do rodapé das abas Câmera e Formato. F9 foi gravado na aba Atalhos, persistiu no JSON isolado e aplicou a cena de tela inteira no player em foco. A cena flutuante restaurou o tamanho e a posição. A pausa permanecia ativa e o log registrou zero aberturas da câmera. | PASS |
| Tela inteira, dimensionamento e entrada | Um ensaio com eventos de mouse roteados no WPF confirmou que o duplo clique alterna nos dois sentidos. No monitor 1920 × 1200 a 150%, o player voltou ao mesmo retângulo físico, tamanho e recorte flutuantes. O ensaio incluiu clique simples e saída com Esc. Em ensaio anterior, um quadro sintético confirmou faixas pretas, quadro completo e troca de orientação ao alterar Espelhar imagem. | PASS |
| Tela inteira, USB Video, ensaio anterior | Em um perfil isolado na versão anterior, a captura real entregou 1280 × 720 no modo flutuante, 1920 × 1080 em tela inteira e voltou a 1280 × 720 ao sair dela. O perfil manteve 3D, espelho, zoom e reenquadramento para o modo flutuante. | PASS para resoluções e perfil |
| Transição em tela inteira | Os ensaios WPF com um quadro sintético em memória observaram de 11 a 13 tamanhos intermediários na expansão e de 12 a 17 na redução, mantendo a imagem, a proporção e o espelhamento. A janela restaurou o círculo e a posição física com o perfil 3D ativo. Inverter a transição em andamento manteve a posição intermediária. | PASS |
| Continuidade da captura em tela inteira | A Integrated Webcam entregou 1280 × 720, 1920 × 1080 e 1280 × 720 pelo mesmo reader. O log registrou uma única negociação de formato. A captura só foi liberada quando o ensaio acionou a pausa. | PASS |
| Fidelidade de cor | Um quadro BGRA com largura ímpar e um quadro sintético com redução bilinear passaram pelo adaptador WinRT e pelo presenter WPF. A leitura da imagem em memória conferiu os valores B, G e R de todos os pixels esperados. | PASS |
| Cantos e perspectiva no renderizador | A leitura de pixels do WPF confirmou o recorte individual no quadrado e a diferença de altura entre os lados projetados em 3D. Ao desligar a perspectiva, o player voltou a renderizar o quadro plano. O ensaio usou imagens sintéticas em memória. | PASS |
| Posição da sombra no renderizador | Uma leitura de pixels WPF confirmou a sombra deslocada para a direita e para cima, com o contorno do player preservado. | PASS |
| Execução publicada | `dist/FloatFrameCam.exe` abriu em Windows com webcam real. A segunda execução encerrou com código 0 e manteve o primeiro processo. | PASS |
| Teclado e privacidade | Shift+F10 abriu o menu e Escape fechou. Pausar persistiu em JSON e liberou o reader. Ocultar e abrir uma segunda instância mostrou o mesmo player ainda pausado. Retomar apresentou novos frames. Sair liberou a captura e encerrou o processo com código 0. | PASS |
| Captura compartilhada | Um segundo processo de teste usou um MediaFrameReader independente em modo compartilhado e apresentou contagem de 181 frames. Float Frame Cam recebeu frames enquanto o segundo leitor estava ativo. | PASS |
| Resolução por câmera | Com a USB Video selecionada nas Configurações, 480p gerou 854 × 480, 720p gerou 1280 × 720 e 1080p gerou 1920 × 1080. O ajuste de 1080p foi salvo na chave dessa câmera. Após reiniciar uma cópia da publicação, a USB abriu em 1920 × 1080 com o primeiro frame em 0,642 s. Em integração, 2160p manteve 1920 × 1080, que era a resolução da fonte. | PASS |
| Ciclos de captura e troca | Um verificador .NET em STA usou o coordenador e o adaptador WinRT de produção. Foram 50 ciclos de pausa e retomada na integrada, com 50 liberações e sem frame após pausa. Foram também 20 trocas entre Integrated Webcam e USB Video, mantendo os perfis individuais e gerando os frames esperados. | PASS para estados, frames e liberações |
| AC-24 | ZIP com o EXE na raiz. Os 484 arquivos corresponderam por SHA-256 à publicação portátil em `dist/`. A validação excluiu o marcador de build e os dois pacotes do conteúdo portátil. | PASS |
| AC-25, arquivos e identidade | EXE e setup gerados em `dist/`, ambos com metadado de produto Float Frame Cam e sem assinatura de código. Settings e logs usam `%LOCALAPPDATA%\FloatFrameCam`. | PASS |
| Instalação local | Em uma compilação anterior, o setup por usuário em diretório temporário criou o atalho Float Frame Cam no Menu Iniciar com destino correto e instalou um executável idêntico ao distribuído. A cópia instalada exibiu vídeo real e encerrou com código 0. A desinstalação removeu o atalho e o registro por usuário e preservou o SHA-256 das preferências. O setup atual foi recompilado. | PASS na compilação anterior |
| CI hospedado | O script usado pelo workflow passou localmente. As execuções hospedadas podem ser consultadas no GitHub. [Windows CI](https://github.com/felipeAguiarCode/float-frame-cam/actions/workflows/windows-ci.yml) | PASS local |

A execução local usou frames reais da webcam. A aplicação e os testes não salvaram imagens ou gravações.

## Predefinições de borda

Verificação em Windows 11 Pro 26300, SDK .NET 10.0.303, com as janelas WPF a 150% e as animações do Windows ativadas.

| Verificação | Observado | Status |
|---|---|---|
| Restore, build e testes | Restore com lock files, build Release sem avisos nem erros e 134 testes xUnit aprovados. Os testes cobriram a margem do halo, JSON legado e a preferência de animação no perfil e em cenas. | PASS |
| AC-31, rotação e cores | A leitura de pixels do WPF confirmou o movimento no traço e no halo externo dos 14 presets, incluindo o reflexo de Branco brilhante, e paletas distintas. O ensaio confirmou o retângulo de 540 × 120 DIP com Instagram Stories e Cyberpunk e a perspectiva 3D com Instagram Stories. | PASS com quadro sintético |
| AC-31, controles e persistência | O seletor aplicou os 15 estilos. Desmarcar Animar borda congelou o ângulo e os pixels do efeito. Marcar retomou o movimento. A escolha atravessou trocas de preset e persistiu com Arco-íris em perfil isolado. A borda personalizada recuperou a cor e o neon. Ocultar o player, desativar a borda ou entrar em tela inteira suspendeu a animação no fluxo ensaiado. | PASS |
| AC-24 e AC-25, distribuição desta revisão | `scripts/publish.ps1` gerou `FloatFrameCam.exe`, `FloatFrameCam-win-x64.zip` e `FloatFrameCam-Setup.exe` em `dist/` com Inno Setup portátil 6.7.4. Os 484 arquivos do ZIP correspondem por SHA-256 à publicação. Ambos os executáveis identificam o produto como Float Frame Cam e estão sem assinatura. | PASS para os artefatos locais |

## Ajustes de imagem da câmera

Verificação em Windows 11 Pro 26300, SDK .NET 10.0.303 e WPF a 150%. Os shaders de tom e detalhe foram compilados para `ps_2_0` com o `fxc` do Windows SDK 10.0.26100.

| Verificação | Observado | Status |
|---|---|---|
| AC-32, controles e preview | Os 15 sliders apareceram nos grupos Luz, Cor e Detalhe e vinheta. Cada slider alterou pixels do quadro de teste isoladamente, no modo flutuante e em tela inteira. Em tela inteira com proporções diferentes, a vinheta escureceu a periferia da imagem, preservou seu centro e manteve as faixas laterais pretas. | PASS com quadro sintético |
| AC-32, resets | Um evento de duplo clique roteado passou por cada slider e restaurou seu valor para zero. Redefinir todos restaurou os 15 valores e preservou o LUT, o filtro e a pausa. | PASS |
| AC-32, efeitos e persistência | O WPF combinou os ajustes com LUT e filtro no modo flutuante. Na transição e em tela inteira, as instâncias dos efeitos dos sliders continuaram ativas. Ao voltar ao modo flutuante, LUT e filtro foram restaurados. A pausa retirou os efeitos do placeholder e retomar a imagem reaplicou os ajustes em tela inteira. O perfil gravado foi recarregado. Os testes xUnit conferiram limites, recuperação de campos inválidos e exportação/importação dos ajustes e das cenas. | PASS |
| WPF da publicação | O ensaio integrado das bordas e da câmera foi repetido com as DLLs da nova `dist/`. Os 14 presets e os 15 sliders passaram com quadro sintético. | PASS com quadro sintético |

### Alternância durante gravação no OBS

Em 8 de dezembro de 2026, o Float Frame Cam registrou `Unhandled 80004002` às 17h04min51s (UTC−3), durante a gravação do OBS iniciada às 17h04min41s. A captura da câmera continuou até o encerramento do Float Frame Cam às 17h05min01s. O log da exceção contém apenas o HRESULT, por isso o componente de origem permanece indeterminado.

| Verificação | Observado | Status |
|---|---|---|
| Captura de janela durante a alternância | OBS 32.2.2 em modo portátil. As DLLs da `dist/` executaram 86 alternâncias no WPF, incluindo 40 trocas durante a animação. O OBS gravou a janela de teste via Windows Graphics Capture a 1920 × 1080 e 30 fps. A análise dos quadros confirmou a mudança de tamanho do conteúdo. | PASS com quadro sintético |
| Captura de monitor na prévia | Repetidas as 86 alternâncias com captura de monitor via Windows Graphics Capture na prévia do modo estúdio. A gravação registrou somente a janela de teste. A exceção reportada não ocorreu em nenhum dos dois ensaios. | PASS com quadro sintético |

## Avatar

Verificação em Windows 11 Pro 26300, SDK .NET 10.0.303. O ensaio WPF usou arquivos de teste e um servidor HTTP temporário no próprio computador.

| Verificação | Observado | Status |
|---|---|---|
| AC-33, formatos e importação | PNG, JPEG e GIF foram carregados do disco. O seletor exibiu o JPEG na orientação EXIF. A importação por URL adicionou uma cópia local e o player exibiu essa cópia depois que o servidor foi desligado. Um endereço `file:` foi rejeitado sem alterar a lista. | PASS |
| AC-33, GIF | Foram comparados os pixels dos quatro quadros de um GIF com transparência e quadros parciais. O ensaio confirmou composição, descarte, tempos de 60, 110, 90 e 180 ms e reprodução em loop no player. | PASS |
| AC-33, coleção | Conferidos o intervalo fixo de 1 s, o sorteio de intervalos entre 1 e 2 s, a ausência de repetição imediata e a interrupção de quadros ao parar o player. O perfil foi recarregado com o modo, os tempos e as referências das quatro imagens. | PASS |
| Fonte e privacidade | Com um adaptador de captura de teste, iniciar em Avatar manteve a webcam desativada, entrar em Avatar a partir do modo webcam liberou a sessão e retornar à webcam respeitou a pausa. Salvamento e importação de cenas conservaram o modo e as referências. A suíte totalizou 141 testes aprovados. | PASS com adaptador de teste |
| AC-24 e AC-25, distribuição | O publish com Inno Setup portátil 6.7.4 gerou EXE, ZIP e instalador em `dist/`. Os 484 arquivos do ZIP corresponderam à publicação por SHA-256. O ensaio WPF do Avatar passou novamente com as DLLs dessa publicação. | PASS para os artefatos locais |

A composição de GIFs usa os [metadados de quadro do Windows Imaging Component](https://learn.microsoft.com/pt-br/windows/win32/wic/-wic-native-image-format-metadata-queries).

## Comandos

```powershell
dotnet --info
dotnet restore .\FloatFrameCam.slnx --locked-mode
dotnet build .\FloatFrameCam.slnx -c Release --no-restore
dotnet test .\FloatFrameCam.slnx -c Release --no-build --collect "XPlat Code Coverage"
.\scripts\publish.ps1 -CollectCoverage -InnoCompiler 'C:\caminho\ISCC.exe'
.\dist\FloatFrameCam.exe
```

O arquivo Cobertura é gerado em `tests/FloatFrameCam.Tests/TestResults/`. O log local tem eventos de primeiro frame, formato negociado, resumo do preview e liberação do reader. A taxa do formato negociado e a taxa observada de apresentação representam medidas diferentes.

## Medições de preview

### Comparação de memória na mesma webcam

Um ensaio por versão em Windows 11, com a Integrated Webcam, perfil isolado, mesma resolução e janela a 0% de opacidade para coletar em segundo plano. O processo iniciou em 720p, alternou para 1080p em tela inteira, retornou a 720p e pausou. Cada execução coletou 30 s na primeira fase, 14 s em tela inteira, 14 s após o retorno e 5 s em pausa, depois dos respectivos períodos de aquecimento. A tabela mostra as medianas amostradas em MiB.

| Fase | Memória residente antes | Memória residente depois | Memória privada antes | Memória privada depois |
|---|---:|---:|---:|---:|
| Flutuante (720p) | 188,8 | 179,3 | 100,3 | 89,7 |
| Tela inteira (1080p) | 275,7 | 254,9 | 178,6 | 156,5 |
| Retorno a 720p | 219,1 | 193,9 | 128,7 | 102,8 |
| Pausa | 206,8 | 181,0 | 115,6 | 89,8 |

A webcam entregou 20,02 FPS no intervalo completo de captura em ambas as execuções. As taxas de apresentação por fase ficaram entre 19,99 e 20,04 FPS. A nova versão negociou uma sessão e liberou o reader ao pausar. A comparação cobre execuções curtas numa única máquina. O protocolo de 30 min permanece pendente.

### Ensaios anteriores

| Amostra | Observado | Situação |
|---|---|---|
| 1080p local, 62 s de amostragem do processo | Formato negociado de 1920 × 1080 a 30 FPS. Primeiro frame em 1,159 s e apresentação de 1.279 frames a 20,03 FPS no total da sessão. CPU média de 3,41% da capacidade total. Working set de 308,5 a 319,9 MiB após usar Configurações. | PASS para CPU nessa amostra. FAIL para a meta de 180 MB nessa amostra. |
| Experimento 720p, 62,1 s de amostragem do processo | Saída de 1280 × 720, com 20,02 FPS recebidos e 19,98 FPS apresentados. CPU média de 3,91% e working set de 309,9 a 322,6 MiB. A versão final mantém a resolução negociada da câmera. | FAIL para working set nessa amostra. A fonte não forneceu o fluxo estável de 30 FPS exigido para comparar a meta de apresentação. |
| USB Video em 1080p, 62 s | Fonte negociou 1920 × 1080 a 60 FPS. O leitor recebeu 30,00 FPS na amostra e o player exibiu 28,89 FPS. Primeiro frame em 0,955 s. CPU média de 9,49% da capacidade total e working set de 418,5 a 402,5 MiB após testar os modos nas Configurações. | PASS para taxa de exibição. FAIL para working set nessa amostra. |
| USB Video em 720p, 62,1 s | A entrada continuou em 1920 × 1080 a 60 FPS negociados. O reader entregou 1280 × 720 a 30,00 FPS recebidos e o player exibiu 29,10 FPS. Primeiro frame em 0,818 s. CPU média de 11,66% da capacidade total e working set de 371,9 a 376,3 MiB. A preferência de 1080p foi restaurada ao concluir o teste. | PASS para taxa de exibição. FAIL para as metas de CPU e working set nesta amostra. |
| Ciclos WinRT sem janela | Nos 50 ciclos o working set ficou entre 86,8 e 99,5 MiB nos pontos amostrados. Os handles do processo de prova passaram de 676 para 1.975. No teste de troca, após parar a captura, 1.293 handles passaram a 1.281 após GC explícito do verificador. | FAIL para estabilidade de handles durante o ensaio. A origem da diferença segue em investigação. |
| Medições complementares | O tempo óptico de preview e a variação de memória entre 2 e 30 min em condições fixas ficaram pendentes. | BLOCKED para o protocolo completo de desempenho. |

## Matriz de aceite e pendências

| Critério | Procedimento e evidência | Situação |
|---|---|---|
| AC-01 | Abrir uma instalação ou perfil novo. Verificar defaults visuais, posição inicial, transparência e vídeo. Vídeo e janela WPF confirmados neste perfil. | BLOCKED para aceite integral em perfil limpo |
| AC-02, AC-17 | Arrastar entre monitores com DPI 100%, 125%, 150% e 200%, posições negativas e remover o monitor em uso. A matemática de seleção, clamp e posicionamento tem testes automatizados. | BLOCKED para matriz multimonitor física |
| AC-03, AC-23 | O botão direito abriu o menu e permitiu executar ações. Shift+F10 abriu o menu e Escape o fechou. A seleção por setas e o clique fora ainda precisam de ensaio manual. | PASS parcial. BLOCKED para concluir a matriz de entrada |
| AC-04 | A interface navegou pela lista agrupada e alterou tamanho, forma, raios e 3D em perfil isolado. Falta comparar o log antes e depois de um ajuste de aparência durante captura. | PASS para navegação e controles. BLOCKED para validar todo o fluxo |
| AC-05 a AC-09, AC-19, AC-21 | Alternar formas, ajustes de tamanho, recorte, espelho, zoom, sombra, borda, neon e topmost. Conferir halo, transparência e limite do recorte, inclusive cores extremas e hex inválido. Geometria e validação têm testes no Core. | BLOCKED para inspeção visual completa das combinações |
| AC-10, AC-15 | Vinte trocas verificadas entre a integrada e a USB Video com vídeo real e resolução esperada após cada troca. Ausência de fallback e descarte de callbacks antigos cobertos no Core. | PASS para troca entre duas fontes. BLOCKED para desconexão física e alterações de permissão |
| AC-11, AC-12 | Reiniciar após modificar ajustes, pausar e restaurar padrões com confirmação. Testes de disco verificaram round-trip, arquivo corrompido, proteção de schema futuro e reset preservando fonte/pausa/posição. | BLOCKED para completar o fluxo por UI |
| AC-13, AC-14, AC-16, AC-22 | Contexto: pausa persistiu no disco, reader liberado e player oculto. Segunda instância mostrou o mesmo player ainda pausado. Retomar e sair efetuaram captura e liberação. Troca de dispositivo sob pausa e bloqueio tem cobertura do coordenador. | PASS para ciclo verificado e instância única. BLOCKED para bandeja e troca de fonte física em pausa |
| AC-18 | Bloquear/desbloquear e suspender/retomar Windows com e sem pausa manual. Combinações de bloqueio e suspensão testadas no coordenador. | BLOCKED para ensaio de energia/sessão física |
| AC-20 | O player apresentou vídeo enquanto outro processo com leitor WinRT compartilhado mantinha a webcam ativa. | PASS para compartilhamento com a fonte testada |
| AC-24, AC-25 | Conferidos o conteúdo do ZIP, metadados, lançamento do player publicado, atalho, instalação local por usuário e desinstalação preservando settings. Repetir em Windows limpo sem SDK, como usuário padrão. | PASS local. BLOCKED para ensaio em Windows limpo |
| AC-26, AC-27 | No Windows, o duplo clique alternou entre tela inteira e a janela flutuante, e Esc também restaurou a janela. Verificados espelhamento do quadro completo e dimensões independentes do Retângulo customizado. Persistência das dimensões e ajuste da proporção ao monitor foram verificados no Core. | PASS |
| AC-28 | Exportação e importação executadas pelos seletores do Windows com um perfil isolado. Confirmadas a aplicação, a persistência, a pausa atual e a rejeição de arquivo inválido. | PASS |
| AC-28, sliders da câmera | Em sessão WPF isolada, os 15 sliders foram alterados, exportados e importados. Os valores do perfil reapareceram na janela já aberta e a aplicação de uma cena restaurou seus valores distintos. O perfil recarregado do disco manteve os ajustes e a pausa local. Os testes automatizados também compararam todo o JSON antes e depois da importação e da reexportação, incluindo atalhos, Avatar, resoluções e dados dos LUTs. | PASS |
| AC-29 | No WPF, o seletor nativo importou um `.cube` válido, selecionou o LUT e preservou a seleção ao rejeitar um arquivo incompleto. O Core verificou o JSON autossuficiente com uma cena. A inversão RGB e a mistura de 50% passaram com tabelas de 2, 17, 33 e 65 pontos por eixo em três tamanhos de saída. A composição da janela transparente também passou com a tabela de 65 pontos. | PASS |
| AC-30 | O ensaio WPF confirmou 15 miniaturas e 13 escolhas de LUT de fábrica, incluindo as opções de desativar, com seleção e intensidade persistentes. A leitura dos pixels distinguiu todos os presets e conferiu a inversão do Negativo, intensidade a 50%, P&B suave e Vinheta. Na Integrated Webcam a 1920 × 1080, Processo cruzado e P&B suave foram aplicados juntos, suspensos em tela inteira e restaurados na janela flutuante. O reader teve uma negociação e foi liberado na pausa. | PASS na câmera integrada |
| LUTs e filtros na USB Video | A câmera negociou 1920 × 1080, mas encerrou sem produzir o primeiro frame no ensaio atual. A versão publicada v0.2.0 apresentou o mesmo comportamento no mesmo teste de captura. | BLOCKED para validação dos efeitos nessa câmera |

### Testes manuais de desempenho e compatibilidade

- Usar fluxo 720p/30 estável para comparar FPS renderizado e CPU com as metas. Cronometrar cinco partidas para medir o primeiro frame. Medir latência óptica por método externo autorizado e comparar memória aos 2 e 30 minutos.
- Repetir os ciclos e as trocas com diagnóstico de handles para localizar sua origem. Testar o app offline, com câmera ocupada, e com captura de tela do OBS. Registrar a topologia, DPI e modo de captura usados.
- Validar efeitos extremos, hit test do halo, contraste e navegação de teclado em todos os DPIs da matriz. Usar uma cena de teste autorizada caso seja necessário registrar evidência visual.

A aprovação para distribuição depende de concluir a matriz de hardware da seção 13 do SPEC.

## Ícone

O ícone monocromático do Float Frame Cam usa grafite na câmera e na moldura sobre um quadrado arredondado cinza-claro. O ImageGen integrado usou o ícone anterior como referência de composição.

O PNG matriz preserva a transparência fora do quadrado arredondado. O ICO contém dez tamanhos entre 16 e 256 px e serve ao executável, à bandeja, às Configurações e ao instalador. O README no repositório carrega o PNG matriz. A página local e o README da publicação usam cópias desse PNG. [PNG matriz](../src/FloatFrameCam.App/Resources/app-icon.png) · [ICO do aplicativo](../src/FloatFrameCam.App/Resources/app.ico)

O Windows 11 Pro 26300 exibiu o ícone monocromático nos dois executáveis na leitura de 32 px do Explorador. Os dez tamanhos embutidos no aplicativo e no instalador coincidiram byte a byte com o ICO. O WPF decodificou os dez tamanhos do recurso embarcado na publicação. A inspeção visual conferiu 16 e 48 px. O PNG da página local e o PNG do README portátil coincidiram byte a byte com o PNG matriz. O ZIP com 485 arquivos foi conferido por SHA-256.

A conferência posterior leu os ícones dos dois executáveis nas listas do Shell em 16, 32, 48 e 256 px. As imagens extraídas do cache estavam monocromáticas. O Shell recebeu uma notificação direcionada de atualização para cada arquivo da `dist/`. [Notificações de alteração do Shell no Microsoft Learn](https://learn.microsoft.com/en-us/windows/win32/api/shlobj_core/nf-shlobj_core-shchangenotify)

```text
Use case: precise-object-edit. Asset: production Windows app icon for Float Frame Cam. The input is the current icon and the exact composition reference. Replace the colored bands on both the video camera and the closed frame with one flat neutral graphite fill (#303030). Make the rounded-square tile a solid neutral light gray (#ECECEC). Use a strictly achromatic grayscale image with equal red, green and blue components throughout. Keep the camera silhouette, thick rounded rectangular frame, relative sizes, open gap, centering and crisp flat graphic style of the input. Render an even transparent margin outside the tile and a clean, smoothly antialiased alpha edge. The wide camera and frame must remain legible in a 16 px Windows tray icon. No embellishment, lighting, gradients, texture, lettering, or additional marks.
```

## Imagem de demonstração dos filtros

O [JPEG da galeria](../src/FloatFrameCam.App/Resources/filter-preview.jpg) foi gerado com o ImageGen integrado e redimensionado para 480 × 360. A galeria aplica os mesmos filtros do player sobre essa imagem.

```text
Photorealistic neutral daylight photograph for a webcam color filter gallery demo. Landscape 4:3. A naturally lit street cafe exterior with a muted teal painted doorway and burnt orange chairs, leafy green plant, pale warm-neutral wall and clearly visible architectural straight lines at both sides to reveal a fisheye transformation. Midtones, dark shadows and bright highlights balanced, medium saturation, crisp but natural, no people, no lettering, no logos, no graphic overlays. Center the front door. The exact same single photograph will be processed by the app to show each filter.
```

## Página de download

A [página estática](../.site/index.html) abre diretamente no navegador. Para testá-la por HTTP local, execute `python -m http.server 8000 --bind 127.0.0.1 --directory .site` na raiz.

| Verificação | Procedimento e evidência | Situação |
|---|---|---|
| Layout e galeria | Chrome 158 no Windows 11 em 1440, 1024, 768, 540, 390 e 320 px. Conferidos o layout branco, os botões roxos e a abertura unificada com Veja em uso, lado a lado no desktop e em sequência no celular. O ciclo das quatro abas registrou 3015, 3001 e 3008 ms entre trocas. A navegação por clique foi verificada. | PASS |
| Oito formas de enquadrar | Conferidos oito WebPs distintos, cada um renderizado com um retrato diferente e recortado pelo player WPF. Os créditos das fotos estão junto à galeria. | PASS |
| Ângulos e perspectiva 3D | A seção de profundidade aparece imediatamente após Formatos. Conferidas quatro poses num ciclo de 5,2 s, as dimensões intermediárias do recorte e a interpolação da matriz de perspectiva na mesma imagem. A demonstração respeita a preferência de movimento reduzido. | PASS |
| Tela cheia | Conferida a alternância automática entre miniatura e tela cheia, com dois cliques simulados nos dois sentidos. Os intervalos registrados foram 3017 e 3018 ms. Verificados o controle manual, o retorno por Escape, a pausa com foco e a preferência por movimento reduzido. | PASS |
| Conteúdo e tutorial | Conferidos os oito recortes e as seções de sombra, filtros e LUTs. A entrada escalonada de títulos e imagens ao rolar foi verificada com e sem movimento reduzido. Links e imagens carregaram via HTTP local e a entrada do tutorial abriu também via `file://`. | PASS |
| Downloads | `gh release view v0.2.0 --repo felipeAguiarCode/float-frame-cam --json assets`, `gh release download v0.2.0 --repo felipeAguiarCode/float-frame-cam` e `Get-FileHash -Algorithm SHA256`. O instalador e o ZIP correspondem aos hashes informados pelo GitHub. | PASS |
| Arquivos locais | `node --check` em `.site/gallery.js`, `.site/perspective.js`, `.site/fullscreen-demo.js` e `.site/reveal.js`. Conferidos links, arquivos de imagem e dimensões dos WebPs nas quatro páginas HTML. | PASS |

A [captura do player flutuante](../.site/assets/captura-player-flutuante.webp) no cartão Flutuante ou em tela cheia é uma cópia em WebP sem perdas de `.store/screenshots/preview-0.png`. A [captura em perspectiva](../.site/assets/captura-perspectiva.webp) do tutorial veio de `.store/screenshots/preview-1.png` e a [captura de sombra](../.site/assets/captura-sombra.webp) de `.store/screenshots/preview-3.png`. A [janela de configurações](../.site/assets/captura-ajustes.webp) foi renderizada a partir do binário público v0.2.0. Os [controles 3D](../.site/assets/captura-3d.webp), os [filtros](../.site/assets/captura-filtros.webp) e os [LUTs](../.site/assets/captura-luts.webp) foram renderizados a partir do binário local. Filtros e LUTs aparecem como prévia da versão em desenvolvimento na página.

As cenas ilustrativas usam o retrato de Joshua Brown, recortado e aplicado ao player WPF como quadro de demonstração. A renderização dos recortes foi feita com a webcam desativada. As seções de profundidade 3D e tela cheia usam [o mesmo retrato](../.site/assets/retrato-streaming.webp), com estados e recortes aplicados no navegador. [Foto original](https://www.pexels.com/photo/a-woman-using-headphones-12713399/) · [Licença Pexels](https://www.pexels.com/license/)

A seção [Formatos](../.site/index.html#formatos) usa oito retratos do Pexels, com créditos por formato na própria página. Os arquivos foram recortados individualmente e renderizados com a webcam desativada.

A fonte Inter Variable 4.1 é servida junto à página, com a [licença SIL OFL](../.site/assets/Inter-LICENSE.txt). [Distribuição oficial](https://rsms.me/inter/download/)

A entrada escalonada por seção segue a referência visual da [página do iPhone](https://www.apple.com/br/iphone/).

### Cenário de gameplay

O [cenário ilustrativo de corrida](../.site/assets/gameplay-neon.webp) foi criado com o ImageGen integrado e convertido para WebP com 1600 × 900 px.

```text
Use case: stylized-concept. Asset type: cinematic landscape backdrop for an original anti-gravity racing game shown within a streamer webcam website demo. Create a single wide, edge-to-edge view like an actual in-engine gameplay screenshot of a fictional, original futuristic racing game, composition 16:9 wide. Camera low above the middle of an elevated raceway streaking through a rainy neon megacity at night. Lower-center-left small original black and chromed anti-gravity racing craft seen from behind, about 22% of frame width with sharp violet exhaust and a few cyan underglow elements. Rich dark architecture, teal and violet illuminated track lane markings, beautiful night lighting, subtle slightly out-of-focus neon bokeh in the far city skyline, careful detail hierarchy and readable track perspective. A luminous cyan-pink bend and visual focal point in left two thirds. Keep right one-third a calm deep indigo, lower contrast with subtle city texture as negative space behind a webcam overlay, no webcam in the generated image. High production values, grounded cinematic materials, vivid electric accents against deep black, stylish editorial video game artwork. No HUD, no interface, no UI frame, no typography, no numbers, no logos, no recognizable real games, no known vehicles or franchise imagery, no watermarks.
```
