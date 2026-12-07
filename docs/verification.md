# Verificação do Float Frame Cam

## Ambiente

Windows 11 Pro x64, build 26300. SDK .NET 10.0.303 e runtime publicado .NET 10.0.11. Intel Core 7 150U, 12 processadores lógicos. Intel Graphics com saída ativa de 1920 × 1200 e NVIDIA GeForce MX570 A. Câmeras enumeradas nos ensaios: Integrated Webcam e USB Video. Inno Setup 6.7.4 em modo portátil, obtido da publicação oficial após verificar a assinatura Authenticode de Pyrsys B.V.

## Resultados executados

| Verificação | Observado | Status |
|---|---|---|
| Spike WPF/WinRT | O reader apresentou 140 frames de 1920 × 1080 em um recorte circular transparente. Primeiro frame em 1,275 s e encerramento do reader bem-sucedido. | PASS |
| Restore e build | Restore bloqueado pelos lock files, build Release sem avisos nem erros. O publish usou restore win-x64 self-contained em modo bloqueado. | PASS |
| Testes do Core | 99 testes passaram em xUnit. Cobertura de 699/733 linhas (95,36%) e 84,31% de ramos. Os testes incluem exportação e leitura do perfil completo, rejeição de JSON inválido e de esquema futuro, adaptação para a câmera local e preservação da pausa. | PASS |
| Configurações, ensaio anterior | Windows UI Automation navegou pelas sete páginas da lista de ajustes em um perfil isolado, selecionou Quadrado e Hexágono, alterou os raios, restaurou 320 DIP pelo botão e pelo duplo clique e ligou, ajustou e desligou a perspectiva 3D. | PASS |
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

### Testes manuais de desempenho e compatibilidade

- Usar fluxo 720p/30 estável para comparar FPS renderizado e CPU com as metas. Cronometrar cinco partidas para medir o primeiro frame. Medir latência óptica por método externo autorizado e comparar memória aos 2 e 30 minutos.
- Repetir os ciclos e as trocas com diagnóstico de handles para localizar sua origem. Testar o app offline, com câmera ocupada, e com captura de tela do OBS. Registrar a topologia, DPI e modo de captura usados.
- Validar efeitos extremos, hit test do halo, contraste e navegação de teclado em todos os DPIs da matriz. Usar uma cena de teste autorizada caso seja necessário registrar evidência visual.

A aprovação para distribuição depende de concluir a matriz de hardware da seção 13 do SPEC.

## Ícone

O ícone de câmera minimalista dentro de uma moldura foi criado com o ImageGen integrado. O [PNG matriz](../src/FloatFrameCam.App/Resources/app-icon.png) gera o [ICO do aplicativo](../src/FloatFrameCam.App/Resources/app.ico), com dez tamanhos de 16 a 256 px. Os dez recursos foram conferidos no executável e no instalador. O ICO completo é utilizado pela bandeja.

```text
Use case: logo-brand. Asset: one original Windows app icon for Float Frame Cam, with the clean, compact finish of an iPhone app icon. Center a single bold off-white video-camera silhouette inside a clearly visible mint picture-frame border. The picture frame is a closed horizontal rounded rectangle with a substantial rim and clear space around the camera, so the camera and the surrounding frame both read clearly at 16 pixels. Place the mark on a near-full-bleed deep teal rounded-square app tile with a restrained teal gradient and subtle polish. Straight-on, square canvas, balanced margins, very clean geometry and high contrast. Transparent alpha outside the tile. No lettering, extra graphics, desktop mockup, or watermark.
```
